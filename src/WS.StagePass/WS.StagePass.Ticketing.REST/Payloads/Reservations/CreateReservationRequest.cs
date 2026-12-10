using System.ComponentModel.DataAnnotations;

namespace WS.StagePass.Ticketing.Payloads.Reservations;

// Request payload for creating a ticket reservation
public class CreateReservationRequest
{
    [Required]
    public Guid TicketZoneId { get; set; }

    [Range(1, 10, ErrorMessage = "Quantity must be between 1 and 10.")]
    public int Quantity { get; set; }
}

