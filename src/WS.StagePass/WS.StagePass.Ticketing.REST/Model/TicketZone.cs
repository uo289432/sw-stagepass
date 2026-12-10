namespace WS.StagePass.Ticketing.Model;

public class TicketZone
{
    public Guid Id { get; set; }
    public Guid ConcertId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int TotalSeats { get; set; }
    public int AvailableSeats { get; set; }
    public uint Version { get; set; }

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}

