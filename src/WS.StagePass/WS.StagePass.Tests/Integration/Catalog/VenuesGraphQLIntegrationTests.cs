using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WS.StagePass.Catalog.Data;
using WS.StagePass.Tests.Helpers;
using WS.StagePass.Tests.Integration.Factories;

namespace WS.StagePass.Tests.Integration.Catalog;

[Trait("Category", "Integration")]
public class VenuesGraphQLIntegrationTests
{
    [Fact]
    public async Task GetVenues_FilteredByCity_ReturnsMatchingVenues()
    {
        // Arrange
        await using var factory = new CatalogWebApplicationFactory();
        using var client = factory.CreateClient();

        const string query = """
            query {
              venues(where: { city: { eq: "Madrid" } }) {
                id
                name
                city
                capacity
              }
            }
            """;

        // Act
        using var doc = await TestHelpers.PostGraphQLAsync(client, query);

        // Assert
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));

        var venues = doc.RootElement.GetProperty("data").GetProperty("venues").EnumerateArray().ToList();
        var venue = Assert.Single(venues);
        Assert.Equal(CatalogWebApplicationFactory.Venue1Id, venue.GetProperty("id").GetGuid());
        Assert.Equal("Movistar Arena", venue.GetProperty("name").GetString());
        Assert.Equal(17453, venue.GetProperty("capacity").GetInt32());
    }

    [Fact]
    public async Task CreateVenue_AuthenticatedAsPromoter_ReturnsAuthorizationError()
    {
        // Arrange
        await using var factory = new CatalogWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            CatalogWebApplicationFactory.Promoter1Id,
            "Promoter",
            "promoter@stagepass.com",
            "StagePass Promoter");

        const string mutation = """
            mutation {
              createVenue(input: {
                name: "Estadio Metropolitano"
                city: "Madrid"
                address: "Av. de Luis Aragonés, 4"
                capacity: 68000
              }) {
                id
                name
              }
            }
            """;

        // Act
        using var doc = await TestHelpers.PostGraphQLAsync(client, mutation);

        // Assert
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        var errorList = errors.EnumerateArray().ToList();
        Assert.NotEmpty(errorList);

        var code = errorList[0].GetProperty("extensions").GetProperty("code").GetString();
        Assert.StartsWith("AUTH_", code, StringComparison.Ordinal);

        using var scope = factory.Services.CreateScope();
        var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CatalogDbContext>>();
        await using var dbContext = await dbFactory.CreateDbContextAsync();
        Assert.False(await dbContext.Venues.AnyAsync(v => v.Name == "Estadio Metropolitano"));
    }

    [Fact]
    public async Task CreateVenue_AuthenticatedAsAdmin_CreatesAndPersistsVenue()
    {
        // Arrange
        await using var factory = new CatalogWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            Guid.NewGuid(),
            "Admin",
            "admin@stagepass.com",
            "StagePass Admin");

        const string mutation = """
            mutation {
              createVenue(input: {
                name: "Estadio Metropolitano"
                city: "Madrid"
                address: "Av. de Luis Aragonés, 4"
                capacity: 68000
              }) {
                id
                name
                city
                address
                capacity
              }
            }
            """;

        // Act
        using var doc = await TestHelpers.PostGraphQLAsync(client, mutation);

        // Assert
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));

        var createdVenue = doc.RootElement.GetProperty("data").GetProperty("createVenue");
        var createdId = createdVenue.GetProperty("id").GetGuid();
        Assert.Equal("Estadio Metropolitano", createdVenue.GetProperty("name").GetString());
        Assert.Equal("Madrid", createdVenue.GetProperty("city").GetString());
        Assert.Equal(68000, createdVenue.GetProperty("capacity").GetInt32());

        using var scope = factory.Services.CreateScope();
        var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CatalogDbContext>>();
        await using var dbContext = await dbFactory.CreateDbContextAsync();
        var persistedVenue = await dbContext.Venues.FirstOrDefaultAsync(v => v.Id == createdId);

        Assert.NotNull(persistedVenue);
        Assert.Equal(68000, persistedVenue.Capacity);
    }
}

