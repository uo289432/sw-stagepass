using System.Text.Json.Serialization;

namespace WS.StagePass.Ticketing.Payloads.Auth;

// OAuth2-style bearer token response returned upon successful authentication
public record LoginResponse(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("token_type")] string TokenType,
    [property: JsonPropertyName("expires_in")] int ExpiresIn,
    [property: JsonPropertyName("user")] UserDto User);

