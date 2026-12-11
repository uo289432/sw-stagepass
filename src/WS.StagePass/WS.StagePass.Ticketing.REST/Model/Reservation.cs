namespace WS.StagePass.Ticketing.Model;

public class Reservation
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid TicketZoneId { get; set; }
    public int Quantity { get; set; }
    public decimal TotalPrice { get; set; }
    public string TicketCode { get; set; } = string.Empty;
    public string Status { get; set; } = ReservationStatus.Confirmed;
    public string? IdempotencyKey { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
    public TicketZone TicketZone { get; set; } = null!;
}

