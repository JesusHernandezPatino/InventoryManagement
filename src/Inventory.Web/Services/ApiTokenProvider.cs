using System.Net.Http.Json;
using Inventory.Web.Models.Api;
using Inventory.Web.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Inventory.Web.Services;

public sealed class ApiTokenProvider : IApiTokenProvider
{
    private const string CacheKey = "inventory-api-access-token";
    private const int ExpiryBufferSeconds = 30;
    private const int MinimumCacheSeconds = 5;
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly OAuthClientOptions _oauthOptions;
    public ApiTokenProvider(HttpClient httpClient, IMemoryCache cache, IOptions<OAuthClientOptions> oauthOptions)
    {
        _httpClient = httpClient;
        _cache = cache;
        _oauthOptions = oauthOptions.Value;
    }
    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue<string>(CacheKey, out var cachedToken) && !string.IsNullOrEmpty(cachedToken))
            return cachedToken;
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _oauthOptions.ClientId,
            ["client_secret"] = _oauthOptions.ClientSecret,
        });
        using var response = await _httpClient.PostAsync("/connect/token", form, cancellationToken);
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<TokenResponseDto>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The token endpoint returned an empty response.");
        var cacheSeconds = Math.Max(token.ExpiresIn - ExpiryBufferSeconds, MinimumCacheSeconds);
        _cache.Set(CacheKey, token.AccessToken, TimeSpan.FromSeconds(cacheSeconds));

        return token.AccessToken;
    }
}
