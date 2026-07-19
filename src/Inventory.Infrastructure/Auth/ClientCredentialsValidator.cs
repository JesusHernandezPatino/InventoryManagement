using Microsoft.Extensions.Options;

namespace Inventory.Infrastructure.Auth;

public sealed class ClientCredentialsValidator : IClientCredentialsValidator
{
    private readonly OAuthClientOptions _options;
    public ClientCredentialsValidator(IOptions<OAuthClientOptions> options)
    {
        _options = options.Value;
    }
    public bool AreValid(string clientId, string clientSecret)
    {
        return clientId == _options.ClientId && clientSecret == _options.ClientSecret;
    }
}
