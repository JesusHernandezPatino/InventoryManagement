using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Inventory.Web.Options;
using Inventory.Web.Services;
using Inventory.Web.Tests.TestSupport;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Inventory.Web.Tests.Services;

public sealed class ApiTokenProviderTests
{
    private static HttpResponseMessage TokenResponse(string accessToken, int expiresIn = 3600)
    {
        var json = JsonSerializer.Serialize(new
        {
            access_token = accessToken,
            token_type = "Bearer",
            expires_in = expiresIn,
        });

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
    }
    private static ApiTokenProvider CreateSut(StubHttpMessageHandler handler, out IMemoryCache cache)
    {
        cache = new MemoryCache(new MemoryCacheOptions());
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://api.local") };
        var options = Microsoft.Extensions.Options.Options.Create(new OAuthClientOptions { ClientId = "client", ClientSecret = "secret" });

        return new ApiTokenProvider(httpClient, cache, options);
    }
    [Fact]
    public async Task GetAccessTokenAsync_FirstCall_RequestsTokenFromTokenEndpoint()
    {
        var handler = new StubHttpMessageHandler(_ => TokenResponse("first-token"));
        var sut = CreateSut(handler, out _);
        var token = await sut.GetAccessTokenAsync();
        token.Should().Be("first-token");
        handler.CallCount.Should().Be(1);
        handler.LastRequest!.RequestUri!.AbsolutePath.Should().Be("/connect/token");
        handler.LastRequestBody.Should().Contain("grant_type=client_credentials").And.Contain("client_id=client").And.Contain("client_secret=secret");
    }
    [Fact]
    public async Task GetAccessTokenAsync_CalledTwiceBeforeExpiry_UsesCachedTokenAndCallsApiOnce()
    {
        var handler = new StubHttpMessageHandler(_ => TokenResponse("cached-token"));
        var sut = CreateSut(handler, out _);
        var firstToken = await sut.GetAccessTokenAsync();
        var secondToken = await sut.GetAccessTokenAsync();
        secondToken.Should().Be(firstToken);
        handler.CallCount.Should().Be(1);
    }
    [Fact]
    public async Task GetAccessTokenAsync_TokenNotCachedYet_ReturnsNewTokenWhenCacheIsEmpty()
    {
        var handler = new StubHttpMessageHandler(_ => TokenResponse("token-a"));
        var cache = new MemoryCache(new MemoryCacheOptions());
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://api.local") };
        var options = Microsoft.Extensions.Options.Options.Create(new OAuthClientOptions { ClientId = "client", ClientSecret = "secret" });
        var sut = new ApiTokenProvider(httpClient, cache, options);
        var token = await sut.GetAccessTokenAsync();
        token.Should().Be("token-a");
        cache.TryGetValue("inventory-api-access-token", out string? cachedValue).Should().BeTrue();
        cachedValue.Should().Be("token-a");
    }
    [Fact]
    public async Task GetAccessTokenAsync_ApiReturnsError_ThrowsHttpRequestException()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));
        var sut = CreateSut(handler, out _);
        var act = async () => await sut.GetAccessTokenAsync();
        await act.Should().ThrowAsync<HttpRequestException>();
    }
}
