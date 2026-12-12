using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WS.StagePass.SharedContracts.Events;
using WS.StagePass.Ticketing.Data;
using WS.StagePass.Ticketing.Model;
using WS.StagePass.Ticketing.Payloads.Inventory;

namespace WS.StagePass.Ticketing.Controllers;

[ApiController]
[Route("api/inventory")]
[Produces("application/json")]
public class InventoryController : ControllerBase
{
    private readonly TicketingDbContext _dbContext;
    private readonly IPublishEndpoint _publishEndpoint;

    public InventoryController(TicketingDbContext dbContext, IPublishEndpoint publishEndpoint)
    {
        _dbContext = dbContext;
        _publishEndpoint = publishEndpoint;
    }

    // Returns the ticket zones for a concert including price, total capacity, and available seats.
    [HttpGet("concerts/{concertId:guid}", Name = nameof(GetConcertZones))]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ConcertInventoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetConcertZones(Guid concertId, CancellationToken cancellationToken)
    {
        var zones = await _dbContext.TicketZones
            .AsNoTracking()
            .Where(z => z.ConcertId == concertId)
            .OrderBy(z => z.Price)
            .Select(z => new TicketZoneDto(z.Id, z.ConcertId, z.Name, z.Price, z.TotalSeats, z.AvailableSeats))
            .ToListAsync(cancellationToken);

        if (zones.Count == 0)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Concert not found",
                detail: $"No ticket zones were found for concert '{concertId}'.");
        }

        Response.Headers.CacheControl = "public, max-age=10";

        return Ok(new ConcertInventoryDto(concertId, zones));
    }

    // Adds a new ticket zone to a concert (Promoter or Admin only).
    [HttpPost("concerts/{concertId:guid}/zones")]
    [Authorize(Roles = "Promoter,Admin")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(TicketZoneDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateZone(
        Guid concertId,
        [FromBody] CreateTicketZoneRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();

        var duplicated = await _dbContext.TicketZones
            .AnyAsync(z => z.ConcertId == concertId && z.Name.ToLower() == name.ToLower(), cancellationToken);

        if (duplicated)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Zone already exists",
                detail: $"Concert '{concertId}' already has a zone named '{name}'.");
        }

        var zone = new TicketZone
        {
            Id = Guid.NewGuid(),
            ConcertId = concertId,
            Name = name,
            Price = request.Price,
            TotalSeats = request.TotalSeats,
            AvailableSeats = request.TotalSeats
        };

        _dbContext.TicketZones.Add(zone);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _publishEndpoint.Publish(
            new TicketZoneCreatedEvent(
                zone.Id,
                zone.ConcertId,
                zone.Name,
                zone.TotalSeats,
                DateTime.UtcNow),
            cancellationToken);

        var dto = new TicketZoneDto(zone.Id, zone.ConcertId, zone.Name, zone.Price, zone.TotalSeats, zone.AvailableSeats);

        return CreatedAtRoute(nameof(GetConcertZones), new { concertId }, dto);
    }
}
