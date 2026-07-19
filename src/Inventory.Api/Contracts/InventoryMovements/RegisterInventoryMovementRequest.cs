using Inventory.Domain.Enums;

namespace Inventory.Api.Contracts.InventoryMovements;

public sealed record RegisterInventoryMovementRequest(MovementType MovementType, int Quantity, string? Reason);
