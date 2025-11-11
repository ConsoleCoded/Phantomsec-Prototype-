using Microsoft.AspNetCore.Mvc;
using SecureBackend.Services;
using SecureBackend.DTOs;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth)
    {
        _auth = auth;
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginDTO login)
    {
        // Here you can validate user from DB, e.g.,
        // if (_userService.ValidateUser(login.Username, login.Password))
        
        var token = _auth.GenerateJwtToken(login.Username, "User");
        return Ok(new { token });
    }
}
