using FluentAssertions;
using Inventory.Application.Abstractions;
using Inventory.Application.InventoryMovements.Commands.RegisterInventoryMovement;
using Inventory.Domain.Entities;
using Inventory.Domain.Enums;
using Inventory.Domain.Exceptions;
using NSubstitute;
using Xunit;

namespace Inventory.Application.Tests.InventoryMovements;

public sealed class RegisterInventoryMovementCommandHandlerTests
{
    private readonly IProductWriteRepository _productWriteRepository = Substitute.For<IProductWriteRepository>();
    private readonly IInventoryMovementWriteRepository _inventoryMovementWriteRepository = Substitute.For<IInventoryMovementWriteRepository>();
    private readonly RegisterInventoryMovementCommandHandler _handler;
    public RegisterInventoryMovementCommandHandlerTests()
    {
        _handler = new RegisterInventoryMovementCommandHandler(_productWriteRepository, _inventoryMovementWriteRepository);
    }
    [Fact]
    public async Task Handle_WithInMovement_IncreasesStockAndRegistersMovement()
    {
        var product = Product.Reconstitute(1, "SKU-1", "Keyboard", 49.99m, 10, 1, DateTime.UtcNow, null);
        _productWriteRepository.GetByIdForUpdateAsync(1, Arg.Any<CancellationToken>()).Returns(product);
        _inventoryMovementWriteRepository.RegisterAsync(Arg.Any<Product>(), 10, Arg.Any<InventoryMovement>(), Arg.Any<CancellationToken>()).Returns(99);
        var command = new RegisterInventoryMovementCommand(1, MovementType.In, 5, "Restock");
        var result = await _handler.Handle(command, CancellationToken.None);
        result.Id.Should().Be(99);
        product.Stock.Should().Be(15);
    }
    [Fact]
    public async Task Handle_WithOutMovementExceedingStock_ThrowsInsufficientStockExceptionWithoutPersisting()
    {
        var product = Product.Reconstitute(1, "SKU-1", "Keyboard", 49.99m, 3, 1, DateTime.UtcNow, null);
        _productWriteRepository.GetByIdForUpdateAsync(1, Arg.Any<CancellationToken>()).Returns(product);
        var command = new RegisterInventoryMovementCommand(1, MovementType.Out, 10, "Sale");
        var action = async () => await _handler.Handle(command, CancellationToken.None);
        await action.Should().ThrowAsync<InsufficientStockException>();
        await _inventoryMovementWriteRepository.DidNotReceive().RegisterAsync(Arg.Any<Product>(), Arg.Any<int>(), Arg.Any<InventoryMovement>(), Arg.Any<CancellationToken>());
    }
    [Fact]
    public async Task Handle_WithUnknownProduct_ThrowsNotFoundException()
    {
        _productWriteRepository.GetByIdForUpdateAsync(1, Arg.Any<CancellationToken>()).Returns((Product?)null);
        var command = new RegisterInventoryMovementCommand(1, MovementType.In, 5, null);
        var action = async () => await _handler.Handle(command, CancellationToken.None);
        await action.Should().ThrowAsync<NotFoundException>();
    }
}
