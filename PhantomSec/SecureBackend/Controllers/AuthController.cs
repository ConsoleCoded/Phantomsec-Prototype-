using Microsoft.AspNetCore.Mvc;
using SecureBackend.Services;
using SecureBackend.DTOs;

namespace SecureBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _authService;

        public AuthController(AuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginDTO dto)
        {
            if (dto == null || string.IsNullOrEmpty(dto.Username) || string.IsNullOrEmpty(dto.Password))
            {
                return BadRequest("Invalid login request.");
            }

            // TODO: Replace with real username/password validation
            var token = _authService.GenerateJwtToken(dto.Username, "User");
            return Ok(new { Token = token });
        }

        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok("Backend is working!");
        }
    }
}
