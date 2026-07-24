using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Inventory.Api.Contracts.Auth;

namespace Inventory.Api.FunctionalTests;

[Collection(ApiFunctionalTestCollection.Name)]
public sealed class TokenEndpointFunctionalTests
{
    private readonly ApiFunctionalTestFixture _fixture;
    public TokenEndpointFunctionalTests(ApiFunctionalTestFixture fixture)
    {
        _fixture = fixture;
    }
    [Fact]
    public async Task IssueToken_WithValidCredentials_ReturnsAccessToken()
    {
        var client = _fixture.CreateClient();
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = ApiFunctionalTestFixture.TestClientId,
            ["client_secret"] = ApiFunctionalTestFixture.TestClientSecret,
        });
        var response = await client.PostAsync("/connect/token", form);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>();
        token.Should().NotBeNull();
        token!.AccessToken.Should().NotBeNullOrWhiteSpace();
        token.TokenType.Should().Be("Bearer");
    }
    [Fact]
    public async Task IssueToken_WithInvalidSecret_ReturnsUnauthorized()
    {
        var client = _fixture.CreateClient();
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = ApiFunctionalTestFixture.TestClientId,
            ["client_secret"] = "wrong-secret",
        });
        var response = await client.PostAsync("/connect/token", form);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        var client = _fixture.CreateClient();
        var response = await client.GetAsync("/api/products");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
