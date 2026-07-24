using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Inventory.Api.Contracts.Categories;
using Inventory.Api.Contracts.Products;
using Inventory.Application.Categories.Dtos;
using Inventory.Application.Common;
using Inventory.Application.Products.Dtos;

namespace Inventory.Api.FunctionalTests;

[Collection(ApiFunctionalTestCollection.Name)]
public sealed class ProductsEndpointFunctionalTests
{
    private readonly ApiFunctionalTestFixture _fixture;
    public ProductsEndpointFunctionalTests(ApiFunctionalTestFixture fixture)
    {
        _fixture = fixture;
    }
    [Fact]
    public async Task CreateProduct_ThenGetById_ReturnsTheSameDataFromRealDatabase()
    {
        var client = await _fixture.CreateAuthenticatedClientAsync();
        var (created, category, suffix) = await CreateProductAsync(client, initialStock: 25);
        created.Stock.Should().Be(25);
        var getResponse = await client.GetAsync($"/api/products/{created.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await getResponse.Content.ReadFromJsonAsync<ProductDto>();
        fetched!.Sku.Should().Be($"SKU-{suffix}");
        fetched.CategoryName.Should().Be(category.Name);
    }
    [Fact]
    public async Task GetProducts_FilteredByCategory_ReturnsTheCreatedProduct()
    {
        var client = await _fixture.CreateAuthenticatedClientAsync();
        var (created, category, _) = await CreateProductAsync(client, initialStock: 25);
        var filteredResponse = await client.GetAsync($"/api/products?categoryId={category.Id}&page=1&pageSize=20");
        filteredResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var filtered = await filteredResponse.Content.ReadFromJsonAsync<PagedResult<ProductDto>>();
        filtered!.Items.Should().Contain(product => product.Id == created.Id);
    }
    [Fact]
    public async Task UpdateProduct_ChangesNameAndPriceOnRealDatabase()
    {
        var client = await _fixture.CreateAuthenticatedClientAsync();
        var (created, category, suffix) = await CreateProductAsync(client, initialStock: 25);
        var updateResponse = await client.PutAsJsonAsync($"/api/products/{created.Id}", new UpdateProductRequest($"Product-{suffix}-updated", 29.99m, category.Id));
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await updateResponse.Content.ReadFromJsonAsync<ProductDto>();
        updated!.Name.Should().Be($"Product-{suffix}-updated");
        updated.Price.Should().Be(29.99m);
    }
    [Fact]
    public async Task DeleteProduct_RemovesItFromRealDatabase()
    {
        var client = await _fixture.CreateAuthenticatedClientAsync();
        var (created, _, _) = await CreateProductAsync(client, initialStock: 25);
        var deleteResponse = await client.DeleteAsync($"/api/products/{created.Id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var afterDeleteResponse = await client.GetAsync($"/api/products/{created.Id}");
        afterDeleteResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
    [Fact]
    public async Task GetProductById_ForNonExistentProduct_ReturnsNotFound()
    {
        var client = await _fixture.CreateAuthenticatedClientAsync();
        var response = await client.GetAsync("/api/products/999999");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
    private static async Task<(ProductDto Product, CategoryDto Category, string Suffix)> CreateProductAsync(HttpClient client, int initialStock)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var categoryResponse = await client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest($"Category-{suffix}", "Functional test category"));
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryDto>();
        var createResponse = await client.PostAsJsonAsync("/api/products", new CreateProductRequest($"SKU-{suffix}", $"Product-{suffix}", 19.99m, initialStock, category!.Id));
        var product = await createResponse.Content.ReadFromJsonAsync<ProductDto>();

        return (product!, category, suffix);
    }
}
