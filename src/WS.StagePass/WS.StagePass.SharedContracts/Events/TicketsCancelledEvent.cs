namespace WS.StagePass.SharedContracts.Events;

public record TicketsCancelledEvent(
    Guid ReservationId,
    Guid ConcertId,
    Guid TicketZoneId,
    int Quantity,
    DateTime CancelledAtUtc);

