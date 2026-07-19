namespace Inventory.Api.Contracts.Products;

public sealed record CreateProductRequest(string Sku, string Name, decimal Price, int InitialStock, int CategoryId);
