using Inventory.Application.Abstractions;
using Inventory.Application.Categories.Dtos;
using Inventory.Application.Common;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

public sealed class EfCategoryReadRepository : ICategoryReadRepository
{
    private readonly AppDbContext _dbContext;
    public EfCategoryReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    public Task<CategoryDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _dbContext.Categories.AsNoTracking()
            .Where(category => category.Id == id)
            .Select(category => new CategoryDto(category.Id, category.Name, category.Description, category.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);
    }
    public async Task<PagedResult<CategoryDto>> GetPagedAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var categories = _dbContext.Categories.AsNoTracking();
        var totalCount = await categories.CountAsync(cancellationToken);
        var items = await categories
            .OrderBy(category => category.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(category => new CategoryDto(category.Id, category.Name, category.Description, category.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<CategoryDto>(items, totalCount, page, pageSize);
    }
}
