namespace WS.StagePass.SharedContracts.Events;

public record TicketZoneCreatedEvent(
    Guid TicketZoneId,
    Guid ConcertId,
    string ZoneName,
    int SeatsAdded,
    DateTime CreatedAtUtc);

