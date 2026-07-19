using Inventory.Application.Common;
using Inventory.Application.Products.Dtos;

namespace Inventory.Application.Abstractions;

public interface IProductReadRepository
{
    Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<PagedResult<ProductDto>> GetPagedAsync(int? categoryId, int page, int pageSize, CancellationToken cancellationToken);
    Task<bool> ExistsForCategoryAsync(int categoryId, CancellationToken cancellationToken);
}
