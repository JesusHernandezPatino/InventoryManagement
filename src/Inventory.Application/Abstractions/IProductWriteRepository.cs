using Inventory.Domain.Entities;

namespace Inventory.Application.Abstractions;

public interface IProductWriteRepository
{
    Task<int> AddAsync(Product product, CancellationToken cancellationToken);
    Task UpdateAsync(Product product, CancellationToken cancellationToken);
    Task DeleteAsync(int id, CancellationToken cancellationToken);
    Task<Product?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken);
    Task<bool> SkuExistsAsync(string sku, int? excludingId, CancellationToken cancellationToken);
}
