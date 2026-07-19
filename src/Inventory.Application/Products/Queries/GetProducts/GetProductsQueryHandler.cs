using Inventory.Application.Abstractions;
using Inventory.Application.Common;
using Inventory.Application.Products.Dtos;
using MediatR;

namespace Inventory.Application.Products.Queries.GetProducts;

public sealed class GetProductsQueryHandler : IRequestHandler<GetProductsQuery, PagedResult<ProductDto>>
{
    private readonly IProductReadRepository _productReadRepository;
    public GetProductsQueryHandler(IProductReadRepository productReadRepository)
    {
        _productReadRepository = productReadRepository;
    }
    public Task<PagedResult<ProductDto>> Handle(GetProductsQuery request, CancellationToken cancellationToken)
    {
        return _productReadRepository.GetPagedAsync(request.CategoryId, request.Page, request.PageSize, cancellationToken);
    }
}
