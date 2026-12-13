using System.Security.Claims;
using AutoFixture;
using MassTransit;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using WS.StagePass.SharedContracts.Events;
using WS.StagePass.Tests.Helpers;
using WS.StagePass.Ticketing.Controllers;
using WS.StagePass.Ticketing.Data;
using WS.StagePass.Ticketing.Model;
using WS.StagePass.Ticketing.Payloads.Reservations;

namespace WS.StagePass.Tests.Unit.Ticketing;

[Trait("Category", "Unit")]
public class ReservationsControllerTests
{
    private static ReservationsController CreateController(
        TicketingDbContext dbContext,
        Mock<IPublishEndpoint> publishEndpointMock,
        Guid userId,
        string role = "Fan") =>
        CreateController(dbContext, publishEndpointMock, TestHelpers.CreateClaimsPrincipal(userId, role));

    private static ReservationsController CreateController(
        TicketingDbContext dbContext,
        Mock<IPublishEndpoint> publishEndpointMock,
        ClaimsPrincipal principal) =>
        new(
            dbContext,
            Mock.Of<ILogger<ReservationsController>>(),
            publishEndpointMock.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = principal
                }
            }
        };

    [Fact]
    public async Task Create_ValidRequest_CreatesReservationDeductsSeatsAndPublishesEvent()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var fixture = TestHelpers.CreateFixture();
        var publishMock = new Mock<IPublishEndpoint>();
        var fanId = Guid.NewGuid();

        var zone = fixture.Build<TicketZone>()
            .With(z => z.Id, Guid.NewGuid())
            .With(z => z.ConcertId, Guid.NewGuid())
            .With(z => z.Name, "Standing")
            .With(z => z.Price, 45.50m)
            .With(z => z.TotalSeats, 100)
            .With(z => z.AvailableSeats, 50)
            .Without(z => z.Reservations)
            .Create();

        dbContext.TicketZones.Add(zone);
        await dbContext.SaveChangesAsync();

        var controller = CreateController(dbContext, publishMock, fanId, "Fan");
        var request = new CreateReservationRequest
        {
            TicketZoneId = zone.Id,
            Quantity = 3
        };

        // Act
        var result = await controller.Create(request, idempotencyKey: null, CancellationToken.None);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(StatusCodes.Status201Created, createdResult.StatusCode);

        var dto = Assert.IsType<ReservationDto>(createdResult.Value);
        Assert.Equal(fanId, dto.UserId);
        Assert.Equal(zone.Id, dto.TicketZoneId);
        Assert.Equal(3, dto.Quantity);
        Assert.Equal(136.50m, dto.TotalPrice);
        Assert.StartsWith("SP-", dto.TicketCode);
        Assert.Equal(ReservationStatus.Confirmed, dto.Status);

        var updatedZone = await dbContext.TicketZones.FirstAsync(z => z.Id == zone.Id);
        Assert.Equal(47, updatedZone.AvailableSeats);

        var savedReservation = await dbContext.Reservations.FirstOrDefaultAsync(r => r.Id == dto.Id);
        Assert.NotNull(savedReservation);
        Assert.Equal(136.50m, savedReservation.TotalPrice);
        Assert.StartsWith("SP-", savedReservation.TicketCode);

        publishMock.Verify(
            p => p.Publish(
                It.Is<TicketsReservedEvent>(e =>
                    e.ReservationId == dto.Id
                    && e.ConcertId == zone.ConcertId
                    && e.TicketZoneId == zone.Id
                    && e.Quantity == 3),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Create_InsufficientSeats_ReturnsConflictWithoutModifyingStock()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var fixture = TestHelpers.CreateFixture();
        var publishMock = new Mock<IPublishEndpoint>();
        var fanId = Guid.NewGuid();

        var zone = fixture.Build<TicketZone>()
            .With(z => z.Id, Guid.NewGuid())
            .With(z => z.ConcertId, Guid.NewGuid())
            .With(z => z.Name, "VIP")
            .With(z => z.Price, 120.00m)
            .With(z => z.TotalSeats, 20)
            .With(z => z.AvailableSeats, 2)
            .Without(z => z.Reservations)
            .Create();

        dbContext.TicketZones.Add(zone);
        await dbContext.SaveChangesAsync();

        var controller = CreateController(dbContext, publishMock, fanId, "Fan");
        var request = new CreateReservationRequest
        {
            TicketZoneId = zone.Id,
            Quantity = 5
        };

        // Act
        var result = await controller.Create(request, idempotencyKey: null, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, objectResult.StatusCode);

        var zoneInDb = await dbContext.TicketZones.FirstAsync(z => z.Id == zone.Id);
        Assert.Equal(2, zoneInDb.AvailableSeats);
        Assert.Empty(await dbContext.Reservations.ToListAsync());

        publishMock.Verify(
            p => p.Publish(It.IsAny<TicketsReservedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Create_NonExistentTicketZone_ReturnsNotFoundWithoutPublishingEvent()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var publishMock = new Mock<IPublishEndpoint>();
        var controller = CreateController(dbContext, publishMock, Guid.NewGuid(), "Fan");

        var request = new CreateReservationRequest
        {
            TicketZoneId = Guid.NewGuid(),
            Quantity = 1
        };

        // Act
        var result = await controller.Create(request, idempotencyKey: null, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, objectResult.StatusCode);
        publishMock.Verify(
            p => p.Publish(It.IsAny<TicketsReservedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Create_IdempotencyKeyExceeding200Characters_ReturnsBadRequest()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var publishMock = new Mock<IPublishEndpoint>();
        var controller = CreateController(dbContext, publishMock, Guid.NewGuid(), "Fan");

        var request = new CreateReservationRequest
        {
            TicketZoneId = Guid.NewGuid(),
            Quantity = 1
        };

        // Act
        var result = await controller.Create(request, idempotencyKey: new string('a', 201), CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, objectResult.StatusCode);
        publishMock.Verify(
            p => p.Publish(It.IsAny<TicketsReservedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Create_MissingUserSubjectClaim_ReturnsUnauthorized()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var publishMock = new Mock<IPublishEndpoint>();
        var controller = CreateController(dbContext, publishMock, new ClaimsPrincipal(new ClaimsIdentity()));

        // Act
        var result = await controller.Create(
            new CreateReservationRequest { TicketZoneId = Guid.NewGuid(), Quantity = 1 },
            idempotencyKey: null,
            CancellationToken.None);

        // Assert
        Assert.IsType<UnauthorizedResult>(result);
    }

    [Fact]
    public async Task GetById_UnknownReservation_ReturnsNotFound()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var controller = CreateController(dbContext, new Mock<IPublishEndpoint>(), Guid.NewGuid(), "Fan");

        // Act
        var result = await controller.GetById(Guid.NewGuid(), CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetById_OtherUsersReservationAsFan_ReturnsForbidden()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var ownerId = Guid.NewGuid();
        var zone = new TicketZone
        {
            Id = Guid.NewGuid(),
            ConcertId = Guid.NewGuid(),
            Name = "Standing",
            Price = 45.00m,
            TotalSeats = 50,
            AvailableSeats = 48
        };
        var reservation = new Reservation
        {
            Id = Guid.NewGuid(),
            UserId = ownerId,
            TicketZoneId = zone.Id,
            Quantity = 2,
            TotalPrice = 90.00m,
            TicketCode = "SP-2026-GET12345",
            Status = ReservationStatus.Confirmed
        };

        dbContext.TicketZones.Add(zone);
        dbContext.Reservations.Add(reservation);
        await dbContext.SaveChangesAsync();

        var controller = CreateController(dbContext, new Mock<IPublishEndpoint>(), Guid.NewGuid(), "Fan");

        // Act
        var result = await controller.GetById(reservation.Id, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetById_OtherUsersReservationAsAdmin_ReturnsOkWithReservation()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var ownerId = Guid.NewGuid();
        var zone = new TicketZone
        {
            Id = Guid.NewGuid(),
            ConcertId = Guid.NewGuid(),
            Name = "Standing",
            Price = 45.00m,
            TotalSeats = 50,
            AvailableSeats = 48
        };
        var reservation = new Reservation
        {
            Id = Guid.NewGuid(),
            UserId = ownerId,
            TicketZoneId = zone.Id,
            Quantity = 2,
            TotalPrice = 90.00m,
            TicketCode = "SP-2026-ADM12345",
            Status = ReservationStatus.Confirmed
        };

        dbContext.TicketZones.Add(zone);
        dbContext.Reservations.Add(reservation);
        await dbContext.SaveChangesAsync();

        var controller = CreateController(dbContext, new Mock<IPublishEndpoint>(), Guid.NewGuid(), "Admin");

        // Act
        var result = await controller.GetById(reservation.Id, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<ReservationDto>(okResult.Value);
        Assert.Equal(reservation.Id, dto.Id);
        Assert.Equal(ownerId, dto.UserId);
    }

    [Fact]
    public async Task Cancel_OwnConfirmedReservationAsFan_CancelsRestoresSeatsAndPublishesEvent()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var fixture = TestHelpers.CreateFixture();
        var publishMock = new Mock<IPublishEndpoint>();
        var fanId = Guid.NewGuid();

        var zone = fixture.Build<TicketZone>()
            .With(z => z.Id, Guid.NewGuid())
            .With(z => z.ConcertId, Guid.NewGuid())
            .With(z => z.TotalSeats, 50)
            .With(z => z.AvailableSeats, 10)
            .Without(z => z.Reservations)
            .Create();

        var reservation = fixture.Build<Reservation>()
            .With(r => r.Id, Guid.NewGuid())
            .With(r => r.UserId, fanId)
            .With(r => r.TicketZoneId, zone.Id)
            .With(r => r.Quantity, 4)
            .With(r => r.Status, ReservationStatus.Confirmed)
            .With(r => r.TicketCode, "SP-2026-ABCD1234")
            .Without(r => r.User)
            .Without(r => r.TicketZone)
            .Create();

        dbContext.TicketZones.Add(zone);
        dbContext.Reservations.Add(reservation);
        await dbContext.SaveChangesAsync();

        var controller = CreateController(dbContext, publishMock, fanId, "Fan");

        // Act
        var result = await controller.Cancel(reservation.Id, CancellationToken.None);

        // Assert
        Assert.IsType<NoContentResult>(result);

        var updatedReservation = await dbContext.Reservations.FirstAsync(r => r.Id == reservation.Id);
        var updatedZone = await dbContext.TicketZones.FirstAsync(z => z.Id == zone.Id);
        Assert.Equal(ReservationStatus.Cancelled, updatedReservation.Status);
        Assert.Equal(14, updatedZone.AvailableSeats);

        publishMock.Verify(
            p => p.Publish(
                It.Is<TicketsCancelledEvent>(e =>
                    e.ReservationId == reservation.Id
                    && e.ConcertId == zone.ConcertId
                    && e.TicketZoneId == zone.Id
                    && e.Quantity == 4),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Cancel_OtherUsersReservationAsFan_ReturnsForbidden()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var fixture = TestHelpers.CreateFixture();
        var publishMock = new Mock<IPublishEndpoint>();
        var ownerId = Guid.NewGuid();
        var otherFanId = Guid.NewGuid();

        var zone = fixture.Build<TicketZone>()
            .With(z => z.Id, Guid.NewGuid())
            .With(z => z.ConcertId, Guid.NewGuid())
            .With(z => z.TotalSeats, 50)
            .With(z => z.AvailableSeats, 10)
            .Without(z => z.Reservations)
            .Create();

        var reservation = fixture.Build<Reservation>()
            .With(r => r.Id, Guid.NewGuid())
            .With(r => r.UserId, ownerId)
            .With(r => r.TicketZoneId, zone.Id)
            .With(r => r.Quantity, 2)
            .With(r => r.Status, ReservationStatus.Confirmed)
            .With(r => r.TicketCode, "SP-2026-EFGH5678")
            .Without(r => r.User)
            .Without(r => r.TicketZone)
            .Create();

        dbContext.TicketZones.Add(zone);
        dbContext.Reservations.Add(reservation);
        await dbContext.SaveChangesAsync();

        var controller = CreateController(dbContext, publishMock, otherFanId, "Fan");

        // Act
        var result = await controller.Cancel(reservation.Id, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, objectResult.StatusCode);

        var reservationInDb = await dbContext.Reservations.FirstAsync(r => r.Id == reservation.Id);
        var zoneInDb = await dbContext.TicketZones.FirstAsync(z => z.Id == zone.Id);
        Assert.Equal(ReservationStatus.Confirmed, reservationInDb.Status);
        Assert.Equal(10, zoneInDb.AvailableSeats);

        publishMock.Verify(
            p => p.Publish(It.IsAny<TicketsCancelledEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Cancel_OtherUsersConfirmedReservationAsAdmin_CancelsRestoresSeatsAndPublishesEvent()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var fixture = TestHelpers.CreateFixture();
        var publishMock = new Mock<IPublishEndpoint>();
        var ownerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();

        var zone = fixture.Build<TicketZone>()
            .With(z => z.Id, Guid.NewGuid())
            .With(z => z.ConcertId, Guid.NewGuid())
            .With(z => z.TotalSeats, 50)
            .With(z => z.AvailableSeats, 20)
            .Without(z => z.Reservations)
            .Create();

        var reservation = fixture.Build<Reservation>()
            .With(r => r.Id, Guid.NewGuid())
            .With(r => r.UserId, ownerId)
            .With(r => r.TicketZoneId, zone.Id)
            .With(r => r.Quantity, 3)
            .With(r => r.Status, ReservationStatus.Confirmed)
            .With(r => r.TicketCode, "SP-2026-JKLM9012")
            .Without(r => r.User)
            .Without(r => r.TicketZone)
            .Create();

        dbContext.TicketZones.Add(zone);
        dbContext.Reservations.Add(reservation);
        await dbContext.SaveChangesAsync();

        var controller = CreateController(dbContext, publishMock, adminId, "Admin");

        // Act
        var result = await controller.Cancel(reservation.Id, CancellationToken.None);

        // Assert
        Assert.IsType<NoContentResult>(result);

        var updatedReservation = await dbContext.Reservations.FirstAsync(r => r.Id == reservation.Id);
        var updatedZone = await dbContext.TicketZones.FirstAsync(z => z.Id == zone.Id);
        Assert.Equal(ReservationStatus.Cancelled, updatedReservation.Status);
        Assert.Equal(23, updatedZone.AvailableSeats);

        publishMock.Verify(
            p => p.Publish(
                It.Is<TicketsCancelledEvent>(e =>
                    e.ReservationId == reservation.Id
                    && e.ConcertId == zone.ConcertId
                    && e.TicketZoneId == zone.Id
                    && e.Quantity == 3),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Cancel_AlreadyCancelledReservation_ReturnsConflictWithoutRestoringSeats()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var fixture = TestHelpers.CreateFixture();
        var publishMock = new Mock<IPublishEndpoint>();
        var fanId = Guid.NewGuid();

        var zone = fixture.Build<TicketZone>()
            .With(z => z.Id, Guid.NewGuid())
            .With(z => z.ConcertId, Guid.NewGuid())
            .With(z => z.TotalSeats, 50)
            .With(z => z.AvailableSeats, 20)
            .Without(z => z.Reservations)
            .Create();

        var reservation = fixture.Build<Reservation>()
            .With(r => r.Id, Guid.NewGuid())
            .With(r => r.UserId, fanId)
            .With(r => r.TicketZoneId, zone.Id)
            .With(r => r.Quantity, 3)
            .With(r => r.Status, ReservationStatus.Cancelled)
            .With(r => r.TicketCode, "SP-2026-PQRS3456")
            .Without(r => r.User)
            .Without(r => r.TicketZone)
            .Create();

        dbContext.TicketZones.Add(zone);
        dbContext.Reservations.Add(reservation);
        await dbContext.SaveChangesAsync();

        var controller = CreateController(dbContext, publishMock, fanId, "Fan");

        // Act
        var result = await controller.Cancel(reservation.Id, CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status409Conflict, objectResult.StatusCode);

        var zoneInDb = await dbContext.TicketZones.FirstAsync(z => z.Id == zone.Id);
        Assert.Equal(20, zoneInDb.AvailableSeats);

        publishMock.Verify(
            p => p.Publish(It.IsAny<TicketsCancelledEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Cancel_UnknownReservation_ReturnsNotFound()
    {
        // Arrange
        await using var dbContext = TestHelpers.CreateTicketingDbContext();
        var publishMock = new Mock<IPublishEndpoint>();
        var controller = CreateController(dbContext, publishMock, Guid.NewGuid(), "Fan");

        // Act
        var result = await controller.Cancel(Guid.NewGuid(), CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status404NotFound, objectResult.StatusCode);
        publishMock.Verify(
            p => p.Publish(It.IsAny<TicketsCancelledEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}

