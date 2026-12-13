using System.ComponentModel;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WS.StagePass.Ticketing.Data;
using WS.StagePass.Ticketing.Model;
using WS.StagePass.SharedContracts.Events;
using WS.StagePass.Ticketing.Payloads.Reservations;

namespace WS.StagePass.Ticketing.Controllers;

[ApiController]
[Authorize]
[Route("api/reservations")]
[Tags("Reservations")]
[Description("Manages idempotent ticket reservations and cancellations.")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public class ReservationsController : ControllerBase
{
    private const string IdempotencyHeader = "Idempotency-Key";
    private const string TicketCodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly TicketingDbContext _dbContext;
    private readonly ILogger<ReservationsController> _logger;
    private readonly IPublishEndpoint _publishEndpoint;

    public ReservationsController(
        TicketingDbContext dbContext,
        ILogger<ReservationsController> logger,
        IPublishEndpoint publishEndpoint)
    {
        _dbContext = dbContext;
        _logger = logger;
        _publishEndpoint = publishEndpoint;
    }

    [HttpPost]
    [EndpointSummary("Creates a ticket reservation.")]
    [EndpointDescription("Creates a reservation, deducts seats from the ticket zone, generates an SP-2026 ticket code, and publishes TicketsReservedEvent.")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody, Description("Reservation request payload.")] CreateReservationRequest request,
        [FromHeader(Name = IdempotencyHeader), Description("Optional Idempotency-Key header (max 200 characters) to safely replay duplicate requests without double-charging or deducting seats twice.")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        idempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim();
        if (idempotencyKey is { Length: > 200 })
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid Idempotency-Key",
                detail: "The Idempotency-Key header must not exceed 200 characters.");
        }

        if (idempotencyKey is not null)
        {
            var existing = await FindByIdempotencyKeyAsync(userId, idempotencyKey, cancellationToken);
            if (existing is not null)
            {
                return Ok(ToDto(existing));
            }
        }

        var zone = await _dbContext.TicketZones
            .FirstOrDefaultAsync(z => z.Id == request.TicketZoneId, cancellationToken);

        if (zone is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Ticket zone not found",
                detail: $"Ticket zone '{request.TicketZoneId}' does not exist.");
        }

        if (zone.AvailableSeats < request.Quantity)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Insufficient capacity",
                detail: $"Zone '{zone.Name}' has {zone.AvailableSeats} seat(s) available but {request.Quantity} were requested.");
        }

        zone.AvailableSeats -= request.Quantity;

        var reservation = new Reservation
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TicketZoneId = zone.Id,
            Quantity = request.Quantity,
            TotalPrice = zone.Price * request.Quantity,
            TicketCode = GenerateTicketCode(),
            Status = ReservationStatus.Confirmed,
            IdempotencyKey = idempotencyKey,
            CreatedAtUtc = DateTime.UtcNow
        };

        _dbContext.Reservations.Add(reservation);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict reserving zone {ZoneId}", zone.Id);
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Concurrency conflict",
                detail: "The ticket zone was modified by another purchase at the same time (the seats may have just been sold). Please check availability and try again.");
        }
        catch (DbUpdateException) when (idempotencyKey is not null)
        {
            // Race condition between two concurrent requests sharing the same Idempotency-Key: the unique index rejects the duplicate
            _dbContext.ChangeTracker.Clear();
            var existing = await FindByIdempotencyKeyAsync(userId, idempotencyKey, cancellationToken);
            if (existing is not null)
            {
                return Ok(ToDto(existing));
            }
            throw;
        }

        await _publishEndpoint.Publish(
            new TicketsReservedEvent(
                reservation.Id,
                zone.ConcertId,
                zone.Id,
                reservation.Quantity,
                reservation.CreatedAtUtc),
            cancellationToken);

        reservation.TicketZone = zone;
        return CreatedAtAction(nameof(GetById), new { id = reservation.Id }, ToDto(reservation));
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Lists all reservations (Admin only).")]
    [EndpointDescription("Returns all reservations ordered by creation date descending (Admin only).")]
    [ProducesResponseType(typeof(IEnumerable<ReservationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var reservations = await _dbContext.Reservations
            .AsNoTracking()
            .Include(r => r.TicketZone)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return Ok(reservations.Select(ToDto));
    }

    [HttpGet("mine")]
    [EndpointSummary("Lists current user reservations.")]
    [EndpointDescription("Returns all reservations belonging to the authenticated user ordered by creation date descending.")]
    [ProducesResponseType(typeof(IEnumerable<ReservationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var reservations = await _dbContext.Reservations
            .AsNoTracking()
            .Include(r => r.TicketZone)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return Ok(reservations.Select(ToDto));
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Gets a reservation by identifier.")]
    [EndpointDescription("Returns a specific reservation by identifier (owner or Admin only).")]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [Description("Reservation identifier.")] Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var reservation = await _dbContext.Reservations
            .AsNoTracking()
            .Include(r => r.TicketZone)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (reservation is null)
        {
            return ReservationNotFound(id);
        }

        if (!CanAccess(reservation, userId))
        {
            return AccessForbidden();
        }

        return Ok(ToDto(reservation));
    }

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Cancels a confirmed reservation.")]
    [EndpointDescription("Cancels a confirmed reservation, restores its seats to the ticket zone, and publishes TicketsCancelledEvent (owner or Admin only).")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(
        [Description("Reservation identifier.")] Guid id,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var reservation = await _dbContext.Reservations
            .Include(r => r.TicketZone)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (reservation is null)
        {
            return ReservationNotFound(id);
        }

        if (!CanAccess(reservation, userId))
        {
            return AccessForbidden();
        }

        if (reservation.Status == ReservationStatus.Cancelled)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Reservation already cancelled",
                detail: $"Reservation '{id}' is already cancelled.");
        }

        reservation.Status = ReservationStatus.Cancelled;
        reservation.TicketZone.AvailableSeats += reservation.Quantity;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict cancelling reservation {ReservationId}", id);
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Concurrency conflict",
                detail: "The ticket zone was modified by another operation at the same time. Please retry the cancellation.");
        }

        await _publishEndpoint.Publish(
            new TicketsCancelledEvent(
                reservation.Id,
                reservation.TicketZone.ConcertId,
                reservation.TicketZoneId,
                reservation.Quantity,
                DateTime.UtcNow),
            cancellationToken);

        return NoContent();
    }

    private bool TryGetUserId(out Guid userId)
    {
        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return Guid.TryParse(sub, out userId);
    }

    private bool CanAccess(Reservation reservation, Guid userId) =>
        reservation.UserId == userId || User.IsInRole("Admin");

    private Task<Reservation?> FindByIdempotencyKeyAsync(Guid userId, string key, CancellationToken ct) =>
        _dbContext.Reservations
            .AsNoTracking()
            .Include(r => r.TicketZone)
            .FirstOrDefaultAsync(r => r.UserId == userId && r.IdempotencyKey == key, ct);

    private ObjectResult ReservationNotFound(Guid id) => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Reservation not found",
        detail: $"Reservation '{id}' does not exist.");

    private ObjectResult AccessForbidden() => Problem(
        statusCode: StatusCodes.Status403Forbidden,
        title: "Forbidden",
        detail: "You are not allowed to access a reservation that belongs to another user.");

    private static string GenerateTicketCode() =>
        $"SP-2026-{RandomNumberGenerator.GetString(TicketCodeChars, 8)}";

    private static ReservationDto ToDto(Reservation r) => new(
        r.Id,
        r.UserId,
        r.TicketZoneId,
        r.TicketZone?.ConcertId,
        r.TicketZone?.Name,
        r.Quantity,
        r.TotalPrice,
        r.TicketCode,
        r.Status,
        r.CreatedAtUtc);
}
