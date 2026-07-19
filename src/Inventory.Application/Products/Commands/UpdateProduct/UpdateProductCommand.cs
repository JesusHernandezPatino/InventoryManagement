using Inventory.Application.Products.Dtos;
using MediatR;

namespace Inventory.Application.Products.Commands.UpdateProduct;

public sealed record UpdateProductCommand(int Id, string Name, decimal Price, int CategoryId) : IRequest<ProductDto>;
