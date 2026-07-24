using FluentValidation;

namespace Inventory.Application.Categories.Commands.CreateCategory;

public sealed class CreateCategoryCommandValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MinimumLength(3).MaximumLength(100);
        RuleFor(command => command.Description).MinimumLength(3).MaximumLength(500).When(command => !string.IsNullOrEmpty(command.Description));
    }
}
