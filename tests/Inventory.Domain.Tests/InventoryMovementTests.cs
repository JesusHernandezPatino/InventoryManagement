using FluentAssertions;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;
using Xunit;

namespace Inventory.Domain.Tests;

public sealed class InventoryMovementTests
{
    [Fact]
    public void Create_WithValidQuantity_SetsQuantity()
    {
        var movement = InventoryMovement.Create(1, MovementType.In, 10, "Initial stock");
        movement.Quantity.Should().Be(10);
    }
    [Fact]
    public void Create_WithZeroQuantity_ThrowsDomainException()
    {
        var action = () => InventoryMovement.Create(1, MovementType.In, 0, null);
        action.Should().Throw<DomainException>();
    }
    [Fact]
    public void Create_WithNegativeQuantity_ThrowsDomainException()
    {
        var action = () => InventoryMovement.Create(1, MovementType.Out, -5, null);
        action.Should().Throw<DomainException>();
    }
}
