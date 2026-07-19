using Inventory.Application.Abstractions;
using Inventory.Application.InventoryMovements.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;
using MediatR;

namespace Inventory.Application.InventoryMovements.Commands.RegisterInventoryMovement;

public sealed class RegisterInventoryMovementCommandHandler : IRequestHandler<RegisterInventoryMovementCommand, InventoryMovementDto>
{
    private readonly IProductWriteRepository _productWriteRepository;
    private readonly IInventoryMovementWriteRepository _inventoryMovementWriteRepository;
    public RegisterInventoryMovementCommandHandler(IProductWriteRepository productWriteRepository, IInventoryMovementWriteRepository inventoryMovementWriteRepository)
    {
        _productWriteRepository = productWriteRepository;
        _inventoryMovementWriteRepository = inventoryMovementWriteRepository;
    }
    public async Task<InventoryMovementDto> Handle(RegisterInventoryMovementCommand request, CancellationToken cancellationToken)
    {
        var product = await _productWriteRepository.GetByIdForUpdateAsync(request.ProductId, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.ProductId);
        var previousStock = product.Stock;
        product.ApplyMovement(request.MovementType, request.Quantity);
        var movement = InventoryMovement.Create(request.ProductId, request.MovementType, request.Quantity, request.Reason);
        var id = await _inventoryMovementWriteRepository.RegisterAsync(product, previousStock, movement, cancellationToken);

        return new InventoryMovementDto(id, movement.ProductId, movement.MovementType, movement.Quantity, movement.Reason, movement.CreatedAt);
    }
}
