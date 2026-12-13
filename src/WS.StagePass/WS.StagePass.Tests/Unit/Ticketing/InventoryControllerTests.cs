using MassTransit;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using WS.StagePass.SharedContracts.Events;
using WS.StagePass.Tests.Helpers;
using WS.StagePass.Ticketing.Controllers;
using WS.StagePass.Ticketing.Data;
using WS.StagePass.Ticketing.Model;
using WS.StagePass.Ticketing.Payloads.Inventory;

namespace WS.StagePass.Tests.Unit.Ticketing;

[Trait("Category", "Unit")]
public class InventoryControllerTests
{
    private static InventoryController CreateController(
        TicketingDbContext dbContext,
        Mock<IPublishEndpoint> publishMock) =>
        new(dbContext, publishMock.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

    [Fact]
    public async Task GetConcertZones_ExistingZones_ReturnsOkOrderedByPriceAscending()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var concertId = Guid.NewGuid();

        dbContext.TicketZones.AddRange(
            new TicketZone
            {
                Id = Guid.NewGuid(),
                ConcertId = concertId,
                Name = "VIP",
                Price = 120.00m,
                TotalSeats = 20,
                AvailableSeats = 20
            },
            new TicketZone
            {
                Id = Guid.NewGuid(),
                ConcertId = concertId,
                Name = "Standing",
                Price = 45.00m,
                TotalSeats = 100,
                AvailableSeats = 100
            });
        await dbContext.SaveChangesAsync();

        var controller = CreateController(dbContext, new Mock<IPublishEndpoint>());

        // Act
        var result = await controller.GetConcertZones(concertId, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<ConcertInventoryDto>(okResult.Value);
        Assert.Equal(concertId, dto.ConcertId);
        Assert.Equal(2, dto.Zones.Count);
        Assert.Equal("Standing", dto.Zones[0].Name);
        Assert.Equal("VIP", dto.Zones[1].Name);
        Assert.Equal("public, max-age=10", controller.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task GetConcertZones_ConcertWithoutZones_ReturnsNotFound()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var controller = CreateController(dbContext, new Mock<IPublishEndpoint>());

        // Act
        var result = await controller.GetConcertZones(Guid.NewGuid(), CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, objectResult.StatusCode);
    }

    [Fact]
    public async Task CreateZone_NewZoneName_CreatesZoneWithFullAvailableSeatsAndPublishesEvent()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var publishMock = new Mock<IPublishEndpoint>();
        var concertId = Guid.NewGuid();
        var controller = CreateController(dbContext, publishMock);

        var request = new CreateTicketZoneRequest
        {
            Name = "  Golden Circle  ",
            Price = 95.00m,
            TotalSeats = 80
        };

        // Act
        var result = await controller.CreateZone(concertId, request, CancellationToken.None);

        // Assert
        var createdResult = Assert.IsType<CreatedAtRouteResult>(result);
        Assert.Equal(StatusCodes.Status201Created, createdResult.StatusCode);

        var dto = Assert.IsType<TicketZoneDto>(createdResult.Value);
        Assert.Equal("Golden Circle", dto.Name);
        Assert.Equal(80, dto.TotalSeats);
        Assert.Equal(80, dto.AvailableSeats);

        var persisted = await dbContext.TicketZones.FirstAsync(z => z.Id == dto.Id);
        Assert.Equal(80, persisted.AvailableSeats);

        publishMock.Verify(
            p => p.Publish(
                It.Is<TicketZoneCreatedEvent>(e =>
                    e.TicketZoneId == dto.Id
                    && e.ConcertId == concertId
                    && e.ZoneName == "Golden Circle"
                    && e.SeatsAdded == 80),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CreateZone_DuplicateZoneNameCaseInsensitive_ReturnsConflictWithoutPublishingEvent()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var publishMock = new Mock<IPublishEndpoint>();
        var concertId = Guid.NewGuid();

        dbContext.TicketZones.Add(new TicketZone
        {
            Id = Guid.NewGuid(),
            ConcertId = concertId,
            Name = "Standing",
            Price = 45.00m,
            TotalSeats = 100,
            AvailableSeats = 100
        });
        await dbContext.SaveChangesAsync();

        var controller = CreateController(dbContext, publishMock);
        var request = new CreateTicketZoneRequest
        {
            Name = "STANDING",
            Price = 50.00m,
            TotalSeats = 50
        };

        // Act
        var result = await controller.CreateZone(concertId, request, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, objectResult.StatusCode);

        publishMock.Verify(
            p => p.Publish(It.IsAny<TicketZoneCreatedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}

