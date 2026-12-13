using AutoFixture;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using WS.StagePass.SharedContracts.Events;
using WS.StagePass.Tests.Helpers;
using WS.StagePass.Ticketing.Messaging.Consumers;
using WS.StagePass.Ticketing.Model;

namespace WS.StagePass.Tests.Unit.Ticketing;

[Trait("Category", "Unit")]
public class ConcertPublishedConsumerTests
{
    [Theory]
    [InlineData(100)]
    [InlineData(1000)]
    [InlineData(1537)]
    public async Task Consume_ConcertWithoutZones_CreatesDefaultZonesWithExactDistributionAndPrices(int venueCapacity)
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var fixture = TestHelpers.CreateFixture();

        var evt = new ConcertPublishedEvent(
            fixture.Create<Guid>(),
            fixture.Create<string>(),
            DateTime.UtcNow.AddMonths(2),
            venueCapacity,
            DateTime.UtcNow);

        var consumer = new ConcertPublishedConsumer(
            dbContext,
            Mock.Of<ILogger<ConcertPublishedConsumer>>());

        // Act
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        // Assert
        var zones = await dbContext.TicketZones
            .Where(z => z.ConcertId == evt.ConcertId)
            .ToListAsync();

        Assert.Equal(3, zones.Count);

        var standing = Assert.Single(zones, z => z.Name == "Standing");
        var stand = Assert.Single(zones, z => z.Name == "Stand");
        var vip = Assert.Single(zones, z => z.Name == "VIP");

        Assert.Equal(45.00m, standing.Price);
        Assert.Equal(65.00m, stand.Price);
        Assert.Equal(120.00m, vip.Price);

        var expectedStanding = (int)Math.Floor(venueCapacity * 0.60m);
        var expectedStand = (int)Math.Floor(venueCapacity * 0.30m);
        var expectedVip = venueCapacity - expectedStanding - expectedStand;

        Assert.Equal(expectedStanding, standing.TotalSeats);
        Assert.Equal(expectedStand, stand.TotalSeats);
        Assert.Equal(expectedVip, vip.TotalSeats);

        Assert.All(zones, z => Assert.Equal(z.TotalSeats, z.AvailableSeats));
        Assert.Equal(venueCapacity, zones.Sum(z => z.TotalSeats));
        Assert.Equal(venueCapacity, zones.Sum(z => z.AvailableSeats));
    }

    [Fact]
    public async Task Consume_VerySmallCapacity_GuaranteesAtLeastOneSeatPerZone()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var evt = new ConcertPublishedEvent(
            Guid.NewGuid(),
            "Tiny Showcase",
            DateTime.UtcNow.AddMonths(1),
            VenueCapacity: 2,
            DateTime.UtcNow);

        var consumer = new ConcertPublishedConsumer(
            dbContext,
            Mock.Of<ILogger<ConcertPublishedConsumer>>());

        // Act
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        // Assert
        var zones = await dbContext.TicketZones
            .Where(z => z.ConcertId == evt.ConcertId)
            .ToListAsync();

        Assert.Equal(3, zones.Count);
        Assert.All(zones, z => Assert.Equal(1, z.TotalSeats));
    }

    [Fact]
    public async Task Consume_ConcertWithExistingZones_DoesNotCreateDuplicateZones()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var concertId = Guid.NewGuid();

        dbContext.TicketZones.Add(new TicketZone
        {
            Id = Guid.NewGuid(),
            ConcertId = concertId,
            Name = "Standing",
            Price = 45.00m,
            TotalSeats = 500,
            AvailableSeats = 500
        });
        await dbContext.SaveChangesAsync();

        var evt = new ConcertPublishedEvent(
            concertId,
            "Existing Concert",
            DateTime.UtcNow.AddMonths(1),
            1000,
            DateTime.UtcNow);

        var consumer = new ConcertPublishedConsumer(
            dbContext,
            Mock.Of<ILogger<ConcertPublishedConsumer>>());

        // Act
        await consumer.Consume(TestHelpers.CreateConsumeContext(evt).Object);

        // Assert
        var zones = await dbContext.TicketZones
            .Where(z => z.ConcertId == concertId)
            .ToListAsync();

        Assert.Single(zones);
        Assert.Equal(500, zones[0].TotalSeats);
    }
}

