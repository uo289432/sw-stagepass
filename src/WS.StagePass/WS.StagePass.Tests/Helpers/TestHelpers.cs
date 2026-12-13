using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using AutoFixture;
using MassTransit;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Moq;
using WS.StagePass.Catalog.Data;
using WS.StagePass.Catalog.Model;
using WS.StagePass.Ticketing.Data;

namespace WS.StagePass.Tests.Helpers;

public static class TestHelpers
{
    public const string TestJwtSecretKey = "StagePass_IntegrationTests_SecretKey_2026_Min32Chars!";
    public const string TestJwtIssuer = "StagePass.Ticketing";
    public const string TestJwtAudience = "StagePass.Clients";
    public static Fixture CreateFixture()
    {
        var fixture = new Fixture();
        fixture.Behaviors.OfType<ThrowingRecursionBehavior>()
            .ToList()
            .ForEach(b => fixture.Behaviors.Remove(b));
        fixture.Behaviors.Add(new OmitOnRecursionBehavior());
        return fixture;
    }

    public static TContext CreateInMemoryDbContext<TContext>(
        Func<DbContextOptions<TContext>, TContext> creator,
        string? dbName = null)
        where TContext : DbContext
    {
        var options = new DbContextOptionsBuilder<TContext>()
            .UseInMemoryDatabase(dbName ?? Guid.NewGuid().ToString())
            .Options;

        return creator(options);
    }

    public static TicketingDbContext CreateTicketingDbContext(string? dbName = null) =>
        CreateInMemoryDbContext<TicketingDbContext>(options => new TicketingDbContext(options), dbName);

    public static CatalogDbContext CreateCatalogDbContext(string? dbName = null) =>
        CreateInMemoryDbContext<CatalogDbContext>(options => new CatalogDbContext(options), dbName);

    public static Mock<IDbContextFactory<TContext>> CreateInMemoryDbContextFactory<TContext>(
        Func<DbContextOptions<TContext>, TContext> creator,
        string? dbName = null)
        where TContext : DbContext
    {
        var options = new DbContextOptionsBuilder<TContext>()
            .UseInMemoryDatabase(dbName ?? Guid.NewGuid().ToString())
            .Options;

        var factoryMock = new Mock<IDbContextFactory<TContext>>();
        factoryMock
            .Setup(f => f.CreateDbContext())
            .Returns(() => creator(options));
        factoryMock
            .Setup(f => f.CreateDbContextAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => creator(options));

        return factoryMock;
    }

    public static Mock<IDbContextFactory<CatalogDbContext>> CreateCatalogDbContextFactory(string? dbName = null) =>
        CreateInMemoryDbContextFactory<CatalogDbContext>(options => new CatalogDbContext(options), dbName);

    public static Mock<ConsumeContext<TEvent>> CreateConsumeContext<TEvent>(
        TEvent message,
        CancellationToken cancellationToken = default)
        where TEvent : class
    {
        var contextMock = new Mock<ConsumeContext<TEvent>>();
        contextMock.SetupGet(c => c.Message).Returns(message);
        contextMock.SetupGet(c => c.CancellationToken).Returns(cancellationToken);
        return contextMock;
    }

    public static ClaimsPrincipal CreateClaimsPrincipal(Guid userId, string role = "Fan")
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim("role", role)
            ],
            authenticationType: "TestAuth",
            nameType: "name",
            roleType: "role");

        return new ClaimsPrincipal(identity);
    }

    public static string GenerateTestJwtToken(
        Guid userId,
        string role,
        string? email = null,
        string? fullName = null)
    {
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwtSecretKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email ?? $"{role.ToLowerInvariant()}@stagepass.test"),
            new(JwtRegisteredClaimNames.Name, fullName ?? $"StagePass {role}"),
            new("role", role),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: TestJwtIssuer,
            audience: TestJwtAudience,
            claims: claims,
            notBefore: now,
            expires: now.AddHours(1),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static HttpClient CreateAuthenticatedClient<TEntryPoint>(
        WebApplicationFactory<TEntryPoint> factory,
        Guid userId,
        string role,
        string? email = null,
        string? fullName = null)
        where TEntryPoint : class
    {
        var client = factory.CreateClient();
        var token = GenerateTestJwtToken(userId, role, email, fullName);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<JsonDocument> PostGraphQLAsync(HttpClient client, string query)
    {
        var response = await client.PostAsJsonAsync("/graphql", new { query });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(json);
    }

    public static async Task<Concert> SeedCatalogConcertAsync(
        IDbContextFactory<CatalogDbContext> dbFactory,
        int totalSeats,
        int availableSeats,
        string status)
    {
        var fixture = CreateFixture();
        var concert = fixture.Build<Concert>()
            .With(c => c.Id, Guid.NewGuid())
            .With(c => c.TotalSeatsSummary, totalSeats)
            .With(c => c.AvailableSeatsSummary, availableSeats)
            .With(c => c.Status, status)
            .Without(c => c.Artist)
            .Without(c => c.Venue)
            .Create();

        await using var db = await dbFactory.CreateDbContextAsync();
        db.Concerts.Add(concert);
        await db.SaveChangesAsync();
        return concert;
    }
}
