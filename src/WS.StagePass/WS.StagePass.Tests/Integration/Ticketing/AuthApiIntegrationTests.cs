using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using WS.StagePass.Tests.Integration.Factories;
using WS.StagePass.Ticketing.Payloads.Auth;

namespace WS.StagePass.Tests.Integration.Ticketing;

[Trait("Category", "Integration")]
public class AuthApiIntegrationTests
{
    [Fact]
    public async Task RegisterAndLogin_ValidCredentials_ReturnsValidJwtAcceptedByProtectedEndpoint()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var client = factory.CreateClient();

        var registerRequest = new RegisterRequest
        {
            Email = "newfan@stagepass.com",
            FullName = "New Fan",
            Password = "Password123!",
            Role = "Fan"
        };

        // Act - Register & Login
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", registerRequest);
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var registeredUser = await registerResponse.Content.ReadFromJsonAsync<UserDto>();
        Assert.NotNull(registeredUser);

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "newfan@stagepass.com",
            Password = "Password123!"
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var loginPayload = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(loginPayload);
        Assert.Equal("Bearer", loginPayload.TokenType);
        Assert.False(string.IsNullOrWhiteSpace(loginPayload.AccessToken));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(loginPayload.AccessToken);
        Assert.Equal(registeredUser.Id.ToString(), jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Sub).Value);
        Assert.Equal("Fan", jwt.Claims.First(c => c.Type == "role").Value);

        // Act - Verify the issued token grants access to an authenticated endpoint
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginPayload.AccessToken);
        var protectedResponse = await client.GetAsync("/api/reservations/mine");

        // Assert
        Assert.Equal(HttpStatusCode.OK, protectedResponse.StatusCode);
    }

    [Fact]
    public async Task Register_InvalidModelPayload_ReturnsBadRequestValidationProblemDetails()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var client = factory.CreateClient();

        var invalidRequest = new RegisterRequest
        {
            Email = "not-an-email",
            FullName = "A",
            Password = "123",
            Role = "Fan"
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/register", invalidRequest);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(400, problem.Status);
        Assert.Contains("Email", problem.Errors.Keys);
        Assert.Contains("Password", problem.Errors.Keys);
    }
}

