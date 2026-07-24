namespace Inventory.Web.Models.Api;

public sealed record ProductDto(int Id, string Sku, string Name, decimal Price, int Stock, int CategoryId, string CategoryName, DateTime CreatedAt, DateTime? UpdatedAt);
