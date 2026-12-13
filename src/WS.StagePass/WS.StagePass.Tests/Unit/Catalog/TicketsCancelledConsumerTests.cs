using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using WS.StagePass.Catalog.Messaging.Consumers;
using WS.StagePass.Catalog.Model;
using WS.StagePass.SharedContracts.Events;
using WS.StagePass.Tests.Helpers;

namespace WS.StagePass.Tests.Unit.Catalog;

[Trait("Category", "Unit")]
public class TicketsCancelledConsumerTests
{
    [Fact]
    public async Task Consume_SoldOutConcert_IncrementsAvailableSeatsAndRestoresPublishedStatus()
    {
        // Arrange
        var factoryMock = TestHelpers.CreateCatalogDbContextFactory();
        var concert = await TestHelpers.SeedCatalogConcertAsync(
            factoryMock.Object,
            totalSeats: 100,
            availableSeats: 0,
            ConcertStatus.SoldOut);

        var consumer = new TicketsCancelledConsumer(
            factoryMock.Object,
            Mock.Of<ILogger<TicketsCancelledConsumer>>());

        var evt = new TicketsCancelledEvent(Guid.NewGuid(), concert.Id, Guid.NewGuid(), 3, DateTime.UtcNow);

        // Act
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        // Assert
        await using var verifyDb = await factoryMock.Object.CreateDbContextAsync();
        var updated = await verifyDb.Concerts.FirstAsync(c => c.Id == concert.Id);
        Assert.Equal(3, updated.AvailableSeatsSummary);
        Assert.Equal(ConcertStatus.Published, updated.Status);
    }

    [Fact]
    public async Task Consume_CancelledConcert_IncrementsAvailableSeatsWithoutReactivatingStatus()
    {
        // Arrange
        var factoryMock = TestHelpers.CreateCatalogDbContextFactory();
        var concert = await TestHelpers.SeedCatalogConcertAsync(
            factoryMock.Object,
            totalSeats: 100,
            availableSeats: 0,
            ConcertStatus.Cancelled);

        var consumer = new TicketsCancelledConsumer(
            factoryMock.Object,
            Mock.Of<ILogger<TicketsCancelledConsumer>>());

        var evt = new TicketsCancelledEvent(Guid.NewGuid(), concert.Id, Guid.NewGuid(), 2, DateTime.UtcNow);

        // Act
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        // Assert
        await using var verifyDb = await factoryMock.Object.CreateDbContextAsync();
        var updated = await verifyDb.Concerts.FirstAsync(c => c.Id == concert.Id);
        Assert.Equal(2, updated.AvailableSeatsSummary);
        Assert.Equal(ConcertStatus.Cancelled, updated.Status);
    }

    [Fact]
    public async Task Consume_UnknownConcert_IgnoresMessageWithoutThrowing()
    {
        // Arrange
        var factoryMock = TestHelpers.CreateCatalogDbContextFactory();
        var consumer = new TicketsCancelledConsumer(
            factoryMock.Object,
            Mock.Of<ILogger<TicketsCancelledConsumer>>());

        var evt = new TicketsCancelledEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 2, DateTime.UtcNow);

        // Act & Assert
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        await using var verifyDb = await factoryMock.Object.CreateDbContextAsync();
        Assert.Empty(await verifyDb.Concerts.ToListAsync());
    }
}

