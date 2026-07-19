using Inventory.Application.Abstractions;
using Inventory.Application.Common;
using Inventory.Application.InventoryMovements.Dtos;
using MediatR;

namespace Inventory.Application.InventoryMovements.Queries.GetInventoryMovementsByProduct;

public sealed class GetInventoryMovementsByProductQueryHandler : IRequestHandler<GetInventoryMovementsByProductQuery, PagedResult<InventoryMovementDto>>
{
    private readonly IInventoryMovementReadRepository _inventoryMovementReadRepository;
    public GetInventoryMovementsByProductQueryHandler(IInventoryMovementReadRepository inventoryMovementReadRepository)
    {
        _inventoryMovementReadRepository = inventoryMovementReadRepository;
    }
    public Task<PagedResult<InventoryMovementDto>> Handle(GetInventoryMovementsByProductQuery request, CancellationToken cancellationToken)
    {
        return _inventoryMovementReadRepository.GetByProductAsync(request.ProductId, request.Page, request.PageSize, cancellationToken);
    }
}
