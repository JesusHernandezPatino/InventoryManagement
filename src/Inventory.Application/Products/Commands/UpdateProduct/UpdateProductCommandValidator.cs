using FluentValidation;

namespace Inventory.Application.Products.Commands.UpdateProduct;

public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(command => command.Id).GreaterThan(0);
        RuleFor(command => command.Name).NotEmpty().MinimumLength(3).MaximumLength(200);
        RuleFor(command => command.Price).GreaterThanOrEqualTo(0);
        RuleFor(command => command.CategoryId).GreaterThan(0);
    }
}
