using Inventory.Application.Abstractions;
using Inventory.Application.Categories.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;
using MediatR;

namespace Inventory.Application.Categories.Commands.CreateCategory;

public sealed class CreateCategoryCommandHandler : IRequestHandler<CreateCategoryCommand, CategoryDto>
{
    private readonly ICategoryWriteRepository _categoryWriteRepository;
    public CreateCategoryCommandHandler(ICategoryWriteRepository categoryWriteRepository)
    {
        _categoryWriteRepository = categoryWriteRepository;
    }
    public async Task<CategoryDto> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        if (await _categoryWriteRepository.NameExistsAsync(request.Name, null, cancellationToken))
            throw new DomainException($"A category named '{request.Name}' already exists.");
        var category = Category.Create(request.Name, request.Description);
        var id = await _categoryWriteRepository.AddAsync(category, cancellationToken);

        return new CategoryDto(id, category.Name, category.Description, category.CreatedAt);
    }
}
