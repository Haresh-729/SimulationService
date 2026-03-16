using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimulationService.Data;
using SimulationService.Models;
using SimulationService.Services;

namespace SimulationService.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly DataStore  _store;
    private readonly JwtService _jwt;

    public AuthController(DataStore store, JwtService jwt)
    {
        _store = store;
        _jwt   = jwt;
    }

    // POST /api/auth/login
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<AuthResponse>), 200)]
    [ProducesResponseType(401)]
    public IActionResult Login([FromBody] LoginRequest req)
    {
        var user = _store.Users.FirstOrDefault(u => u.Username == req.Username && u.IsActive);

        if (user is null || !_store.VerifyPassword(req.Password, user.PasswordHash))
            return Unauthorized(new ApiResponse<object>(false, "Invalid credentials", null, 401));

        var auth = _jwt.GenerateToken(user);
        return Ok(new ApiResponse<AuthResponse>(true, "Login successful", auth));
    }

    // POST /api/auth/register
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), 201)]
    [ProducesResponseType(409)]
    public IActionResult Register([FromBody] RegisterRequest req)
    {
        if (_store.Users.Any(u => u.Username == req.Username))
            return Conflict(new ApiResponse<object>(false, "Username already taken", null, 409));

        var user = new User
        {
            Username     = req.Username,
            Email        = req.Email,
            Role         = req.Role == "admin" ? "user" : req.Role, // prevent self-escalation
            PasswordHash = Convert.ToBase64String(
                System.Text.Encoding.UTF8.GetBytes($"SIMHASH:{req.Password}"))
        };

        _store.Users.Add(user);

        var dto = ToDto(user);
        return CreatedAtAction(nameof(Login), new ApiResponse<UserDto>(true, "User registered", dto, 201));
    }

    // GET /api/auth/me
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), 200)]
    public IActionResult Me()
    {
        var userId = Guid.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                     ?? User.FindFirst("sub")?.Value ?? Guid.Empty.ToString());

        var user = _store.Users.FirstOrDefault(u => u.Id == userId);
        if (user is null) return NotFound(new ApiResponse<object>(false, "User not found", null, 404));

        return Ok(new ApiResponse<UserDto>(true, "Current user", ToDto(user)));
    }

    private static UserDto ToDto(User u) =>
        new(u.Id, u.Username, u.Email, u.Role, u.CreatedAt, u.IsActive);
}
