namespace Inventory.Infrastructure.Auth;

public interface IClientCredentialsValidator
{
    bool AreValid(string clientId, string clientSecret);
}
