namespace Inventory.Application.Categories.Dtos;

public sealed record CategoryDto(int Id, string Name, string? Description, DateTime CreatedAt);
