using FluentValidation;

namespace Inventory.Application.Products.Commands.CreateProduct;

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(command => command.Sku).NotEmpty().MaximumLength(50);
        RuleFor(command => command.Name).NotEmpty().MinimumLength(3).MaximumLength(200);
        RuleFor(command => command.Price).GreaterThanOrEqualTo(0);
        RuleFor(command => command.InitialStock).GreaterThanOrEqualTo(0);
        RuleFor(command => command.CategoryId).GreaterThan(0);
    }
}
