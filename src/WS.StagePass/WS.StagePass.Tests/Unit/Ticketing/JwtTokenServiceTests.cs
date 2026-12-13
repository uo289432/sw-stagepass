using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using WS.StagePass.Tests.Helpers;
using WS.StagePass.Ticketing.Configuration;
using WS.StagePass.Ticketing.Model;
using WS.StagePass.Ticketing.Services;

namespace WS.StagePass.Tests.Unit.Ticketing;

[Trait("Category", "Unit")]
public class JwtTokenServiceTests
{
    [Fact]
    public void GenerateToken_ValidUser_ReturnsSignedJwtWithExpectedClaimsAndExpiration()
    {
        // Arrange
        var settings = new JwtSettings
        {
            SecretKey = TestHelpers.TestJwtSecretKey,
            Issuer = "StagePass.Ticketing",
            Audience = "StagePass.Clients",
            ExpirationMinutes = 45
        };

        var service = new JwtTokenService(Options.Create(settings));
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "promoter@stagepass.com",
            FullName = "StagePass Promoter",
            Role = "Promoter",
            PasswordHash = "hash"
        };

        // Act
        var (accessToken, expiresInSeconds) = service.GenerateToken(user);

        // Assert
        Assert.False(string.IsNullOrWhiteSpace(accessToken));
        Assert.Equal(45 * 60, expiresInSeconds);

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = settings.Issuer,
            ValidateAudience = true,
            ValidAudience = settings.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SecretKey)),
            ClockSkew = TimeSpan.Zero
        };

        var principal = handler.ValidateToken(accessToken, validationParameters, out var validatedToken);
        var jwt = Assert.IsType<JwtSecurityToken>(validatedToken);

        Assert.Equal(user.Id.ToString(), principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
        Assert.Equal(user.Email, principal.FindFirst(JwtRegisteredClaimNames.Email)?.Value);
        Assert.Equal(user.FullName, principal.FindFirst(JwtRegisteredClaimNames.Name)?.Value);
        Assert.Equal(user.Role, principal.FindFirst("role")?.Value);
        Assert.False(string.IsNullOrWhiteSpace(jwt.Id));
    }
}

