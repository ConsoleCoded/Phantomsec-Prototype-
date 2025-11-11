using System;
using System.Collections.Concurrent;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using MQTTnet;
using MQTTnet.Client;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SecureBackend.Services
{
    public class MqttClientService : IHostedService
    {
        private readonly ILogger<MqttClientService> _logger;
        private readonly IConfiguration _config;
        private readonly IServiceScopeFactory _scopeFactory;
        private IMqttClient? _client;
        private MqttClientOptions? _options;
        
        // In-memory storage for device IP addresses and JWTs
        private readonly ConcurrentDictionary<string, string> _deviceIps = new();
        private readonly ConcurrentDictionary<string, string> _deviceJwt = new();
        
        // Device credentials storage (in production, use database)
        private readonly ConcurrentDictionary<string, DeviceCredentials> _deviceCredentials = new()
        {
            ["UNOR4WIFI"] = new DeviceCredentials { Username = "UNOR4WIFI", Password = "123456", DeviceId = "UNOR4WIFI" }
        };

        public MqttClientService(ILogger<MqttClientService> logger, IConfiguration config, IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _config = config;
            _scopeFactory = scopeFactory;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("🔌 Starting MQTT client...");

            var factory = new MqttFactory();
            _client = factory.CreateMqttClient();

            // Check if TLS should be used
            var useTls = !string.IsNullOrEmpty(_config["Mqtt:UseTls"]) 
                && bool.Parse(_config["Mqtt:UseTls"]);

            // Load optional client certificate (only if using TLS)
            X509Certificate2? clientCert = null;
            if (useTls)
            {
                var certPath = _config["Mqtt:ClientCert"];
                var certPassword = _config["Mqtt:ClientCertPassword"];
                if (!string.IsNullOrEmpty(certPath) && File.Exists(certPath))
                {
                    clientCert = new X509Certificate2(certPath, certPassword);
                }
            }

            // Build MQTT options
            MqttClientOptionsBuilder optionsBuilder;

            if (useTls)
            {
                _logger.LogInformation("🔒 Using TLS connection");
                
                var tlsOptionsBuilder = new MqttClientTlsOptionsBuilder()
                    .UseTls()
                    .WithSslProtocols(System.Security.Authentication.SslProtocols.Tls12 | System.Security.Authentication.SslProtocols.Tls13)
                    .WithCertificateValidationHandler(context =>
                    {
                        // Accept all certificates for self-signed CA
                        return true;
                    });

                if (clientCert != null)
                {
                    tlsOptionsBuilder.WithClientCertificates(new[] { clientCert });
                }

                optionsBuilder = new MqttClientOptionsBuilder()
                    .WithClientId(_config["Mqtt:ClientId"] ?? $"PhantomSec-{Guid.NewGuid()}")
                    .WithTcpServer(_config["Mqtt:Host"], int.Parse(_config["Mqtt:Port"] ?? "8883"))
                    .WithCredentials(_config["Mqtt:Username"], _config["Mqtt:Password"])
                    .WithCleanSession()
                    .WithTlsOptions(tlsOptionsBuilder.Build());
            }
            else
            {
                _logger.LogInformation("🔓 Using plain TCP connection");
                
                optionsBuilder = new MqttClientOptionsBuilder()
                    .WithClientId(_config["Mqtt:ClientId"] ?? $"PhantomSec-{Guid.NewGuid()}")
                    .WithTcpServer(_config["Mqtt:Host"], int.Parse(_config["Mqtt:Port"] ?? "1883"))
                    .WithCredentials(_config["Mqtt:Username"], _config["Mqtt:Password"])
                    .WithCleanSession();
            }

            _options = optionsBuilder.Build();

            _client.ConnectedAsync += OnConnected;
            _client.DisconnectedAsync += async e =>
            {
                _logger.LogWarning("⚠️ MQTT disconnected. Reconnecting in 5 seconds...");
                await Task.Delay(5000, cancellationToken);

                try
                {
                    if (_options != null && !cancellationToken.IsCancellationRequested)
                        await _client.ConnectAsync(_options, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError("❌ MQTT reconnection failed: {msg}", ex.Message);
                }
            };

            _client.ApplicationMessageReceivedAsync += OnMessageReceived;

            // Initial connect
            try
            {
                if (_options != null)
                    await _client.ConnectAsync(_options, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError("❌ MQTT connection failed: {msg}", ex.Message);
            }
        }

        private async Task OnConnected(MqttClientConnectedEventArgs e)
        {
            _logger.LogInformation("✅ Connected to MQTT broker at {host}:{port}",
                _config["Mqtt:Host"], _config["Mqtt:Port"]);

            var subscribeOptions = new MqttClientSubscribeOptionsBuilder()
                .WithTopicFilter("phantomsec/devices/#", MQTTnet.Protocol.MqttQualityOfServiceLevel.AtMostOnce)
                .Build();

            await _client!.SubscribeAsync(subscribeOptions);
            _logger.LogInformation("📡 Subscribed to phantomsec/devices/#");
        }

        private async Task OnMessageReceived(MqttApplicationMessageReceivedEventArgs e)
        {
            var topic = e.ApplicationMessage.Topic;
            var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);

            _logger.LogInformation("📥 Message received on {topic}: {payload}", topic, payload);

            if (topic.StartsWith("phantomsec/devices/") && topic.EndsWith("/auth"))
            {
                await HandleDeviceAuthentication(topic, payload, e.ClientId);
            }
        }

        private async Task HandleDeviceAuthentication(string topic, string payload, string clientIdentifier)
        {
            string deviceId = topic.Split('/')[2];
            string responseTopic = $"phantomsec/devices/{deviceId}/auth/response";

            try
            {
                using var jsonDoc = JsonDocument.Parse(payload);
                string username = jsonDoc.RootElement.TryGetProperty("username", out var userProp) 
                    ? userProp.GetString() ?? "" : "";
                string password = jsonDoc.RootElement.TryGetProperty("password", out var passProp) 
                    ? passProp.GetString() ?? "" : "";
                string? jwt = jsonDoc.RootElement.TryGetProperty("jwt", out var jwtProp) 
                    ? jwtProp.GetString() : null;

                var authResult = AuthenticateDevice(deviceId, username, password, jwt, clientIdentifier);

                if (authResult.IsAuthenticated)
                {
                    _logger.LogInformation("✅ Device {deviceId} authenticated successfully via {method}", 
                        deviceId, authResult.Method);
                }
                else
                {
                    _logger.LogWarning("❌ Device {deviceId} authentication failed: {reason}", 
                        deviceId, authResult.FailureReason);
                }

                string responsePayload = authResult.IsAuthenticated 
                    ? $"AUTH_SUCCESS|{authResult.Token}" 
                    : "AUTH_FAILED";

                var message = new MqttApplicationMessageBuilder()
                    .WithTopic(responseTopic)
                    .WithPayload(Encoding.UTF8.GetBytes(responsePayload))
                    .Build();

                await _client!.PublishAsync(message);
            }
            catch (Exception ex)
            {
                _logger.LogError("❌ Error processing auth message: {msg}", ex.Message);
                
                var message = new MqttApplicationMessageBuilder()
                    .WithTopic(responseTopic)
                    .WithPayload(Encoding.UTF8.GetBytes("AUTH_FAILED"))
                    .Build();

                await _client!.PublishAsync(message);
            }
        }

        private AuthenticationResult AuthenticateDevice(string deviceId, string username, string password, 
            string? jwt, string clientIdentifier)
        {
            // Create a scope to get AuthService with DbContext
            using var scope = _scopeFactory.CreateScope();
            var authService = scope.ServiceProvider.GetRequiredService<AuthService>();

            // Path 1: Initial authentication with username/password
            if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
            {
                if (_deviceCredentials.TryGetValue(username, out var credentials) && 
                    credentials.Password == password)
                {
                    // Generate JWT token
                    var token = authService.GenerateDeviceJwtToken(deviceId, "device");
                    
                    // Store IP and JWT mapping
                    _deviceIps[deviceId] = clientIdentifier;
                    _deviceJwt[deviceId] = token;

                    return new AuthenticationResult 
                    { 
                        IsAuthenticated = true, 
                        Token = token,
                        Method = "credentials" 
                    };
                }

                return new AuthenticationResult 
                { 
                    IsAuthenticated = false, 
                    FailureReason = "Invalid username or password" 
                };
            }

            // Path 2: Re-authentication with JWT
            if (!string.IsNullOrEmpty(jwt))
            {
                // Validate JWT token
                if (!authService.ValidateJwtToken(jwt))
                {
                    return new AuthenticationResult 
                    { 
                        IsAuthenticated = false, 
                        FailureReason = "Invalid or expired JWT token" 
                    };
                }

                // Verify device ID matches token
                var tokenDeviceId = authService.GetDeviceIdFromToken(jwt);
                if (tokenDeviceId != deviceId)
                {
                    return new AuthenticationResult 
                    { 
                        IsAuthenticated = false, 
                        FailureReason = "Device ID mismatch" 
                    };
                }

                // Optional: Verify IP hasn't changed
                if (_deviceIps.TryGetValue(deviceId, out var lastIp))
                {
                    if (lastIp != clientIdentifier)
                    {
                        _logger.LogWarning("⚠️ IP changed for device {deviceId}: {oldIp} -> {newIp}", 
                            deviceId, lastIp, clientIdentifier);
                        
                        return new AuthenticationResult 
                        { 
                            IsAuthenticated = false, 
                            FailureReason = "IP address changed, re-authentication required" 
                        };
                    }
                }

                // Update stored IP
                _deviceIps[deviceId] = clientIdentifier;

                return new AuthenticationResult 
                { 
                    IsAuthenticated = true, 
                    Token = jwt,
                    Method = "jwt" 
                };
            }

            return new AuthenticationResult 
            { 
                IsAuthenticated = false, 
                FailureReason = "No valid credentials provided" 
            };
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("🛑 Stopping MQTT client...");
            if (_client != null && _client.IsConnected)
            {
                var disconnectOptions = new MqttClientDisconnectOptionsBuilder().Build();
                await _client.DisconnectAsync(disconnectOptions, cancellationToken);
            }
        }

        private class DeviceCredentials
        {
            public string Username { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
            public string DeviceId { get; set; } = string.Empty;
        }

        private class AuthenticationResult
        {
            public bool IsAuthenticated { get; set; }
            public string? Token { get; set; }
            public string Method { get; set; } = string.Empty;
            public string FailureReason { get; set; } = string.Empty;
        }
    }
}