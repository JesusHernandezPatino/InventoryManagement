using Inventory.Application.Abstractions;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;
using MediatR;

namespace Inventory.Application.Categories.Commands.DeleteCategory;

public sealed class DeleteCategoryCommandHandler : IRequestHandler<DeleteCategoryCommand>
{
    private readonly ICategoryWriteRepository _categoryWriteRepository;
    private readonly IProductReadRepository _productReadRepository;
    public DeleteCategoryCommandHandler(ICategoryWriteRepository categoryWriteRepository, IProductReadRepository productReadRepository)
    {
        _categoryWriteRepository = categoryWriteRepository;
        _productReadRepository = productReadRepository;
    }
    public async Task Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await _categoryWriteRepository.GetByIdForUpdateAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), request.Id);
        if (await _productReadRepository.ExistsForCategoryAsync(category.Id, cancellationToken))
            throw new DomainException($"Category '{category.Name}' cannot be deleted because it has associated products.");
        await _categoryWriteRepository.DeleteAsync(category.Id, cancellationToken);
    }
}
