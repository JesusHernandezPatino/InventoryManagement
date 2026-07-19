using Inventory.Domain.Enums;

namespace Inventory.Application.InventoryMovements.Dtos;

public sealed record InventoryMovementDto(int Id, int ProductId, MovementType MovementType, int Quantity, string? Reason, DateTime CreatedAt);
