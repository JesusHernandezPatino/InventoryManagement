using FluentValidation;

namespace Inventory.Application.InventoryMovements.Queries.GetInventoryMovementsByProduct;

public sealed class GetInventoryMovementsByProductQueryValidator : AbstractValidator<GetInventoryMovementsByProductQuery>
{
    public GetInventoryMovementsByProductQueryValidator()
    {
        RuleFor(query => query.ProductId).GreaterThan(0);
        RuleFor(query => query.Page).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}
