namespace WS.StagePass.Ticketing.Payloads.Reservations;

// Representation of a user ticket reservation
public record ReservationDto(
    Guid Id,
    Guid UserId,
    Guid TicketZoneId,
    Guid? ConcertId,
    string? ZoneName,
    int Quantity,
    decimal TotalPrice,
    string TicketCode,
    string Status,
    DateTime CreatedAtUtc);

