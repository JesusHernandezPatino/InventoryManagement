using Inventory.Application.Categories.Dtos;
using Inventory.Application.Common;
using MediatR;

namespace Inventory.Application.Categories.Queries.GetCategories;

public sealed record GetCategoriesQuery(int Page, int PageSize) : IRequest<PagedResult<CategoryDto>>;
