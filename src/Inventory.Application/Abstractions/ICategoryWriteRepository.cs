using Inventory.Domain.Entities;

namespace Inventory.Application.Abstractions;

public interface ICategoryWriteRepository
{
    Task<int> AddAsync(Category category, CancellationToken cancellationToken);
    Task UpdateAsync(Category category, CancellationToken cancellationToken);
    Task DeleteAsync(int id, CancellationToken cancellationToken);
    Task<Category?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken);
    Task<bool> NameExistsAsync(string name, int? excludingId, CancellationToken cancellationToken);
}
