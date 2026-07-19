using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Entities;

public sealed class InventoryMovement
{
    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public MovementType MovementType { get; private set; }
    public int Quantity { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    private InventoryMovement()
    {
    }
    public static InventoryMovement Create(int productId, MovementType movementType, int quantity, string? reason)
    {
        if (quantity <= 0)
            throw new DomainException("Movement quantity must be greater than zero.");
        var movement = new InventoryMovement
        {
            ProductId = productId,
            MovementType = movementType,
            Quantity = quantity,
            Reason = reason,
            CreatedAt = DateTime.UtcNow
        };

        return movement;
    }
    public static InventoryMovement Reconstitute(int id, int productId, MovementType movementType, int quantity, string? reason, DateTime createdAt)
    {
        return new InventoryMovement
        {
            Id = id,
            ProductId = productId,
            MovementType = movementType,
            Quantity = quantity,
            Reason = reason,
            CreatedAt = createdAt
        };
    }
}
