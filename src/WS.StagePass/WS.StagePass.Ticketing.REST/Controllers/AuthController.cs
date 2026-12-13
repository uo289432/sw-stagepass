using System.ComponentModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WS.StagePass.Ticketing.Data;
using WS.StagePass.Ticketing.Model;
using WS.StagePass.Ticketing.Payloads.Auth;
using WS.StagePass.Ticketing.Services;

namespace WS.StagePass.Ticketing.Controllers;

[ApiController]
[Route("api/auth")]
[Tags("Auth")]
[Description("Manages user registration and JWT Bearer authentication.")]
public class AuthController : ControllerBase
{
    private readonly TicketingDbContext _dbContext;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthController(TicketingDbContext dbContext, IJwtTokenService jwtTokenService)
    {
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EndpointSummary("Registers a new user account.")]
    [EndpointDescription("Creates a new user with role Fan or Promoter and hashes their password using BCrypt.")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody, Description("User registration payload.")] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var requestedRole = request.Role.Trim();

        if (string.Equals(requestedRole, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            return Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Role not allowed",
                detail: "Admin accounts cannot be created via public registration.");
        }

        string normalizedRole;
        if (string.Equals(requestedRole, "Fan", StringComparison.OrdinalIgnoreCase))
        {
            normalizedRole = "Fan";
        }
        else if (string.Equals(requestedRole, "Promoter", StringComparison.OrdinalIgnoreCase))
        {
            normalizedRole = "Promoter";
        }
        else
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid role",
                detail: "Role must be either 'Fan' or 'Promoter'.");
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var exists = await _dbContext.Users
            .AnyAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);

        if (exists)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Email already registered",
                detail: $"A user with email '{normalizedEmail}' already exists.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = normalizedEmail,
            FullName = request.FullName.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = normalizedRole,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var userDto = new UserDto(user.Id, user.Email, user.FullName, user.Role);
        return Created(string.Empty, userDto);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EndpointSummary("Authenticates a user and issues a JWT token.")]
    [EndpointDescription("Validates user credentials and returns a signed JWT Bearer access token.")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody, Description("Login credentials.")] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid credentials",
                detail: "The email or password provided is incorrect.");
        }

        var (accessToken, expiresInSeconds) = _jwtTokenService.GenerateToken(user);

        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";

        var response = new LoginResponse(
            AccessToken: accessToken,
            TokenType: "Bearer",
            ExpiresIn: expiresInSeconds,
            User: new UserDto(user.Id, user.Email, user.FullName, user.Role));

        return Ok(response);
    }
}
