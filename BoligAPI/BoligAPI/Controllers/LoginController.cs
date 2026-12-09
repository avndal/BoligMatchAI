using Microsoft.AspNetCore.Mvc;
using BoligLibary;

[Route("api/[controller]")]
[ApiController]
public class LoginController : ControllerBase
{
    private readonly AuthenticateUser _authService;

    public LoginController(AuthenticateUser authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        if (request == null || string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
        {
            return BadRequest(new { message = "Username and password are required." });
        }
        
        var result = _authService.AuthUser(request.Username, request.Password);
        if (result == false)
        { 
            return Unauthorized(new { message = "Invalid username or password." });
        }
        return Ok(new {message = "Succes"});
    }
}
