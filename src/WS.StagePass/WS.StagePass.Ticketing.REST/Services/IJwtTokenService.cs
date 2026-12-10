using WS.StagePass.Ticketing.Model;

namespace WS.StagePass.Ticketing.Services;

// Generates signed JWT access tokens for authenticated users
public interface IJwtTokenService
{
    (string AccessToken, int ExpiresInSeconds) GenerateToken(User user);
}

