namespace Inventory.Infrastructure.Auth;

public interface IJwtTokenService
{
    int AccessTokenLifetimeSeconds { get; }
    string GenerateAccessToken(string clientId);
}
