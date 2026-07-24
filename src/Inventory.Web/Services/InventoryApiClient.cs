using System.Net.Http.Json;
using System.Text.Json;
using Inventory.Web.Models.Api;

namespace Inventory.Web.Services;

public sealed class InventoryApiClient : IInventoryApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient;
    public InventoryApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }
    public async Task<PagedResultDto<ProductDto>> GetProductsAsync(int? categoryId, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var categoryFilter = categoryId.HasValue ? $"&categoryId={categoryId.Value}" : string.Empty;

        return await SendAsync<PagedResultDto<ProductDto>>(HttpMethod.Get, $"api/products?pageSize={pageSize}{categoryFilter}", null, cancellationToken);
    }
    public async Task<ProductDto> GetProductByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await SendAsync<ProductDto>(HttpMethod.Get, $"api/products/{id}", null, cancellationToken);
    public async Task<ProductDto> CreateProductAsync(CreateProductPayload payload, CancellationToken cancellationToken = default) =>
        await SendAsync<ProductDto>(HttpMethod.Post, "api/products", payload, cancellationToken);
    public async Task<ProductDto> UpdateProductAsync(int id, UpdateProductPayload payload, CancellationToken cancellationToken = default) =>
        await SendAsync<ProductDto>(HttpMethod.Put, $"api/products/{id}", payload, cancellationToken);
    public async Task DeleteProductAsync(int id, CancellationToken cancellationToken = default) =>
        await SendAsync(HttpMethod.Delete, $"api/products/{id}", null, cancellationToken);
    public async Task<PagedResultDto<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        await SendAsync<PagedResultDto<CategoryDto>>(HttpMethod.Get, "api/categories?pageSize=100", null, cancellationToken);
    public async Task<CategoryDto> GetCategoryByIdAsync(int id, CancellationToken cancellationToken = default) =>
        await SendAsync<CategoryDto>(HttpMethod.Get, $"api/categories/{id}", null, cancellationToken);
    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryPayload payload, CancellationToken cancellationToken = default) =>
        await SendAsync<CategoryDto>(HttpMethod.Post, "api/categories", payload, cancellationToken);
    public async Task<CategoryDto> UpdateCategoryAsync(int id, UpdateCategoryPayload payload, CancellationToken cancellationToken = default) =>
        await SendAsync<CategoryDto>(HttpMethod.Put, $"api/categories/{id}", payload, cancellationToken);
    public async Task DeleteCategoryAsync(int id, CancellationToken cancellationToken = default) =>
        await SendAsync(HttpMethod.Delete, $"api/categories/{id}", null, cancellationToken);
    public async Task<PagedResultDto<InventoryMovementDto>> GetMovementsAsync(int productId, CancellationToken cancellationToken = default) =>
        await SendAsync<PagedResultDto<InventoryMovementDto>>(HttpMethod.Get, $"api/products/{productId}/movements", null, cancellationToken);
    public async Task<InventoryMovementDto> RegisterMovementAsync(int productId, RegisterMovementPayload payload, CancellationToken cancellationToken = default) =>
        await SendAsync<InventoryMovementDto>(HttpMethod.Post, $"api/products/{productId}/movements", payload, cancellationToken);
    private async Task<TResponse> SendAsync<TResponse>(HttpMethod method, string requestUri, object? body, CancellationToken cancellationToken)
    {
        using var response = await SendCoreAsync(method, requestUri, body, cancellationToken);
        var result = await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);

        return result ?? throw new ApiException((int)response.StatusCode, "The API returned an empty response body.");
    }
    private async Task SendAsync(HttpMethod method, string requestUri, object? body, CancellationToken cancellationToken)
    {
        using var response = await SendCoreAsync(method, requestUri, body, cancellationToken);
    }
    private async Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string requestUri, object? body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, requestUri);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);
        var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw await BuildApiExceptionAsync(response, cancellationToken);

        return response;
    }
    private static async Task<ApiException> BuildApiExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var statusCode = (int)response.StatusCode;
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsDto>(JsonOptions, cancellationToken);
            var message = problem?.Detail ?? problem?.Title ?? $"The API returned status code {statusCode}.";

            return new ApiException(statusCode, message);
        }
        catch (JsonException)
        {
            return new ApiException(statusCode, $"The API returned status code {statusCode}.");
        }
    }
}
