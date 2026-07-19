using Inventory.Application.Products.Dtos;
using MediatR;

namespace Inventory.Application.Products.Commands.CreateProduct;

public sealed record CreateProductCommand(string Sku, string Name, decimal Price, int InitialStock, int CategoryId) : IRequest<ProductDto>;
