using Inventory.Application.Common;
using Inventory.Application.InventoryMovements.Dtos;
using MediatR;

namespace Inventory.Application.InventoryMovements.Queries.GetInventoryMovementsByProduct;

public sealed record GetInventoryMovementsByProductQuery(int ProductId, int Page, int PageSize) : IRequest<PagedResult<InventoryMovementDto>>;
