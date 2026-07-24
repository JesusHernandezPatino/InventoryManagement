using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Inventory.Api.Contracts.Categories;
using Inventory.Api.Contracts.InventoryMovements;
using Inventory.Api.Contracts.Products;
using Inventory.Application.Categories.Dtos;
using Inventory.Application.Common;
using Inventory.Application.InventoryMovements.Dtos;
using Inventory.Application.Products.Dtos;
using Inventory.Domain.Enums;

namespace Inventory.Api.FunctionalTests;

[Collection(ApiFunctionalTestCollection.Name)]
public sealed class InventoryMovementsEndpointFunctionalTests
{
    private readonly ApiFunctionalTestFixture _fixture;
    public InventoryMovementsEndpointFunctionalTests(ApiFunctionalTestFixture fixture)
    {
        _fixture = fixture;
    }
    [Fact]
    public async Task RegisterInAndOutMovements_UpdatesStockOnRealDatabase()
    {
        var client = await _fixture.CreateAuthenticatedClientAsync();
        var product = await CreateProductAsync(client, initialStock: 10);
        var inResponse = await client.PostAsJsonAsync($"/api/products/{product.Id}/movements", new RegisterInventoryMovementRequest(MovementType.In, 5, "Restock"));
        inResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var afterIn = await client.GetAsync($"/api/products/{product.Id}");
        (await afterIn.Content.ReadFromJsonAsync<ProductDto>())!.Stock.Should().Be(15);
        var outResponse = await client.PostAsJsonAsync($"/api/products/{product.Id}/movements", new RegisterInventoryMovementRequest(MovementType.Out, 3, "Sale"));
        outResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var afterOut = await client.GetAsync($"/api/products/{product.Id}");
        (await afterOut.Content.ReadFromJsonAsync<ProductDto>())!.Stock.Should().Be(12);
        var listResponse = await client.GetAsync($"/api/products/{product.Id}/movements");
        var list = await listResponse.Content.ReadFromJsonAsync<PagedResult<InventoryMovementDto>>();
        list!.Items.Should().HaveCount(2);
    }
    [Fact]
    public async Task RegisterOutMovement_ExceedingStock_ReturnsBadRequestAndDoesNotChangeStock()
    {
        var client = await _fixture.CreateAuthenticatedClientAsync();
        var product = await CreateProductAsync(client, initialStock: 5);
        var response = await client.PostAsJsonAsync($"/api/products/{product.Id}/movements", new RegisterInventoryMovementRequest(MovementType.Out, 999, "Too much"));
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var afterAttempt = await client.GetAsync($"/api/products/{product.Id}");
        (await afterAttempt.Content.ReadFromJsonAsync<ProductDto>())!.Stock.Should().Be(5);
    }
    private static async Task<ProductDto> CreateProductAsync(HttpClient client, int initialStock)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var categoryResponse = await client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest($"Category-{suffix}", null));
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryDto>();
        var productResponse = await client.PostAsJsonAsync("/api/products", new CreateProductRequest($"SKU-{suffix}", $"Product-{suffix}", 9.99m, initialStock, category!.Id));

        return (await productResponse.Content.ReadFromJsonAsync<ProductDto>())!;
    }
}
