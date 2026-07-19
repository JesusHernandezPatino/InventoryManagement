using Inventory.Application.Categories.Dtos;
using MediatR;

namespace Inventory.Application.Categories.Commands.UpdateCategory;

public sealed record UpdateCategoryCommand(int Id, string Name, string? Description) : IRequest<CategoryDto>;
