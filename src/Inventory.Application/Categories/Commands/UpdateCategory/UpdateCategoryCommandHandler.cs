using Inventory.Application.Abstractions;
using Inventory.Application.Categories.Dtos;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;
using MediatR;

namespace Inventory.Application.Categories.Commands.UpdateCategory;

public sealed class UpdateCategoryCommandHandler : IRequestHandler<UpdateCategoryCommand, CategoryDto>
{
    private readonly ICategoryWriteRepository _categoryWriteRepository;
    public UpdateCategoryCommandHandler(ICategoryWriteRepository categoryWriteRepository)
    {
        _categoryWriteRepository = categoryWriteRepository;
    }
    public async Task<CategoryDto> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await _categoryWriteRepository.GetByIdForUpdateAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), request.Id);
        category.UpdateDetails(request.Name, request.Description);
        await _categoryWriteRepository.UpdateAsync(category, cancellationToken);

        return new CategoryDto(category.Id, category.Name, category.Description, category.CreatedAt);
    }
}
