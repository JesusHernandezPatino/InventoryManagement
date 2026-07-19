using FluentValidation;

namespace Inventory.Application.InventoryMovements.Commands.RegisterInventoryMovement;

public sealed class RegisterInventoryMovementCommandValidator : AbstractValidator<RegisterInventoryMovementCommand>
{
    public RegisterInventoryMovementCommandValidator()
    {
        RuleFor(command => command.ProductId).GreaterThan(0);
        RuleFor(command => command.Quantity).GreaterThan(0);
        RuleFor(command => command.MovementType).IsInEnum();
        RuleFor(command => command.Reason).MaximumLength(300);
    }
}
