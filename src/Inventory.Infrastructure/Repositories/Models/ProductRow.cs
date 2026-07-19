namespace Inventory.Infrastructure.Repositories.Models;

internal sealed record ProductRow(int Id, string Sku, string Name, decimal Price, int Stock, int CategoryId, DateTime CreatedAt, DateTime? UpdatedAt);
