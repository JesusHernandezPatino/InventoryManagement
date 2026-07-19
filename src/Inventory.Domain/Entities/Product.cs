using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;

namespace Inventory.Domain.Entities;

public sealed class Product
{
    public int Id { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int Stock { get; private set; }
    public int CategoryId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    private Product()
    {
    }
    public static Product Create(string sku, string name, decimal price, int initialStock, int categoryId)
    {
        ValidateSku(sku);
        ValidateName(name);
        ValidatePrice(price);
        ValidateStock(initialStock);
        var product = new Product
        {
            Sku = sku,
            Name = name,
            Price = price,
            Stock = initialStock,
            CategoryId = categoryId,
            CreatedAt = DateTime.UtcNow
        };

        return product;
    }
    public static Product Reconstitute(int id, string sku, string name, decimal price, int stock, int categoryId, DateTime createdAt, DateTime? updatedAt)
    {
        return new Product
        {
            Id = id,
            Sku = sku,
            Name = name,
            Price = price,
            Stock = stock,
            CategoryId = categoryId,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt
        };
    }
    public void UpdateDetails(string name, decimal price, int categoryId)
    {
        ValidateName(name);
        ValidatePrice(price);
        Name = name;
        Price = price;
        CategoryId = categoryId;
        UpdatedAt = DateTime.UtcNow;
    }
    public void ApplyMovement(MovementType movementType, int quantity)
    {
        ValidateQuantity(quantity);
        if (movementType == MovementType.Out && quantity > Stock)
            throw new InsufficientStockException(Id, Stock, quantity);
        Stock = movementType == MovementType.In ? Stock + quantity : Stock - quantity;
        UpdatedAt = DateTime.UtcNow;
    }
    private static void ValidateSku(string sku)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("Product SKU is required.");
    }
    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Product name is required.");
    }
    private static void ValidatePrice(decimal price)
    {
        if (price < 0)
            throw new DomainException("Product price cannot be negative.");
    }
    private static void ValidateStock(int stock)
    {
        if (stock < 0)
            throw new DomainException("Product initial stock cannot be negative.");
    }
    private static void ValidateQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Movement quantity must be greater than zero.");
    }
}
