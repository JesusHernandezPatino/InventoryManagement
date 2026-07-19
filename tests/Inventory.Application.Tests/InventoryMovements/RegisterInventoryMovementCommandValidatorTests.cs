using FluentValidation.TestHelper;
using Inventory.Application.InventoryMovements.Commands.RegisterInventoryMovement;
using Inventory.Domain.Enums;
using Xunit;

namespace Inventory.Application.Tests.InventoryMovements;

public sealed class RegisterInventoryMovementCommandValidatorTests
{
    private readonly RegisterInventoryMovementCommandValidator _validator = new();
    [Fact]
    public void Validate_WithZeroQuantity_HasValidationErrorForQuantity()
    {
        var command = new RegisterInventoryMovementCommand(1, MovementType.In, 0, null);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(c => c.Quantity);
    }
    [Fact]
    public void Validate_WithValidCommand_HasNoValidationErrors()
    {
        var command = new RegisterInventoryMovementCommand(1, MovementType.In, 5, "Restock");
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
