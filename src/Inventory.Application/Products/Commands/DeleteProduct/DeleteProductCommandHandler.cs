using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;
using MediatR;

namespace Inventory.Application.Products.Commands.DeleteProduct;

public sealed class DeleteProductCommandHandler : IRequestHandler<DeleteProductCommand>
{
    private readonly IProductWriteRepository _productWriteRepository;
    private readonly IInventoryMovementReadRepository _inventoryMovementReadRepository;
    public DeleteProductCommandHandler(IProductWriteRepository productWriteRepository, IInventoryMovementReadRepository inventoryMovementReadRepository)
    {
        _productWriteRepository = productWriteRepository;
        _inventoryMovementReadRepository = inventoryMovementReadRepository;
    }
    public async Task Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _productWriteRepository.GetByIdForUpdateAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.Id);
        if (await _inventoryMovementReadRepository.ExistsForProductAsync(product.Id, cancellationToken))
            throw new DomainException($"Product '{product.Sku}' cannot be deleted because it has associated inventory movements.");
        await _productWriteRepository.DeleteAsync(product.Id, cancellationToken);
    }
}
