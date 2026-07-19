using FluentAssertions;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;
using Xunit;

namespace Inventory.Domain.Tests;

public sealed class ProductTests
{
    [Fact]
    public void Create_WithValidData_SetsInitialValues()
    {
        var product = Product.Create("SKU-1", "Keyboard", 49.99m, 10, 1);
        product.Sku.Should().Be("SKU-1");
        product.Stock.Should().Be(10);
    }
    [Fact]
    public void Create_WithNegativePrice_ThrowsDomainException()
    {
        var action = () => Product.Create("SKU-1", "Keyboard", -1m, 10, 1);
        action.Should().Throw<DomainException>();
    }
    [Fact]
    public void ApplyMovement_WithInMovement_IncreasesStock()
    {
        var product = Product.Create("SKU-1", "Keyboard", 49.99m, 10, 1);
        product.ApplyMovement(MovementType.In, 5);
        product.Stock.Should().Be(15);
    }
    [Fact]
    public void ApplyMovement_WithOutMovementWithinStock_DecreasesStock()
    {
        var product = Product.Create("SKU-1", "Keyboard", 49.99m, 10, 1);
        product.ApplyMovement(MovementType.Out, 4);
        product.Stock.Should().Be(6);
    }
    [Fact]
    public void ApplyMovement_WithOutMovementExceedingStock_ThrowsInsufficientStockException()
    {
        var product = Product.Create("SKU-1", "Keyboard", 49.99m, 10, 1);
        var action = () => product.ApplyMovement(MovementType.Out, 20);
        action.Should().Throw<InsufficientStockException>();
    }
    [Fact]
    public void ApplyMovement_WithZeroQuantity_ThrowsDomainException()
    {
        var product = Product.Create("SKU-1", "Keyboard", 49.99m, 10, 1);
        var action = () => product.ApplyMovement(MovementType.In, 0);
        action.Should().Throw<DomainException>();
    }
}
