using Inventory.Application.Abstractions;
using Inventory.Application.Common;
using Inventory.Application.InventoryMovements.Dtos;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

public sealed class EfInventoryMovementReadRepository : IInventoryMovementReadRepository
{
    private readonly AppDbContext _dbContext;
    public EfInventoryMovementReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    public async Task<PagedResult<InventoryMovementDto>> GetByProductAsync(int productId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var movements = _dbContext.InventoryMovements.AsNoTracking().Where(movement => movement.ProductId == productId);
        var totalCount = await movements.CountAsync(cancellationToken);
        var items = await movements
            .OrderByDescending(movement => movement.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(movement => new InventoryMovementDto(movement.Id, movement.ProductId, movement.MovementType, movement.Quantity, movement.Reason, movement.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<InventoryMovementDto>(items, totalCount, page, pageSize);
    }
    public Task<bool> ExistsForProductAsync(int productId, CancellationToken cancellationToken)
    {
        return _dbContext.InventoryMovements.AsNoTracking().AnyAsync(movement => movement.ProductId == productId, cancellationToken);
    }
}
