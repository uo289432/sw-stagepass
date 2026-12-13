using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using WS.StagePass.Catalog.Messaging.Consumers;
using WS.StagePass.Catalog.Model;
using WS.StagePass.SharedContracts.Events;
using WS.StagePass.Tests.Helpers;

namespace WS.StagePass.Tests.Unit.Catalog;

[Trait("Category", "Unit")]
public class TicketsReservedConsumerTests
{
    [Fact]
    public async Task Consume_PositiveRemainingSeats_DecrementsAvailableSeatsAndKeepsPublishedStatus()
    {
        // Arrange
        var factoryMock = TestHelpers.CreateCatalogDbContextFactory();
        var concert = await TestHelpers.SeedCatalogConcertAsync(
            factoryMock.Object,
            totalSeats: 100,
            availableSeats: 15,
            ConcertStatus.Published);

        var consumer = new TicketsReservedConsumer(
            factoryMock.Object,
            Mock.Of<ILogger<TicketsReservedConsumer>>());

        var evt = new TicketsReservedEvent(Guid.NewGuid(), concert.Id, Guid.NewGuid(), 5, DateTime.UtcNow);

        // Act
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        // Assert
        await using var verifyDb = await factoryMock.Object.CreateDbContextAsync();
        var updated = await verifyDb.Concerts.FirstAsync(c => c.Id == concert.Id);
        Assert.Equal(10, updated.AvailableSeatsSummary);
        Assert.Equal(ConcertStatus.Published, updated.Status);
    }

    [Fact]
    public async Task Consume_RemainingSeatsReachZero_SetsStatusToSoldOut()
    {
        // Arrange
        var factoryMock = TestHelpers.CreateCatalogDbContextFactory();
        var concert = await TestHelpers.SeedCatalogConcertAsync(
            factoryMock.Object,
            totalSeats: 100,
            availableSeats: 4,
            ConcertStatus.Published);

        var consumer = new TicketsReservedConsumer(
            factoryMock.Object,
            Mock.Of<ILogger<TicketsReservedConsumer>>());

        var evt = new TicketsReservedEvent(Guid.NewGuid(), concert.Id, Guid.NewGuid(), 4, DateTime.UtcNow);

        // Act
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        // Assert
        await using var verifyDb = await factoryMock.Object.CreateDbContextAsync();
        var updated = await verifyDb.Concerts.FirstAsync(c => c.Id == concert.Id);
        Assert.Equal(0, updated.AvailableSeatsSummary);
        Assert.Equal(ConcertStatus.SoldOut, updated.Status);
    }

    [Fact]
    public async Task Consume_QuantityExceedsSummaryOnCancelledConcert_ClampsSeatsToZeroAndPreservesCancelledStatus()
    {
        // Arrange
        var factoryMock = TestHelpers.CreateCatalogDbContextFactory();
        var concert = await TestHelpers.SeedCatalogConcertAsync(
            factoryMock.Object,
            totalSeats: 100,
            availableSeats: 2,
            ConcertStatus.Cancelled);

        var consumer = new TicketsReservedConsumer(
            factoryMock.Object,
            Mock.Of<ILogger<TicketsReservedConsumer>>());

        var evt = new TicketsReservedEvent(Guid.NewGuid(), concert.Id, Guid.NewGuid(), 5, DateTime.UtcNow);

        // Act
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        // Assert
        await using var verifyDb = await factoryMock.Object.CreateDbContextAsync();
        var updated = await verifyDb.Concerts.FirstAsync(c => c.Id == concert.Id);
        Assert.Equal(0, updated.AvailableSeatsSummary);
        Assert.Equal(ConcertStatus.Cancelled, updated.Status);
    }

    [Fact]
    public async Task Consume_UnknownConcert_IgnoresMessageWithoutThrowing()
    {
        // Arrange
        var factoryMock = TestHelpers.CreateCatalogDbContextFactory();
        var consumer = new TicketsReservedConsumer(
            factoryMock.Object,
            Mock.Of<ILogger<TicketsReservedConsumer>>());

        var evt = new TicketsReservedEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 2, DateTime.UtcNow);

        // Act & Assert
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        await using var verifyDb = await factoryMock.Object.CreateDbContextAsync();
        Assert.Empty(await verifyDb.Concerts.ToListAsync());
    }
}

