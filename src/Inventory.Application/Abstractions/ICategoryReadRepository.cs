using Inventory.Application.Categories.Dtos;
using Inventory.Application.Common;

namespace Inventory.Application.Abstractions;

public interface ICategoryReadRepository
{
    Task<CategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<PagedResult<CategoryDto>> GetPagedAsync(int page, int pageSize, CancellationToken cancellationToken);
}
