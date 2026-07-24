using Inventory.Application.Common;
using Inventory.Application.InventoryMovements.Dtos;

namespace Inventory.Application.Abstractions;

public interface IInventoryMovementReadRepository
{
    Task<PagedResult<InventoryMovementDto>> GetByProductAsync(int productId, int page, int pageSize, CancellationToken cancellationToken);
    Task<bool> ExistsForProductAsync(int productId, CancellationToken cancellationToken);
}
