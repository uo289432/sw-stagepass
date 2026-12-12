using MassTransit;
using Microsoft.EntityFrameworkCore;
using WS.StagePass.Catalog.Data;
using WS.StagePass.Catalog.Model;
using WS.StagePass.SharedContracts.Events;

namespace WS.StagePass.Catalog.Messaging.Consumers;

public class TicketsCancelledConsumer(
    IDbContextFactory<CatalogDbContext> dbContextFactory,
    ILogger<TicketsCancelledConsumer> logger) : IConsumer<TicketsCancelledEvent>
{
    public async Task Consume(ConsumeContext<TicketsCancelledEvent> context)
    {
        var message = context.Message;

        await using var db = await dbContextFactory.CreateDbContextAsync(context.CancellationToken);
        var concert = await db.Concerts
            .FirstOrDefaultAsync(c => c.Id == message.ConcertId, context.CancellationToken);

        if (concert is null)
        {
            logger.LogWarning(
                "Received TicketsCancelledEvent for unknown concert '{ConcertId}' (Reservation '{ReservationId}').",
                message.ConcertId,
                message.ReservationId);
            return;
        }

        concert.AvailableSeatsSummary += message.Quantity;

        if (concert.Status == ConcertStatus.SoldOut && concert.AvailableSeatsSummary > 0)
        {
            concert.Status = ConcertStatus.Published;
        }

        await db.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation(
            "Processed TicketsCancelledEvent for concert '{ConcertId}' (Reservation '{ReservationId}', Quantity {Quantity}). Available seats: {AvailableSeats}, Status: {Status}.",
            concert.Id,
            message.ReservationId,
            message.Quantity,
            concert.AvailableSeatsSummary,
            concert.Status);
    }
}

