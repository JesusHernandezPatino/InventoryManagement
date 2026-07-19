using FluentAssertions;
using Inventory.Application.Abstractions;
using Inventory.Application.Products.Commands.CreateProduct;
using Inventory.Domain.Entities;
using Inventory.Domain.Exceptions;
using NSubstitute;
using Xunit;

namespace Inventory.Application.Tests.Products;

public sealed class CreateProductCommandHandlerTests
{
    private readonly IProductWriteRepository _productWriteRepository = Substitute.For<IProductWriteRepository>();
    private readonly ICategoryWriteRepository _categoryWriteRepository = Substitute.For<ICategoryWriteRepository>();
    private readonly CreateProductCommandHandler _handler;
    public CreateProductCommandHandlerTests()
    {
        _handler = new CreateProductCommandHandler(_productWriteRepository, _categoryWriteRepository);
    }
    [Fact]
    public async Task Handle_WithValidCommand_CreatesProductAndReturnsDto()
    {
        var category = Category.Reconstitute(1, "Electronics", null, DateTime.UtcNow);
        _categoryWriteRepository.GetByIdForUpdateAsync(1, Arg.Any<CancellationToken>()).Returns(category);
        _productWriteRepository.SkuExistsAsync("SKU-1", null, Arg.Any<CancellationToken>()).Returns(false);
        _productWriteRepository.AddAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>()).Returns(42);
        var command = new CreateProductCommand("SKU-1", "Keyboard", 49.99m, 10, 1);
        var result = await _handler.Handle(command, CancellationToken.None);
        result.Id.Should().Be(42);
        result.CategoryName.Should().Be("Electronics");
    }
    [Fact]
    public async Task Handle_WithUnknownCategory_ThrowsNotFoundException()
    {
        _categoryWriteRepository.GetByIdForUpdateAsync(1, Arg.Any<CancellationToken>()).Returns((Category?)null);
        var command = new CreateProductCommand("SKU-1", "Keyboard", 49.99m, 10, 1);
        var action = async () => await _handler.Handle(command, CancellationToken.None);
        await action.Should().ThrowAsync<NotFoundException>();
    }
    [Fact]
    public async Task Handle_WithDuplicateSku_ThrowsDomainException()
    {
        var category = Category.Reconstitute(1, "Electronics", null, DateTime.UtcNow);
        _categoryWriteRepository.GetByIdForUpdateAsync(1, Arg.Any<CancellationToken>()).Returns(category);
        _productWriteRepository.SkuExistsAsync("SKU-1", null, Arg.Any<CancellationToken>()).Returns(true);
        var command = new CreateProductCommand("SKU-1", "Keyboard", 49.99m, 10, 1);
        var action = async () => await _handler.Handle(command, CancellationToken.None);
        await action.Should().ThrowAsync<DomainException>();
    }
}
