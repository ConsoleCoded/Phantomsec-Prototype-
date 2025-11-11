using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureBackend.Services;
using System.Security.Claims;

namespace SecureBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DeviceController : ControllerBase
    {
        private readonly ILogger<DeviceController> _logger;
        private readonly AuthService _authService;

        public DeviceController(ILogger<DeviceController> logger, AuthService authService)
        {
            _logger = logger;
            _authService = authService;
        }

        /// <summary>
        /// Public endpoint - Device registration/login
        /// </summary>
        [HttpPost("login")]
        [AllowAnonymous]
        public IActionResult Login([FromBody] DeviceLoginRequest request)
        {
            try
            {
                // Validate credentials (in production, check against database)
                if (request.Username == "UNOR4WIFI" && request.Password == "123456")
                {
                    var token = _authService.GenerateJwtToken(request.DeviceId ?? request.Username, "device");
                    
                    _logger.LogInformation("✅ Device {deviceId} logged in successfully", request.DeviceId);

                    return Ok(new DeviceLoginResponse
                    {
                        Success = true,
                        Token = token,
                        ExpiresIn = 86400, // 24 hours in seconds
                        Message = "Authentication successful"
                    });
                }

                _logger.LogWarning("❌ Failed login attempt for device {deviceId}", request.DeviceId);
                return Unauthorized(new { success = false, message = "Invalid credentials" });
            }
            catch (Exception ex)
            {
                _logger.LogError("❌ Error during login: {msg}", ex.Message);
                return StatusCode(500, new { success = false, message = "Internal server error" });
            }
        }

        /// <summary>
        /// Protected endpoint - Get device status (requires JWT)
        /// </summary>
        [HttpGet("status")]
        [Authorize]
        public IActionResult GetStatus()
        {
            var deviceId = User.FindFirst("device_id")?.Value;
            var role = User.FindFirst(ClaimTypes.Role)?.Value;

            _logger.LogInformation("📊 Device {deviceId} requested status", deviceId);

            return Ok(new
            {
                success = true,
                deviceId = deviceId,
                role = role,
                authenticated = true,
                timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// Protected endpoint - Send sensor data (requires JWT)
        /// </summary>
        [HttpPost("data")]
        [Authorize]
        public IActionResult SendData([FromBody] SensorDataRequest request)
        {
            var deviceId = User.FindFirst("device_id")?.Value;

            _logger.LogInformation("📡 Received data from device {deviceId}: Temp={temp}, Humidity={humidity}", 
                deviceId, request.Temperature, request.Humidity);

            // Process sensor data here (save to database, trigger alerts, etc.)

            return Ok(new
            {
                success = true,
                message = "Data received successfully",
                deviceId = deviceId,
                timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// Protected endpoint - Validate current JWT token
        /// </summary>
        [HttpGet("validate")]
        [Authorize]
        public IActionResult ValidateToken()
        {
            var deviceId = User.FindFirst("device_id")?.Value;
            var expiry = User.FindFirst(ClaimTypes.Expiration)?.Value;

            return Ok(new
            {
                success = true,
                valid = true,
                deviceId = deviceId,
                message = "Token is valid"
            });
        }

        /// <summary>
        /// Protected endpoint - Refresh JWT token
        /// </summary>
        [HttpPost("refresh")]
        [Authorize]
        public IActionResult RefreshToken()
        {
            var deviceId = User.FindFirst("device_id")?.Value;
            var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "device";

            if (string.IsNullOrEmpty(deviceId))
            {
                return BadRequest(new { success = false, message = "Invalid token" });
            }

            var newToken = _authService.GenerateJwtToken(deviceId, role);

            _logger.LogInformation("🔄 Token refreshed for device {deviceId}", deviceId);

            return Ok(new
            {
                success = true,
                token = newToken,
                expiresIn = 86400,
                message = "Token refreshed successfully"
            });
        }
    }

    // Request/Response models
    public class DeviceLoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string? DeviceId { get; set; }
    }

    public class DeviceLoginResponse
    {
        public bool Success { get; set; }
        public string Token { get; set; } = string.Empty;
        public int ExpiresIn { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class SensorDataRequest
    {
        public double Temperature { get; set; }
        public double Humidity { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}