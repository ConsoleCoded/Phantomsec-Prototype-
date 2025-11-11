using SecureBackend.Data;
using SecureBackend.Models;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;

namespace SecureBackend.Services
{
    public class AuthService
    {
        private readonly AppDbContext? _context;
        private readonly IConfiguration _config;
        private readonly string _secretKey;
        private readonly string _issuer;
        private readonly string _audience;

        // Constructor for web/API use (with DbContext)
        public AuthService(AppDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
            _secretKey = _config["Jwt:SecretKey"] ?? _config["Jwt:Key"] ?? throw new InvalidOperationException("JWT key is not configured.");
            _issuer = _config["Jwt:Issuer"] ?? "PhantomSecServer";
            _audience = _config["Jwt:Audience"] ?? "PhantomSecClient";
        }

        // Constructor for background services (like MQTT) without DbContext
        public AuthService(IConfiguration config)
        {
            _context = null;
            _config = config;
            _secretKey = _config["Jwt:SecretKey"] ?? _config["Jwt:Key"] ?? throw new InvalidOperationException("JWT key is not configured.");
            _issuer = _config["Jwt:Issuer"] ?? "PhantomSecServer";
            _audience = _config["Jwt:Audience"] ?? "PhantomSecClient";
        }

        // Generate JWT token for users (web/API)
        public string GenerateJwtToken(string username, string role, int expiryHours = 6)
        {
            var key = Encoding.UTF8.GetBytes(_secretKey);
            var tokenHandler = new JwtSecurityTokenHandler();

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim("username", username),
                    new Claim("role", role),
                    new Claim(ClaimTypes.Name, username),
                    new Claim(ClaimTypes.Role, role),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                    new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString())
                }),
                Expires = DateTime.UtcNow.AddHours(expiryHours),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key), 
                    SecurityAlgorithms.HmacSha256Signature
                ),
                Issuer = _issuer,
                Audience = _audience
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        // Generate JWT token for IoT devices
        public string GenerateDeviceJwtToken(string deviceId, string role = "device", int expiryHours = 6)
        {
            var key = Encoding.UTF8.GetBytes(_secretKey);
            var tokenHandler = new JwtSecurityTokenHandler();

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim("device_id", deviceId),
                    new Claim("deviceId", deviceId), // Legacy support
                    new Claim("role", role),
                    new Claim("type", "device"),
                    new Claim(ClaimTypes.Name, deviceId),
                    new Claim(ClaimTypes.NameIdentifier, deviceId),
                    new Claim(ClaimTypes.Role, role),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                    new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString())
                }),
                Expires = DateTime.UtcNow.AddHours(expiryHours),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key), 
                    SecurityAlgorithms.HmacSha256Signature
                ),
                Issuer = _issuer,
                Audience = _audience
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        // Generate refresh token
        public string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

        // Validate JWT token (simple boolean return)
        public bool ValidateJwtToken(string token)
        {
            if (string.IsNullOrEmpty(token))
                return false;

            var key = Encoding.UTF8.GetBytes(_secretKey);
            var tokenHandler = new JwtSecurityTokenHandler();

            try
            {
                tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidIssuer = _issuer,
                    ValidAudience = _audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(5)
                }, out SecurityToken validatedToken);

                return true;
            }
            catch
            {
                return false;
            }
        }

        // Validate JWT token and extract claims
        public bool ValidateJwtToken(string token, out ClaimsPrincipal? principal)
        {
            principal = null;
            if (string.IsNullOrEmpty(token))
                return false;

            var key = Encoding.UTF8.GetBytes(_secretKey);
            var tokenHandler = new JwtSecurityTokenHandler();

            try
            {
                principal = tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidIssuer = _issuer,
                    ValidAudience = _audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(5)
                }, out SecurityToken validatedToken);

                return true;
            }
            catch
            {
                return false;
            }
        }

        // Validate JWT token and extract claims (legacy method name)
        public ClaimsPrincipal? ValidateAndGetClaims(string token)
        {
            ValidateJwtToken(token, out var principal);
            return principal;
        }

        // Extract device ID from a valid JWT token
        public string? GetDeviceIdFromToken(string token)
        {
            if (ValidateJwtToken(token, out var principal))
            {
                return principal?.FindFirst("device_id")?.Value 
                    ?? principal?.FindFirst("deviceId")?.Value; // Legacy support
            }
            return null;
        }

        // Check if a token is expired without validating signature
        public bool IsTokenExpired(string token)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var jwtToken = tokenHandler.ReadJwtToken(token);
                return jwtToken.ValidTo < DateTime.UtcNow;
            }
            catch
            {
                return true;
            }
        }

        // Validate device authentication with IP check
        public async Task<(bool isValid, string? deviceId, string? message)> ValidateDeviceWithIpAsync(
            string deviceId, 
            string ipAddress)
        {
            if (_context == null)
                return (false, null, "Database context not available");

            try
            {
                // Find device in database
                var device = await _context.Devices
                    .FirstOrDefaultAsync(d => d.DeviceId == deviceId);

                if (device == null)
                    return (false, null, "Device not found");

                if (!device.IsActive)
                    return (false, null, "Device is not active");

                // Check if IP is whitelisted (if IpWhitelist is configured)
                if (!string.IsNullOrEmpty(device.IpWhitelist))
                {
                    var allowedIps = device.IpWhitelist.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(ip => ip.Trim())
                        .ToList();

                    if (allowedIps.Any() && !allowedIps.Contains(ipAddress))
                    {
                        return (false, null, $"IP {ipAddress} not whitelisted for this device");
                    }
                }

                // Update last seen
                device.LastSeen = DateTime.UtcNow;
                device.LastIpAddress = ipAddress;
                await _context.SaveChangesAsync();

                return (true, deviceId, "Device validated successfully");
            }
            catch (Exception ex)
            {
                return (false, null, $"Validation error: {ex.Message}");
            }
        }

        // Authenticate device and generate JWT token with DeviceAuth record
        public async Task<(bool success, string? token, string? refreshToken, string? message)> AuthenticateDeviceAsync(
            string deviceId,
            string deviceSecret,
            string ipAddress)
        {
            if (_context == null)
                return (false, null, null, "Database context not available");

            try
            {
                var device = await _context.Devices
                    .FirstOrDefaultAsync(d => d.DeviceId == deviceId);

                if (device == null)
                    return (false, null, null, "Invalid device credentials");

                if (!device.IsActive)
                    return (false, null, null, "Device is not active");

                // Verify device secret (in production, use hashed secrets)
                if (device.DeviceSecret != deviceSecret)
                    return (false, null, null, "Invalid device credentials");

                // Check IP whitelist
                if (!string.IsNullOrEmpty(device.IpWhitelist))
                {
                    var allowedIps = device.IpWhitelist.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(ip => ip.Trim())
                        .ToList();

                    if (allowedIps.Any() && !allowedIps.Contains(ipAddress))
                    {
                        return (false, null, null, $"IP {ipAddress} not authorized");
                    }
                }

                // Update device info
                device.LastSeen = DateTime.UtcNow;
                device.LastIpAddress = ipAddress;

                // Generate JWT token and refresh token
                var jwtToken = GenerateDeviceJwtToken(deviceId, "device");
                var refreshToken = GenerateRefreshToken();

                // Create or update DeviceAuth record
                var existingAuth = await _context.DeviceAuths
                    .FirstOrDefaultAsync(da => da.DeviceId == deviceId && !da.IsRevoked);

                if (existingAuth != null)
                {
                    // Revoke existing token
                    existingAuth.IsRevoked = true;
                    existingAuth.RevokedAt = DateTime.UtcNow;
                    existingAuth.RevokeReason = "New authentication requested";
                }

                // Create new auth record
                var deviceAuth = new DeviceAuth
                {
                    DeviceId = deviceId,
                    DeviceTableId = device.Id,
                    JwtToken = jwtToken,
                    LastKnownIP = ipAddress,
                    IssuedAt = DateTime.UtcNow,
                    Expiry = DateTime.UtcNow.AddHours(6),
                    RefreshToken = refreshToken,
                    RefreshTokenExpiry = DateTime.UtcNow.AddDays(7),
                    IsRevoked = false
                };

                _context.DeviceAuths.Add(deviceAuth);
                await _context.SaveChangesAsync();

                return (true, jwtToken, refreshToken, "Authentication successful");
            }
            catch (Exception ex)
            {
                return (false, null, null, $"Authentication error: {ex.Message}");
            }
        }

        // Refresh device token
        public async Task<(bool success, string? newToken, string? newRefreshToken, string? message)> RefreshDeviceTokenAsync(
            string deviceId,
            string refreshToken)
        {
            if (_context == null)
                return (false, null, null, "Database context not available");

            try
            {
                var deviceAuth = await _context.DeviceAuths
                    .Include(da => da.Device)
                    .FirstOrDefaultAsync(da => da.DeviceId == deviceId && da.RefreshToken == refreshToken);

                if (deviceAuth == null)
                    return (false, null, null, "Invalid refresh token");

                if (!deviceAuth.CanRefresh())
                    return (false, null, null, "Refresh token expired or revoked");

                if (deviceAuth.Device == null || !deviceAuth.Device.IsActive)
                    return (false, null, null, "Device is not active");

                // Revoke old token
                deviceAuth.IsRevoked = true;
                deviceAuth.RevokedAt = DateTime.UtcNow;
                deviceAuth.RevokeReason = "Token refreshed";

                // Generate new tokens
                var newJwtToken = GenerateDeviceJwtToken(deviceId, "device");
                var newRefreshToken = GenerateRefreshToken();

                // Create new auth record
                var newDeviceAuth = new DeviceAuth
                {
                    DeviceId = deviceId,
                    DeviceTableId = deviceAuth.DeviceTableId,
                    JwtToken = newJwtToken,
                    LastKnownIP = deviceAuth.LastKnownIP,
                    IssuedAt = DateTime.UtcNow,
                    Expiry = DateTime.UtcNow.AddHours(6),
                    RefreshToken = newRefreshToken,
                    RefreshTokenExpiry = DateTime.UtcNow.AddDays(7),
                    IsRevoked = false
                };

                _context.DeviceAuths.Add(newDeviceAuth);
                await _context.SaveChangesAsync();

                return (true, newJwtToken, newRefreshToken, "Token refreshed successfully");
            }
            catch (Exception ex)
            {
                return (false, null, null, $"Refresh error: {ex.Message}");
            }
        }

        // Revoke device token
        public async Task<(bool success, string? message)> RevokeDeviceTokenAsync(string deviceId, string reason = "Manual revocation")
        {
            if (_context == null)
                return (false, "Database context not available");

            try
            {
                var activeTokens = await _context.DeviceAuths
                    .Where(da => da.DeviceId == deviceId && !da.IsRevoked)
                    .ToListAsync();

                foreach (var token in activeTokens)
                {
                    token.IsRevoked = true;
                    token.RevokedAt = DateTime.UtcNow;
                    token.RevokeReason = reason;
                }

                await _context.SaveChangesAsync();
                return (true, $"Revoked {activeTokens.Count} active token(s)");
            }
            catch (Exception ex)
            {
                return (false, $"Revocation error: {ex.Message}");
            }
        }

        // Validate device token from DeviceAuth table
        public async Task<(bool isValid, DeviceAuth? deviceAuth, string? message)> ValidateDeviceTokenAsync(string token)
        {
            if (_context == null)
                return (false, null, "Database context not available");

            try
            {
                // First validate JWT structure
                if (!ValidateJwtToken(token))
                    return (false, null, "Invalid token structure");

                // Check if token exists in database and is not revoked
                var deviceAuth = await _context.DeviceAuths
                    .Include(da => da.Device)
                    .FirstOrDefaultAsync(da => da.JwtToken == token);

                if (deviceAuth == null)
                    return (false, null, "Token not found");

                if (!deviceAuth.IsValid())
                    return (false, null, "Token expired or revoked");

                if (deviceAuth.Device == null || !deviceAuth.Device.IsActive)
                    return (false, null, "Device is not active");

                return (true, deviceAuth, "Token is valid");
            }
            catch (Exception ex)
            {
                return (false, null, $"Validation error: {ex.Message}");
            }
        }

        // Clean up expired tokens (call this periodically)
        public async Task<int> CleanupExpiredTokensAsync()
        {
            if (_context == null)
                return 0;

            try
            {
                var expiredTokens = await _context.DeviceAuths
                    .Where(da => da.Expiry < DateTime.UtcNow && !da.IsRevoked)
                    .ToListAsync();

                foreach (var token in expiredTokens)
                {
                    token.IsRevoked = true;
                    token.RevokedAt = DateTime.UtcNow;
                    token.RevokeReason = "Expired";
                }

                await _context.SaveChangesAsync();
                return expiredTokens.Count;
            }
            catch
            {
                return 0;
            }
        }

        // Check if IP is allowed for a device (without DB access)
        public bool IsIpAllowedForDevice(string allowedIpsString, string clientIp)
        {
            if (string.IsNullOrEmpty(allowedIpsString))
                return true; // No whitelist means all IPs allowed

            var allowedIps = allowedIpsString.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(ip => ip.Trim())
                .ToList();

            return !allowedIps.Any() || allowedIps.Contains(clientIp);
        }

        // Get device authentication history
        public async Task<List<DeviceAuth>> GetDeviceAuthHistoryAsync(string deviceId, int limit = 10)
        {
            if (_context == null)
                return new List<DeviceAuth>();

            try
            {
                return await _context.DeviceAuths
                    .Where(da => da.DeviceId == deviceId)
                    .OrderByDescending(da => da.IssuedAt)
                    .Take(limit)
                    .ToListAsync();
            }
            catch
            {
                return new List<DeviceAuth>();
            }
        }
    }
}