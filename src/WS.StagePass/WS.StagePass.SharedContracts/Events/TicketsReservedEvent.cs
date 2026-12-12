namespace WS.StagePass.SharedContracts.Events;

public record TicketsReservedEvent(
    Guid ReservationId,
    Guid ConcertId,
    Guid TicketZoneId,
    int Quantity,
    DateTime ReservedAtUtc);

