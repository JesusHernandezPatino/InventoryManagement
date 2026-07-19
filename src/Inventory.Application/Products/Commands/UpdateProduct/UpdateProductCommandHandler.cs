using Inventory.Application.Abstractions;
using Inventory.Application.Products.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;
using MediatR;

namespace Inventory.Application.Products.Commands.UpdateProduct;

public sealed class UpdateProductCommandHandler : IRequestHandler<UpdateProductCommand, ProductDto>
{
    private readonly IProductWriteRepository _productWriteRepository;
    private readonly ICategoryWriteRepository _categoryWriteRepository;
    public UpdateProductCommandHandler(IProductWriteRepository productWriteRepository, ICategoryWriteRepository categoryWriteRepository)
    {
        _productWriteRepository = productWriteRepository;
        _categoryWriteRepository = categoryWriteRepository;
    }
    public async Task<ProductDto> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _productWriteRepository.GetByIdForUpdateAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), request.Id);
        var category = await _categoryWriteRepository.GetByIdForUpdateAsync(request.CategoryId, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), request.CategoryId);
        product.UpdateDetails(request.Name, request.Price, request.CategoryId);
        await _productWriteRepository.UpdateAsync(product, cancellationToken);

        return new ProductDto(product.Id, product.Sku, product.Name, product.Price, product.Stock, product.CategoryId, category.Name, product.CreatedAt, product.UpdatedAt);
    }
}
