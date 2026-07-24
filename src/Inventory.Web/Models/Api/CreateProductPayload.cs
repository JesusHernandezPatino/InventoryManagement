namespace Inventory.Web.Models.Api;

public sealed record CreateProductPayload(string Sku, string Name, decimal Price, int InitialStock, int CategoryId);
