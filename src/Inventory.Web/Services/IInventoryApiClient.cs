using Inventory.Web.Models.Api;

namespace Inventory.Web.Services;

public interface IInventoryApiClient
{
    Task<PagedResultDto<ProductDto>> GetProductsAsync(int? categoryId, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<ProductDto> GetProductByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ProductDto> CreateProductAsync(CreateProductPayload payload, CancellationToken cancellationToken = default);
    Task<ProductDto> UpdateProductAsync(int id, UpdateProductPayload payload, CancellationToken cancellationToken = default);
    Task DeleteProductAsync(int id, CancellationToken cancellationToken = default);
    Task<PagedResultDto<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<CategoryDto> GetCategoryByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CategoryDto> CreateCategoryAsync(CreateCategoryPayload payload, CancellationToken cancellationToken = default);
    Task<CategoryDto> UpdateCategoryAsync(int id, UpdateCategoryPayload payload, CancellationToken cancellationToken = default);
    Task DeleteCategoryAsync(int id, CancellationToken cancellationToken = default);
    Task<PagedResultDto<InventoryMovementDto>> GetMovementsAsync(int productId, CancellationToken cancellationToken = default);
    Task<InventoryMovementDto> RegisterMovementAsync(int productId, RegisterMovementPayload payload, CancellationToken cancellationToken = default);
}
