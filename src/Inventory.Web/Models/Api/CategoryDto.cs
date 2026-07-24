namespace Inventory.Web.Models.Api;

public sealed record CategoryDto(int Id, string Name, string? Description, DateTime CreatedAt);
