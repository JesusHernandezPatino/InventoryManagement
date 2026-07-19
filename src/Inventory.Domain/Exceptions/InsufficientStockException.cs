namespace Inventory.Domain.Exceptions;

public sealed class InsufficientStockException : DomainException
{
    public InsufficientStockException(int productId, int availableStock, int requestedQuantity)
        : base($"Product {productId} has insufficient stock. Available: {availableStock}, requested: {requestedQuantity}.")
    {
    }
}
