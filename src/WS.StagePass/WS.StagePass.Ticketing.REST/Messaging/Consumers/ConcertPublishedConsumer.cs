using MassTransit;
using Microsoft.EntityFrameworkCore;
using WS.StagePass.Ticketing.Data;
using WS.StagePass.Ticketing.Model;
using WS.StagePass.SharedContracts.Events;

namespace WS.StagePass.Ticketing.Messaging.Consumers;

public class ConcertPublishedConsumer(
    TicketingDbContext dbContext,
    ILogger<ConcertPublishedConsumer> logger) : IConsumer<ConcertPublishedEvent>
{
    private const decimal StandingSeatsRatio = 0.60m;
    private const decimal StandSeatsRatio = 0.30m;
    private const decimal StandingPrice = 45.00m;
    private const decimal StandPrice = 65.00m;
    private const decimal VipPrice = 120.00m;

    public async Task Consume(ConsumeContext<ConcertPublishedEvent> context)
    {
        var message = context.Message;

        var zonesAlreadyExist = await dbContext.TicketZones
            .AnyAsync(z => z.ConcertId == message.ConcertId, context.CancellationToken);

        if (zonesAlreadyExist)
        {
            logger.LogInformation(
                "Ticket zones already exist for concert '{ConcertId}'. Skipping default zone creation.",
                message.ConcertId);
            return;
        }

        var (standingSeats, standSeats, vipSeats) = DistributeSeats(message.VenueCapacity);

        var standing = CreateZone(message.ConcertId, "Standing", StandingPrice, standingSeats);
        var stand = CreateZone(message.ConcertId, "Stand", StandPrice, standSeats);
        var vip = CreateZone(message.ConcertId, "VIP", VipPrice, vipSeats);

        dbContext.TicketZones.AddRange(standing, stand, vip);
        await dbContext.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation(
            "Created default ticket zones for concert '{ConcertId}' ('{Title}'): Standing {StandingSeats}, Stand {StandSeats}, VIP {VipSeats}.",
            message.ConcertId,
            message.Title,
            standingSeats,
            standSeats,
            vipSeats);
    }

    // Splits the capacity 60% / 30% / remainder, guaranteeing at least one seat per zone.
    private static (int Standing, int Stand, int Vip) DistributeSeats(int capacity)
    {
        var standing = Math.Max(1, (int)Math.Floor(capacity * StandingSeatsRatio));
        var stand = Math.Max(1, (int)Math.Floor(capacity * StandSeatsRatio));
        var vip = Math.Max(1, capacity - standing - stand);

        return (standing, stand, vip);
    }

    private static TicketZone CreateZone(Guid concertId, string name, decimal price, int totalSeats) => new()
    {
        Id = Guid.NewGuid(),
        ConcertId = concertId,
        Name = name,
        Price = price,
        TotalSeats = totalSeats,
        AvailableSeats = totalSeats
    };
}

