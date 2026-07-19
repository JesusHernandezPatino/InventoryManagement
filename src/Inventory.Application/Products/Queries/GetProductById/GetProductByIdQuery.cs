using Inventory.Application.Products.Dtos;
using MediatR;

namespace Inventory.Application.Products.Queries.GetProductById;

public sealed record GetProductByIdQuery(int Id) : IRequest<ProductDto>;
