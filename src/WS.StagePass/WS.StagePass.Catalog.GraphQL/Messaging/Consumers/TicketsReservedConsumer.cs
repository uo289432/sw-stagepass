using MassTransit;
using Microsoft.EntityFrameworkCore;
using WS.StagePass.Catalog.Data;
using WS.StagePass.Catalog.Model;
using WS.StagePass.SharedContracts.Events;

namespace WS.StagePass.Catalog.Messaging.Consumers;

public class TicketsReservedConsumer(
    IDbContextFactory<CatalogDbContext> dbContextFactory,
    ILogger<TicketsReservedConsumer> logger) : IConsumer<TicketsReservedEvent>
{
    public async Task Consume(ConsumeContext<TicketsReservedEvent> context)
    {
        var message = context.Message;

        await using var db = await dbContextFactory.CreateDbContextAsync(context.CancellationToken);
        var concert = await db.Concerts
            .FirstOrDefaultAsync(c => c.Id == message.ConcertId, context.CancellationToken);

        if (concert is null)
        {
            logger.LogWarning(
                "Received TicketsReservedEvent for unknown concert '{ConcertId}' (Reservation '{ReservationId}').",
                message.ConcertId,
                message.ReservationId);
            return;
        }

        concert.AvailableSeatsSummary = Math.Max(0, concert.AvailableSeatsSummary - message.Quantity);

        if (concert.AvailableSeatsSummary == 0 && concert.Status != ConcertStatus.Cancelled)
        {
            concert.Status = ConcertStatus.SoldOut;
        }

        await db.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation(
            "Processed TicketsReservedEvent for concert '{ConcertId}' (Reservation '{ReservationId}', Quantity {Quantity}). Available seats: {AvailableSeats}, Status: {Status}.",
            concert.Id,
            message.ReservationId,
            message.Quantity,
            concert.AvailableSeatsSummary,
            concert.Status);
    }
}

