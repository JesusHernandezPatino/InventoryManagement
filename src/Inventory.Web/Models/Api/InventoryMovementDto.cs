namespace Inventory.Web.Models.Api;

public sealed record InventoryMovementDto(int Id, int ProductId, MovementType MovementType, int Quantity, string? Reason, DateTime CreatedAt);
