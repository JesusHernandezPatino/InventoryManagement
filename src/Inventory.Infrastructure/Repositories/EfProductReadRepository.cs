using Inventory.Application.Abstractions;
using Inventory.Application.Common;
using Inventory.Application.Products.Dtos;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Repositories;

public sealed class EfProductReadRepository : IProductReadRepository
{
    private readonly AppDbContext _dbContext;
    public EfProductReadRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    public Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _dbContext.Products.AsNoTracking()
            .Where(product => product.Id == id)
            .Join(_dbContext.Categories.AsNoTracking(), product => product.CategoryId, category => category.Id, (product, category) => new ProductDto(
                product.Id, product.Sku, product.Name, product.Price, product.Stock, product.CategoryId, category.Name, product.CreatedAt, product.UpdatedAt))
            .FirstOrDefaultAsync(cancellationToken);
    }
    public async Task<PagedResult<ProductDto>> GetPagedAsync(int? categoryId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var products = _dbContext.Products.AsNoTracking();
        if (categoryId.HasValue)
            products = products.Where(product => product.CategoryId == categoryId.Value);
        var totalCount = await products.CountAsync(cancellationToken);
        var items = await products
            .OrderBy(product => product.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Join(_dbContext.Categories.AsNoTracking(), product => product.CategoryId, category => category.Id, (product, category) => new ProductDto(
                product.Id, product.Sku, product.Name, product.Price, product.Stock, product.CategoryId, category.Name, product.CreatedAt, product.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductDto>(items, totalCount, page, pageSize);
    }
    public Task<bool> ExistsForCategoryAsync(int categoryId, CancellationToken cancellationToken)
    {
        return _dbContext.Products.AsNoTracking().AnyAsync(product => product.CategoryId == categoryId, cancellationToken);
    }
}
