namespace WS.StagePass.Ticketing.Payloads.Auth;

// Public representation of a user account
public record UserDto(
    Guid Id,
    string Email,
    string FullName,
    string Role);

