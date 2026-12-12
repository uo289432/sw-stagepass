using MassTransit;
using Microsoft.EntityFrameworkCore;
using WS.StagePass.Catalog.Data;
using WS.StagePass.Catalog.Model;
using WS.StagePass.SharedContracts.Events;

namespace WS.StagePass.Catalog.Messaging.Consumers;

public class TicketZoneCreatedConsumer(
    IDbContextFactory<CatalogDbContext> dbContextFactory,
    ILogger<TicketZoneCreatedConsumer> logger) : IConsumer<TicketZoneCreatedEvent>
{
    public async Task Consume(ConsumeContext<TicketZoneCreatedEvent> context)
    {
        var message = context.Message;

        await using var db = await dbContextFactory.CreateDbContextAsync(context.CancellationToken);
        var concert = await db.Concerts
            .FirstOrDefaultAsync(c => c.Id == message.ConcertId, context.CancellationToken);

        if (concert is null)
        {
            logger.LogWarning(
                "Received TicketZoneCreatedEvent for unknown concert '{ConcertId}' (Zone '{TicketZoneId}').",
                message.ConcertId,
                message.TicketZoneId);
            return;
        }

        concert.TotalSeatsSummary += message.SeatsAdded;
        concert.AvailableSeatsSummary += message.SeatsAdded;

        if (concert.Status == ConcertStatus.SoldOut && concert.AvailableSeatsSummary > 0)
        {
            concert.Status = ConcertStatus.Published;
        }

        await db.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation(
            "Processed TicketZoneCreatedEvent for concert '{ConcertId}' (Zone '{ZoneName}', SeatsAdded {SeatsAdded}). Total seats: {TotalSeats}, Available seats: {AvailableSeats}, Status: {Status}.",
            concert.Id,
            message.ZoneName,
            message.SeatsAdded,
            concert.TotalSeatsSummary,
            concert.AvailableSeatsSummary,
            concert.Status);
    }
}

