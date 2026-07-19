using Inventory.Domain.Entities;

namespace Inventory.Application.Abstractions;

public interface IInventoryMovementWriteRepository
{
    Task<int> RegisterAsync(Product product, int previousStock, InventoryMovement movement, CancellationToken cancellationToken);
}
