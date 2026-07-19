namespace Inventory.Infrastructure.Repositories.Models;

internal sealed record CategoryRow(int Id, string Name, string? Description, DateTime CreatedAt);
