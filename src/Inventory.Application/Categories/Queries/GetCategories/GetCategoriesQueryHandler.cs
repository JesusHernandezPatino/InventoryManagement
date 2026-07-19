using Inventory.Application.Abstractions;
using Inventory.Application.Categories.Dtos;
using Inventory.Application.Common;
using MediatR;

namespace Inventory.Application.Categories.Queries.GetCategories;

public sealed class GetCategoriesQueryHandler : IRequestHandler<GetCategoriesQuery, PagedResult<CategoryDto>>
{
    private readonly ICategoryReadRepository _categoryReadRepository;
    public GetCategoriesQueryHandler(ICategoryReadRepository categoryReadRepository)
    {
        _categoryReadRepository = categoryReadRepository;
    }
    public Task<PagedResult<CategoryDto>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken)
    {
        return _categoryReadRepository.GetPagedAsync(request.Page, request.PageSize, cancellationToken);
    }
}
