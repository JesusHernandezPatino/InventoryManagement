using System.Net.Http.Headers;

namespace Inventory.Web.Services;

public sealed class BearerTokenHandler : DelegatingHandler
{
    private readonly IApiTokenProvider _tokenProvider;
    public BearerTokenHandler(IApiTokenProvider tokenProvider)
    {
        _tokenProvider = tokenProvider;
    }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var accessToken = await _tokenProvider.GetAccessTokenAsync(cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        return await base.SendAsync(request, cancellationToken);
    }
}
