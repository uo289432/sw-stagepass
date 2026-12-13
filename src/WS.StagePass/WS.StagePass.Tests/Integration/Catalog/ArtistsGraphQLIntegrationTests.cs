using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WS.StagePass.Catalog.Data;
using WS.StagePass.Catalog.Services.Models;
using WS.StagePass.Tests.Helpers;
using WS.StagePass.Tests.Integration.Factories;

namespace WS.StagePass.Tests.Integration.Catalog;

[Trait("Category", "Integration")]
public class ArtistsGraphQLIntegrationTests
{
    [Fact]
    public async Task GetArtists_WithoutSelectingNameField_ProjectsNameAndResolvesExternalInfo()
    {
        // Arrange
        await using var factory = new CatalogWebApplicationFactory();
        using var client = factory.CreateClient();

        // Omit `name` to verify [IsProjected(true)] on Artist.Name feeds ArtistExtensions.GetExternalInfoAsync
        const string query = """
            query {
              artists {
                id
                genre
                externalInfo {
                  source
                  deezerId
                  fansCount
                  topAlbums {
                    title
                  }
                  topTracks {
                    title
                  }
                }
              }
            }
            """;

        // Act
        using var doc = await TestHelpers.PostGraphQLAsync(client, query);

        // Assert
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));

        var artists = doc.RootElement.GetProperty("data").GetProperty("artists").EnumerateArray().ToList();
        Assert.Equal(2, artists.Count);

        var artist1 = artists.Single(a => a.GetProperty("id").GetGuid() == CatalogWebApplicationFactory.Artist1Id);
        var externalInfo = artist1.GetProperty("externalInfo");
        Assert.Equal(ArtistMetadataSource.Deezer, externalInfo.GetProperty("source").GetString());
        Assert.Equal(1001, externalInfo.GetProperty("deezerId").GetInt64());
        Assert.Equal(10000, externalInfo.GetProperty("fansCount").GetInt32());
        Assert.Single(externalInfo.GetProperty("topAlbums").EnumerateArray());
        Assert.Single(externalInfo.GetProperty("topTracks").EnumerateArray());
    }

    [Fact]
    public async Task CreateArtist_AuthenticatedAsPromoter_ReturnsAuthorizationError()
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
              createArtist(input: {
                name: "Arctic Monkeys"
                genre: "Indie Rock"
                country: "UK"
                bio: "British rock band formed in Sheffield."
                imageUrl: null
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
        Assert.False(await dbContext.Artists.AnyAsync(a => a.Name == "Arctic Monkeys"));
    }

    [Fact]
    public async Task CreateArtist_AuthenticatedAsAdmin_CreatesAndPersistsArtist()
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
              createArtist(input: {
                name: "Arctic Monkeys"
                genre: "Indie Rock"
                country: "UK"
                bio: "British rock band formed in Sheffield."
                imageUrl: null
              }) {
                id
                name
                genre
                country
                imageUrl
              }
            }
            """;

        // Act
        using var doc = await TestHelpers.PostGraphQLAsync(client, mutation);

        // Assert
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));

        var createdArtist = doc.RootElement.GetProperty("data").GetProperty("createArtist");
        var createdId = createdArtist.GetProperty("id").GetGuid();
        Assert.Equal("Arctic Monkeys", createdArtist.GetProperty("name").GetString());
        Assert.Equal("Indie Rock", createdArtist.GetProperty("genre").GetString());
        Assert.Equal("UK", createdArtist.GetProperty("country").GetString());
        Assert.False(string.IsNullOrWhiteSpace(createdArtist.GetProperty("imageUrl").GetString()));

        using var scope = factory.Services.CreateScope();
        var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CatalogDbContext>>();
        await using var dbContext = await dbFactory.CreateDbContextAsync();
        var persistedArtist = await dbContext.Artists.FirstOrDefaultAsync(a => a.Id == createdId);

        Assert.NotNull(persistedArtist);
        Assert.Equal("Arctic Monkeys", persistedArtist.Name);
    }
}

