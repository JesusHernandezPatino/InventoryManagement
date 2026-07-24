using FluentValidation;

namespace Inventory.Application.Categories.Commands.UpdateCategory;

public sealed class UpdateCategoryCommandValidator : AbstractValidator<UpdateCategoryCommand>
{
    public UpdateCategoryCommandValidator()
    {
        RuleFor(command => command.Id).GreaterThan(0);
        RuleFor(command => command.Name).NotEmpty().MinimumLength(3).MaximumLength(100);
        RuleFor(command => command.Description).MinimumLength(3).MaximumLength(500).When(command => !string.IsNullOrEmpty(command.Description));
    }
}
