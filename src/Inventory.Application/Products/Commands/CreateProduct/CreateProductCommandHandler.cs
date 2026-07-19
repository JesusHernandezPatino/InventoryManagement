using Inventory.Application.Abstractions;
using Inventory.Application.Products.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;
using MediatR;

namespace Inventory.Application.Products.Commands.CreateProduct;

public sealed class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, ProductDto>
{
    private readonly IProductWriteRepository _productWriteRepository;
    private readonly ICategoryWriteRepository _categoryWriteRepository;
    public CreateProductCommandHandler(IProductWriteRepository productWriteRepository, ICategoryWriteRepository categoryWriteRepository)
    {
        _productWriteRepository = productWriteRepository;
        _categoryWriteRepository = categoryWriteRepository;
    }
    public async Task<ProductDto> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var category = await _categoryWriteRepository.GetByIdForUpdateAsync(request.CategoryId, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), request.CategoryId);
        if (await _productWriteRepository.SkuExistsAsync(request.Sku, null, cancellationToken))
            throw new DomainException($"A product with SKU '{request.Sku}' already exists.");
        var product = Product.Create(request.Sku, request.Name, request.Price, request.InitialStock, request.CategoryId);
        var id = await _productWriteRepository.AddAsync(product, cancellationToken);

        return new ProductDto(id, product.Sku, product.Name, product.Price, product.Stock, product.CategoryId, category.Name, product.CreatedAt, product.UpdatedAt);
    }
}
