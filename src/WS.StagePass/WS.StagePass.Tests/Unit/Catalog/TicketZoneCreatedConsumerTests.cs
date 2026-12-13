using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using WS.StagePass.Catalog.Messaging.Consumers;
using WS.StagePass.Catalog.Model;
using WS.StagePass.SharedContracts.Events;
using WS.StagePass.Tests.Helpers;

namespace WS.StagePass.Tests.Unit.Catalog;

[Trait("Category", "Unit")]
public class TicketZoneCreatedConsumerTests
{
    [Fact]
    public async Task Consume_PublishedConcert_AddsSeatsToTotalAndAvailableSummaries()
    {
        // Arrange
        var factoryMock = TestHelpers.CreateCatalogDbContextFactory();
        var concert = await TestHelpers.SeedCatalogConcertAsync(
            factoryMock.Object,
            totalSeats: 150,
            availableSeats: 30,
            ConcertStatus.Published);

        var consumer = new TicketZoneCreatedConsumer(
            factoryMock.Object,
            Mock.Of<ILogger<TicketZoneCreatedConsumer>>());

        var evt = new TicketZoneCreatedEvent(Guid.NewGuid(), concert.Id, "Front Row", 25, DateTime.UtcNow);

        // Act
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        // Assert
        await using var verifyDb = await factoryMock.Object.CreateDbContextAsync();
        var updated = await verifyDb.Concerts.FirstAsync(c => c.Id == concert.Id);
        Assert.Equal(175, updated.TotalSeatsSummary);
        Assert.Equal(55, updated.AvailableSeatsSummary);
        Assert.Equal(ConcertStatus.Published, updated.Status);
    }

    [Fact]
    public async Task Consume_SoldOutConcert_AddsSeatsToTotalAndAvailableAndRestoresPublishedStatus()
    {
        // Arrange
        var factoryMock = TestHelpers.CreateCatalogDbContextFactory();
        var concert = await TestHelpers.SeedCatalogConcertAsync(
            factoryMock.Object,
            totalSeats: 200,
            availableSeats: 0,
            ConcertStatus.SoldOut);

        var consumer = new TicketZoneCreatedConsumer(
            factoryMock.Object,
            Mock.Of<ILogger<TicketZoneCreatedConsumer>>());

        var evt = new TicketZoneCreatedEvent(Guid.NewGuid(), concert.Id, "Balcony", 50, DateTime.UtcNow);

        // Act
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        // Assert
        await using var verifyDb = await factoryMock.Object.CreateDbContextAsync();
        var updated = await verifyDb.Concerts.FirstAsync(c => c.Id == concert.Id);
        Assert.Equal(250, updated.TotalSeatsSummary);
        Assert.Equal(50, updated.AvailableSeatsSummary);
        Assert.Equal(ConcertStatus.Published, updated.Status);
    }

    [Fact]
    public async Task Consume_CancelledConcert_AddsSeatsWithoutReactivatingStatus()
    {
        // Arrange
        var factoryMock = TestHelpers.CreateCatalogDbContextFactory();
        var concert = await TestHelpers.SeedCatalogConcertAsync(
            factoryMock.Object,
            totalSeats: 100,
            availableSeats: 0,
            ConcertStatus.Cancelled);

        var consumer = new TicketZoneCreatedConsumer(
            factoryMock.Object,
            Mock.Of<ILogger<TicketZoneCreatedConsumer>>());

        var evt = new TicketZoneCreatedEvent(Guid.NewGuid(), concert.Id, "Side", 30, DateTime.UtcNow);

        // Act
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        // Assert
        await using var verifyDb = await factoryMock.Object.CreateDbContextAsync();
        var updated = await verifyDb.Concerts.FirstAsync(c => c.Id == concert.Id);
        Assert.Equal(130, updated.TotalSeatsSummary);
        Assert.Equal(30, updated.AvailableSeatsSummary);
        Assert.Equal(ConcertStatus.Cancelled, updated.Status);
    }

    [Fact]
    public async Task Consume_UnknownConcert_IgnoresMessageWithoutThrowing()
    {
        // Arrange
        var factoryMock = TestHelpers.CreateCatalogDbContextFactory();
        var consumer = new TicketZoneCreatedConsumer(
            factoryMock.Object,
            Mock.Of<ILogger<TicketZoneCreatedConsumer>>());

        var evt = new TicketZoneCreatedEvent(Guid.NewGuid(), Guid.NewGuid(), "VIP", 10, DateTime.UtcNow);

        // Act & Assert
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        await using var verifyDb = await factoryMock.Object.CreateDbContextAsync();
        Assert.Empty(await verifyDb.Concerts.ToListAsync());
    }
}

