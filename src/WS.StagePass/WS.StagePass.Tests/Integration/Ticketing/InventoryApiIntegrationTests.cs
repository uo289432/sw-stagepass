using System.Net;
using System.Net.Http.Json;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using WS.StagePass.SharedContracts.Events;
using WS.StagePass.Tests.Helpers;
using WS.StagePass.Tests.Integration.Factories;
using WS.StagePass.Ticketing.Payloads.Inventory;

namespace WS.StagePass.Tests.Integration.Ticketing;

[Trait("Category", "Integration")]
public class InventoryApiIntegrationTests
{
    [Fact]
    public async Task GetConcertZones_ExistingConcert_ReturnsOkWithCacheControlAndZones()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/inventory/concerts/{TicketingWebApplicationFactory.SeedConcertId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("public, max-age=10", response.Headers.CacheControl?.ToString());

        var inventory = await response.Content.ReadFromJsonAsync<ConcertInventoryDto>();
        Assert.NotNull(inventory);
        Assert.Equal(TicketingWebApplicationFactory.SeedConcertId, inventory.ConcertId);
        Assert.Equal(2, inventory.Zones.Count);
    }

    [Fact]
    public async Task PublishConcertPublishedEvent_NewConcert_CreatesDefaultZonesAccessibleViaGetEndpoint()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var client = factory.CreateClient();
        var harness = factory.Services.GetRequiredService<ITestHarness>();
        var concertId = Guid.NewGuid();

        // Act - Publish event through the in-memory bus so ConcertPublishedConsumer executes via DI
        await harness.Bus.Publish(new ConcertPublishedEvent(
            concertId,
            "Integration Tour 2026",
            DateTime.UtcNow.AddMonths(2),
            VenueCapacity: 1000,
            DateTime.UtcNow));

        Assert.True(await harness.Consumed.Any<ConcertPublishedEvent>(x => x.Context.Message.ConcertId == concertId));

        var response = await client.GetAsync($"/api/inventory/concerts/{concertId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var inventory = await response.Content.ReadFromJsonAsync<ConcertInventoryDto>();
        Assert.NotNull(inventory);
        Assert.Equal(3, inventory.Zones.Count);
        Assert.Equal(1000, inventory.Zones.Sum(z => z.TotalSeats));
    }

    [Fact]
    public async Task CreateZone_AuthenticatedAsFan_ReturnsForbidden()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            TicketingWebApplicationFactory.FanUserId,
            "Fan",
            TicketingWebApplicationFactory.FanEmail,
            "StagePass Fan");

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/inventory/concerts/{TicketingWebApplicationFactory.SeedConcertId}/zones",
            new CreateTicketZoneRequest
            {
                Name = "Balcony",
                Price = 80.00m,
                TotalSeats = 50
            });

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateZone_AuthenticatedAsPromoter_ReturnsCreatedAndPublishesTicketZoneCreatedEvent()
    {
        // Arrange
        await using var factory = new TicketingWebApplicationFactory();
        using var client = TestHelpers.CreateAuthenticatedClient(
            factory,
            TicketingWebApplicationFactory.PromoterUserId,
            "Promoter",
            TicketingWebApplicationFactory.PromoterEmail,
            "StagePass Promoter");

        var request = new CreateTicketZoneRequest
        {
            Name = "Golden Circle",
            Price = 95.00m,
            TotalSeats = 40
        };

        // Act
        var response = await client.PostAsJsonAsync(
            $"/api/inventory/concerts/{TicketingWebApplicationFactory.SeedConcertId}/zones",
            request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Contains(TicketingWebApplicationFactory.SeedConcertId.ToString(), response.Headers.Location.ToString());

        var dto = await response.Content.ReadFromJsonAsync<TicketZoneDto>();
        Assert.NotNull(dto);
        Assert.Equal("Golden Circle", dto.Name);
        Assert.Equal(40, dto.TotalSeats);

        var harness = factory.Services.GetRequiredService<ITestHarness>();
        Assert.True(await harness.Published.Any<TicketZoneCreatedEvent>(x =>
            x.Context.Message.TicketZoneId == dto.Id
            && x.Context.Message.ConcertId == TicketingWebApplicationFactory.SeedConcertId
            && x.Context.Message.ZoneName == "Golden Circle"
            && x.Context.Message.SeatsAdded == 40));
    }
}

