using System.ComponentModel.DataAnnotations;

namespace WS.StagePass.Ticketing.Payloads.Inventory;

/// <summary>
/// Request payload for creating a new ticket zone within a concert.
/// </summary>
public class CreateTicketZoneRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "99999999.99")]
    public decimal Price { get; set; }

    [Range(1, 1_000_000)]
    public int TotalSeats { get; set; }
}

