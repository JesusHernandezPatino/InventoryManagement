using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Inventory.Api.Contracts.Categories;
using Inventory.Api.Contracts.Products;
using Inventory.Application.Categories.Dtos;

namespace Inventory.Api.FunctionalTests;

[Collection(ApiFunctionalTestCollection.Name)]
public sealed class CategoriesEndpointFunctionalTests
{
    private readonly ApiFunctionalTestFixture _fixture;
    public CategoriesEndpointFunctionalTests(ApiFunctionalTestFixture fixture)
    {
        _fixture = fixture;
    }
    [Fact]
    public async Task DeleteCategory_WithAssociatedProduct_ReturnsBadRequest()
    {
        var client = await _fixture.CreateAuthenticatedClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var categoryResponse = await client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest($"Category-{suffix}", null));
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryDto>();
        await client.PostAsJsonAsync("/api/products", new CreateProductRequest($"SKU-{suffix}", $"Product-{suffix}", 9.99m, 1, category!.Id));
        var deleteResponse = await client.DeleteAsync($"/api/categories/{category.Id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
    [Fact]
    public async Task DeleteCategory_WithoutProducts_Succeeds()
    {
        var client = await _fixture.CreateAuthenticatedClientAsync();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var categoryResponse = await client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest($"Category-{suffix}", null));
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryDto>();
        var deleteResponse = await client.DeleteAsync($"/api/categories/{category!.Id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
