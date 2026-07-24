using FluentAssertions;
using Inventory.Api.Contracts.Products;
using Inventory.Api.Controllers;
using Inventory.Application.Common;
using Inventory.Application.Products.Commands.CreateProduct;
using Inventory.Application.Products.Commands.DeleteProduct;
using Inventory.Application.Products.Commands.UpdateProduct;
using Inventory.Application.Products.Dtos;
using Inventory.Application.Products.Queries.GetProductById;
using Inventory.Application.Products.Queries.GetProducts;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Inventory.Api.Tests.Controllers;

public sealed class ProductsControllerTests
{
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly ProductsController _sut;
    public ProductsControllerTests()
    {
        _sut = new ProductsController(_mediator);
    }
    private static ProductDto SampleProduct(int id = 1) =>
        new(id, "SKU-1", "Widget", 9.99m, 10, 1, "Category", DateTime.UtcNow, null);
    [Fact]
    public async Task GetProducts_ReturnsOkWithPagedResult()
    {
        var paged = new PagedResult<ProductDto>([SampleProduct()], 1, 1, 20);
        _mediator.Send(Arg.Any<GetProductsQuery>()).Returns(paged);
        var result = await _sut.GetProducts(categoryId: null);
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeSameAs(paged);
    }
    [Fact]
    public async Task GetProductById_ReturnsOkWithProduct()
    {
        var product = SampleProduct();
        _mediator.Send(Arg.Any<GetProductByIdQuery>()).Returns(product);
        var result = await _sut.GetProductById(1);
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeSameAs(product);
    }
    [Fact]
    public async Task CreateProduct_ReturnsCreatedAtActionWithProduct()
    {
        var product = SampleProduct();
        _mediator.Send(Arg.Any<CreateProductCommand>()).Returns(product);
        var request = new CreateProductRequest("SKU-1", "Widget", 9.99m, 10, 1);
        var result = await _sut.CreateProduct(request);
        var created = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.ActionName.Should().Be(nameof(ProductsController.GetProductById));
        created.Value.Should().BeSameAs(product);
    }
    [Fact]
    public async Task UpdateProduct_ReturnsOkWithProduct()
    {
        var product = SampleProduct();
        _mediator.Send(Arg.Any<UpdateProductCommand>()).Returns(product);
        var request = new UpdateProductRequest("Widget", 9.99m, 1);
        var result = await _sut.UpdateProduct(1, request);
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeSameAs(product);
    }
    [Fact]
    public async Task DeleteProduct_ReturnsNoContent()
    {
        var result = await _sut.DeleteProduct(1);
        result.Should().BeOfType<NoContentResult>();
        await _mediator.Received(1).Send(Arg.Is<DeleteProductCommand>(c => c.Id == 1));
    }
}
