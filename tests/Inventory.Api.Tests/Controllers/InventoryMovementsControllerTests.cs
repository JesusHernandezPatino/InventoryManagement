using FluentAssertions;
using Inventory.Api.Contracts.InventoryMovements;
using Inventory.Api.Controllers;
using Inventory.Application.Common;
using Inventory.Application.InventoryMovements.Commands.RegisterInventoryMovement;
using Inventory.Application.InventoryMovements.Dtos;
using Inventory.Application.InventoryMovements.Queries.GetInventoryMovementsByProduct;
using Inventory.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Inventory.Api.Tests.Controllers;

public sealed class InventoryMovementsControllerTests
{
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly InventoryMovementsController _sut;
    public InventoryMovementsControllerTests()
    {
        _sut = new InventoryMovementsController(_mediator);
    }
    private static InventoryMovementDto SampleMovement(int productId = 1) =>
        new(1, productId, MovementType.In, 5, "Restock", DateTime.UtcNow);
    [Fact]
    public async Task GetMovements_ReturnsOkWithPagedResult()
    {
        var paged = new PagedResult<InventoryMovementDto>([SampleMovement()], 1, 1, 20);
        _mediator.Send(Arg.Any<GetInventoryMovementsByProductQuery>()).Returns(paged);
        var result = await _sut.GetMovements(1);
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeSameAs(paged);
    }
    [Fact]
    public async Task RegisterMovement_ReturnsCreatedAtActionWithMovement()
    {
        var movement = SampleMovement();
        _mediator.Send(Arg.Any<RegisterInventoryMovementCommand>()).Returns(movement);
        var request = new RegisterInventoryMovementRequest(MovementType.In, 5, "Restock");
        var result = await _sut.RegisterMovement(1, request);
        var created = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        created.ActionName.Should().Be(nameof(InventoryMovementsController.GetMovements));
        created.Value.Should().BeSameAs(movement);
    }
}
