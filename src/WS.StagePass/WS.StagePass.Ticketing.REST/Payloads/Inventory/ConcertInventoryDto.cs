namespace WS.StagePass.Ticketing.Payloads.Inventory;

// Aggregated ticket zone inventory for a specific concert
public record ConcertInventoryDto(
    Guid ConcertId,
    IReadOnlyList<TicketZoneDto> Zones);

