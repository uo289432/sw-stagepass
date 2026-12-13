using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WS.StagePass.Catalog.Data;
using WS.StagePass.Catalog.Model;
using WS.StagePass.SharedContracts.Events;
using WS.StagePass.Tests.Helpers;
using WS.StagePass.Tests.Integration.Factories;

namespace WS.StagePass.Tests.Integration.Catalog;

[Trait("Category", "Integration")]
public class ConcertsGraphQLIntegrationTests
{
    [Fact]
    public async Task GetConcerts_LightweightProjection_ReturnsConcertsWithTotalAndAvailableSeats()
    {
        // Arrange
        await using var factory = new CatalogWebApplicationFactory();
        using var client = factory.CreateClient();

        const string query = """
            query {
              concerts {
                id
                title
                availableSeatsSummary
                totalSeatsSummary
              }
            }
            """;

        // Act
        using var doc = await TestHelpers.PostGraphQLAsync(client, query);

        // Assert
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));

        var concerts = doc.RootElement.GetProperty("data").GetProperty("concerts").EnumerateArray().ToList();
        Assert.Equal(2, concerts.Count);

        var concert1 = concerts.Single(c => c.GetProperty("id").GetGuid() == CatalogWebApplicationFactory.Concert1Id);
        Assert.Equal("Vetusta Morla - 2026 Tour", concert1.GetProperty("title").GetString());
        Assert.Equal(320, concert1.GetProperty("availableSeatsSummary").GetInt32());
        Assert.Equal(500, concert1.GetProperty("totalSeatsSummary").GetInt32());

        var concert2 = concerts.Single(c => c.GetProperty("id").GetGuid() == CatalogWebApplicationFactory.Concert2Id);
        Assert.Equal("Rosalía - World Tour", concert2.GetProperty("title").GetString());
        Assert.Equal(400, concert2.GetProperty("availableSeatsSummary").GetInt32());
        Assert.Equal(400, concert2.GetProperty("totalSeatsSummary").GetInt32());
    }

    [Fact]
    public async Task GetConcerts_FilteredByPromoterId_ReturnsOnlyOwnedConcerts()
    {
        // Arrange
        await using var factory = new CatalogWebApplicationFactory();
        using var client = factory.CreateClient();

        var query = $$"""
            query {
              concerts(where: { promoterId: { eq: "{{CatalogWebApplicationFactory.Promoter1Id}}" } }) {
                id
                title
                promoterId
              }
            }
            """;

        // Act
        using var doc = await TestHelpers.PostGraphQLAsync(client, query);

        // Assert
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));

        var concerts = doc.RootElement.GetProperty("data").GetProperty("concerts").EnumerateArray().ToList();
        var ownedConcert = Assert.Single(concerts);
        Assert.Equal(CatalogWebApplicationFactory.Concert1Id, ownedConcert.GetProperty("id").GetGuid());
        Assert.Equal(CatalogWebApplicationFactory.Promoter1Id, ownedConcert.GetProperty("promoterId").GetGuid());
    }

    [Fact]
    public async Task GetConcertById_ExistingId_ReturnsConcertWithArtistAndVenueDetails()
    {
        // Arrange
        await using var factory = new CatalogWebApplicationFactory();
        using var client = factory.CreateClient();

        var query = $$"""
            query {
              concertById(id: "{{CatalogWebApplicationFactory.Concert1Id}}") {
                id
                title
                artist {
                  id
                  name
                }
                venue {
                  id
                  name
                  city
                }
              }
            }
            """;

        // Act
        using var doc = await TestHelpers.PostGraphQLAsync(client, query);

        // Assert
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));

        var concert = doc.RootElement.GetProperty("data").GetProperty("concertById");
        Assert.Equal(CatalogWebApplicationFactory.Concert1Id, concert.GetProperty("id").GetGuid());
        Assert.Equal("Vetusta Morla", concert.GetProperty("artist").GetProperty("name").GetString());
        Assert.Equal("Movistar Arena", concert.GetProperty("venue").GetProperty("name").GetString());
        Assert.Equal("Madrid", concert.GetProperty("venue").GetProperty("city").GetString());
    }

    [Fact]
    public async Task CreateConcert_AuthenticatedAsFan_ReturnsAuthorizationError()
    {
        // Arrange
        await using var factory = new CatalogWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            Guid.NewGuid(),
            "Fan",
            "fan@stagepass.com",
            "StagePass Fan");

        var futureDate = DateTime.UtcNow.AddMonths(3).ToString("O");
        var mutation = $$"""
            mutation {
              createConcert(input: {
                title: "Unauthorized Concert"
                description: "Should fail authorization."
                dateUtc: "{{futureDate}}"
                artistId: "{{CatalogWebApplicationFactory.Artist1Id}}"
                venueId: "{{CatalogWebApplicationFactory.Venue1Id}}"
              }) {
                id
              }
            }
            """;

        // Act
        using var doc = await TestHelpers.PostGraphQLAsync(client, mutation);

        // Assert
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        var errorList = errors.EnumerateArray().ToList();
        Assert.NotEmpty(errorList);
        Assert.StartsWith("AUTH_", errorList[0].GetProperty("extensions").GetProperty("code").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateConcert_AuthenticatedAsPromoter_CreatesConcertAndPublishesConcertPublishedEvent()
    {
        // Arrange
        await using var factory = new CatalogWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            CatalogWebApplicationFactory.Promoter1Id,
            "Promoter",
            "promoter@stagepass.com",
            "StagePass Promoter");

        var futureDate = DateTime.UtcNow.AddMonths(3).ToString("O");
        var mutation = $$"""
            mutation {
              createConcert(input: {
                title: "Summer Festival 2027"
                description: "Special headline show."
                dateUtc: "{{futureDate}}"
                artistId: "{{CatalogWebApplicationFactory.Artist1Id}}"
                venueId: "{{CatalogWebApplicationFactory.Venue1Id}}"
                availableSeatsSummary: 1200
              }) {
                id
                title
                status
                promoterId
                totalSeatsSummary
                availableSeatsSummary
              }
            }
            """;

        // Act
        using var doc = await TestHelpers.PostGraphQLAsync(client, mutation);

        // Assert
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));

        var created = doc.RootElement.GetProperty("data").GetProperty("createConcert");
        var concertId = created.GetProperty("id").GetGuid();
        Assert.Equal("Summer Festival 2027", created.GetProperty("title").GetString());
        Assert.Equal(ConcertStatus.Published, created.GetProperty("status").GetString());
        Assert.Equal(CatalogWebApplicationFactory.Promoter1Id, created.GetProperty("promoterId").GetGuid());
        Assert.Equal(1200, created.GetProperty("totalSeatsSummary").GetInt32());
        Assert.Equal(1200, created.GetProperty("availableSeatsSummary").GetInt32());

        using var scope = factory.Services.CreateScope();
        var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CatalogDbContext>>();
        await using var dbContext = await dbFactory.CreateDbContextAsync();
        Assert.True(await dbContext.Concerts.AnyAsync(c => c.Id == concertId));

        var harness = factory.Services.GetRequiredService<ITestHarness>();
        Assert.True(await harness.Published.Any<ConcertPublishedEvent>(x =>
            x.Context.Message.ConcertId == concertId
            && x.Context.Message.Title == "Summer Festival 2027"
            && x.Context.Message.VenueCapacity == 1200));
    }

    [Fact]
    public async Task UpdateConcert_OwnedByAuthenticatedPromoter_UpdatesAndPersistsChanges()
    {
        // Arrange
        await using var factory = new CatalogWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            CatalogWebApplicationFactory.Promoter1Id,
            "Promoter",
            "promoter@stagepass.com",
            "StagePass Promoter");

        var mutation = $$"""
            mutation {
              updateConcert(input: {
                id: "{{CatalogWebApplicationFactory.Concert1Id}}"
                title: "Vetusta Morla - Updated Tour"
              }) {
                id
                title
              }
            }
            """;

        // Act
        using var doc = await TestHelpers.PostGraphQLAsync(client, mutation);

        // Assert
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
        var updated = doc.RootElement.GetProperty("data").GetProperty("updateConcert");
        Assert.Equal("Vetusta Morla - Updated Tour", updated.GetProperty("title").GetString());

        using var scope = factory.Services.CreateScope();
        var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CatalogDbContext>>();
        await using var dbContext = await dbFactory.CreateDbContextAsync();
        var concert = await dbContext.Concerts.FirstAsync(c => c.Id == CatalogWebApplicationFactory.Concert1Id);
        Assert.Equal("Vetusta Morla - Updated Tour", concert.Title);
    }

    [Fact]
    public async Task CancelConcert_OwnedByAuthenticatedPromoter_SetsStatusToCancelled()
    {
        // Arrange
        await using var factory = new CatalogWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            CatalogWebApplicationFactory.Promoter1Id,
            "Promoter",
            "promoter@stagepass.com",
            "StagePass Promoter");

        var mutation = $$"""
            mutation {
              cancelConcert(id: "{{CatalogWebApplicationFactory.Concert1Id}}") {
                id
                status
              }
            }
            """;

        // Act
        using var doc = await TestHelpers.PostGraphQLAsync(client, mutation);

        // Assert
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
        Assert.Equal(ConcertStatus.Cancelled, doc.RootElement.GetProperty("data").GetProperty("cancelConcert").GetProperty("status").GetString());

        using var scope = factory.Services.CreateScope();
        var dbFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CatalogDbContext>>();
        await using var dbContext = await dbFactory.CreateDbContextAsync();
        var concert = await dbContext.Concerts.FirstAsync(c => c.Id == CatalogWebApplicationFactory.Concert1Id);
        Assert.Equal(ConcertStatus.Cancelled, concert.Status);
    }

    [Fact]
    public async Task PublishTicketsReservedEvent_ReachingZeroSeats_UpdatesConcertStatusToSoldOutInGraphQL()
    {
        // Arrange
        await using var factory = new CatalogWebApplicationFactory();
        using var client = factory.CreateClient();
        var harness = factory.Services.GetRequiredService<ITestHarness>();
        var reservationId = Guid.NewGuid();

        // Act - Publish event through MassTransit in-memory bus to trigger TicketsReservedConsumer via DI
        await harness.Bus.Publish(new TicketsReservedEvent(
            reservationId,
            CatalogWebApplicationFactory.Concert1Id,
            Guid.NewGuid(),
            Quantity: 320,
            DateTime.UtcNow));

        Assert.True(await harness.Consumed.Any<TicketsReservedEvent>(x => x.Context.Message.ReservationId == reservationId));

        var query = $$"""
            query {
              concertById(id: "{{CatalogWebApplicationFactory.Concert1Id}}") {
                id
                status
                availableSeatsSummary
                totalSeatsSummary
              }
            }
            """;

        using var doc = await TestHelpers.PostGraphQLAsync(client, query);

        // Assert
        Assert.False(doc.RootElement.TryGetProperty("errors", out _));
        var concert = doc.RootElement.GetProperty("data").GetProperty("concertById");
        Assert.Equal(ConcertStatus.SoldOut, concert.GetProperty("status").GetString());
        Assert.Equal(0, concert.GetProperty("availableSeatsSummary").GetInt32());
        Assert.Equal(500, concert.GetProperty("totalSeatsSummary").GetInt32());
    }
}

