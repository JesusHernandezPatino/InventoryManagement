using Inventory.Application.Categories.Dtos;
using MediatR;

namespace Inventory.Application.Categories.Queries.GetCategoryById;

public sealed record GetCategoryByIdQuery(int Id) : IRequest<CategoryDto>;
