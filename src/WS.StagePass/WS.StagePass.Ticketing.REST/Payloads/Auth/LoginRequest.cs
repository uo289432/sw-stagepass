using System.ComponentModel.DataAnnotations;

namespace WS.StagePass.Ticketing.Payloads.Auth;

// Request payload for user authentication
public class LoginRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

