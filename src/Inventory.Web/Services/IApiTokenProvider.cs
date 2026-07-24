namespace Inventory.Web.Services;

public interface IApiTokenProvider
{
    Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default);
}
