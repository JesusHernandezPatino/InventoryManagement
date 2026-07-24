using System.Net.Http.Headers;
using System.Net.Http.Json;
using Inventory.Api.Contracts.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.MsSql;

namespace Inventory.Api.FunctionalTests;

public sealed class ApiFunctionalTestFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestClientId = "functional-test-client";
    public const string TestClientSecret = "functional-test-secret";
    private readonly MsSqlContainer _sqlContainer = new MsSqlBuilder().Build();
    Task IAsyncLifetime.InitializeAsync() => _sqlContainer.StartAsync();
    Task IAsyncLifetime.DisposeAsync() => DisposeAsyncCore();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _sqlContainer.GetConnectionString(),
                ["OAuth:ClientId"] = TestClientId,
                ["OAuth:ClientSecret"] = TestClientSecret,
                ["OAuth:SigningKey"] = "functional-tests-signing-key-at-least-32-characters-long",
                ["OAuth:Issuer"] = "inventory-api-functional-tests",
                ["OAuth:Audience"] = "inventory-api-functional-tests",
                ["OAuth:AccessTokenLifetimeMinutes"] = "60",
            });
        });
    }
    public async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = CreateClient();
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = TestClientId,
            ["client_secret"] = TestClientSecret,
        });
        var response = await client.PostAsync("/connect/token", form);
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>()
            ?? throw new InvalidOperationException("The token endpoint returned an empty response.");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);

        return client;
    }
    private async Task DisposeAsyncCore()
    {
        await _sqlContainer.DisposeAsync();
        await base.DisposeAsync();
    }
}
