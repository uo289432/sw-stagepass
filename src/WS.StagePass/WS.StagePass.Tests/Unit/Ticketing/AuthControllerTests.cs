using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using WS.StagePass.Tests.Helpers;
using WS.StagePass.Ticketing.Controllers;
using WS.StagePass.Ticketing.Data;
using WS.StagePass.Ticketing.Model;
using WS.StagePass.Ticketing.Payloads.Auth;
using WS.StagePass.Ticketing.Services;

namespace WS.StagePass.Tests.Unit.Ticketing;

[Trait("Category", "Unit")]
public class AuthControllerTests
{
    private static AuthController CreateController(
        TicketingDbContext dbContext,
        Mock<IJwtTokenService> jwtTokenServiceMock) =>
        new(dbContext, jwtTokenServiceMock.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

    [Fact]
    public async Task Register_ValidFanRequest_NormalizesEmailHashesPasswordAndReturnsCreated()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var jwtMock = new Mock<IJwtTokenService>();
        var controller = CreateController(dbContext, jwtMock);

        var request = new RegisterRequest
        {
            Email = "  NewFan@StagePass.COM ",
            FullName = "  New Fan  ",
            Password = "Password123!",
            Role = "fan"
        };

        // Act
        var result = await controller.Register(request, CancellationToken.None);

        // Assert
        var createdResult = Assert.IsType<CreatedResult>(result);
        var dto = Assert.IsType<UserDto>(createdResult.Value);
        Assert.Equal("newfan@stagepass.com", dto.Email);
        Assert.Equal("New Fan", dto.FullName);
        Assert.Equal("Fan", dto.Role);

        var persistedUser = await dbContext.Users.FirstAsync(u => u.Id == dto.Id);
        Assert.True(BCrypt.Net.BCrypt.Verify("Password123!", persistedUser.PasswordHash));
    }

    [Fact]
    public async Task Register_AdminRole_ReturnsForbiddenWithoutCreatingUser()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var controller = CreateController(dbContext, new Mock<IJwtTokenService>());

        var request = new RegisterRequest
        {
            Email = "admin@stagepass.com",
            FullName = "Admin Attempt",
            Password = "Password123!",
            Role = "admin"
        };

        // Act
        var result = await controller.Register(request, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, objectResult.StatusCode);
        Assert.Empty(await dbContext.Users.ToListAsync());
    }

    [Fact]
    public async Task Register_InvalidRole_ReturnsBadRequestWithoutCreatingUser()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var controller = CreateController(dbContext, new Mock<IJwtTokenService>());

        var request = new RegisterRequest
        {
            Email = "user@stagepass.com",
            FullName = "Invalid Role User",
            Password = "Password123!",
            Role = "VIP"
        };

        // Act
        var result = await controller.Register(request, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, objectResult.StatusCode);
        Assert.Empty(await dbContext.Users.ToListAsync());
    }

    [Fact]
    public async Task Register_DuplicateEmailCaseInsensitive_ReturnsConflict()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        dbContext.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            Email = "fan@stagepass.com",
            FullName = "Existing Fan",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
            Role = "Fan"
        });
        await dbContext.SaveChangesAsync();

        var controller = CreateController(dbContext, new Mock<IJwtTokenService>());
        var request = new RegisterRequest
        {
            Email = "FAN@STAGEPASS.COM",
            FullName = "Duplicate Fan",
            Password = "Password123!",
            Role = "Fan"
        };

        // Act
        var result = await controller.Register(request, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, objectResult.StatusCode);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsOkWithTokenFromJwtService()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "fan@stagepass.com",
            FullName = "StagePass Fan",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
            Role = "Fan"
        };
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        var jwtMock = new Mock<IJwtTokenService>();
        jwtMock.Setup(s => s.GenerateToken(It.Is<User>(u => u.Id == user.Id)))
            .Returns(("signed-jwt-token", 3600));

        var controller = CreateController(dbContext, jwtMock);
        var request = new LoginRequest
        {
            Email = "  FAN@STAGEPASS.COM ",
            Password = "Password123!"
        };

        // Act
        var result = await controller.Login(request, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<LoginResponse>(okResult.Value);
        Assert.Equal("signed-jwt-token", response.AccessToken);
        Assert.Equal("Bearer", response.TokenType);
        Assert.Equal(3600, response.ExpiresIn);
        Assert.Equal(user.Id, response.User.Id);
        Assert.Equal("no-store", controller.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorizedWithoutGeneratingToken()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        dbContext.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            Email = "fan@stagepass.com",
            FullName = "StagePass Fan",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
            Role = "Fan"
        });
        await dbContext.SaveChangesAsync();

        var jwtMock = new Mock<IJwtTokenService>();
        var controller = CreateController(dbContext, jwtMock);

        var request = new LoginRequest
        {
            Email = "fan@stagepass.com",
            Password = "WrongPassword!"
        };

        // Act
        var result = await controller.Login(request, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, objectResult.StatusCode);
        jwtMock.Verify(s => s.GenerateToken(It.IsAny<User>()), Times.Never);
    }
}

