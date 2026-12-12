namespace WS.StagePass.Catalog.Model;

public class Concert
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime DateUtc { get; set; }
    public string Status { get; set; } = ConcertStatus.Published;
    public int AvailableSeatsSummary { get; set; }
    public int TotalSeatsSummary { get; set; }
    public Guid PromoterId { get; set; }
    public Guid ArtistId { get; set; }
    public Guid VenueId { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public Artist Artist { get; set; } = null!;
    public Venue Venue { get; set; } = null!;
}

