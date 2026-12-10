namespace WS.StagePass.Ticketing.Payloads.Inventory;

// Representation of a concert ticket zone including pricing and seat availability
public record TicketZoneDto(
    Guid Id,
    Guid ConcertId,
    string Name,
    decimal Price,
    int TotalSeats,
    int AvailableSeats);

