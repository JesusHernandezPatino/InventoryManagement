using Inventory.Api.Contracts.InventoryMovements;
using Inventory.Application.Common;
using Inventory.Application.InventoryMovements.Commands.RegisterInventoryMovement;
using Inventory.Application.InventoryMovements.Dtos;
using Inventory.Application.InventoryMovements.Queries.GetInventoryMovementsByProduct;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

[ApiController]
[Route("api/products/{productId:int}/movements")]
[Authorize]
public sealed class InventoryMovementsController : ControllerBase
{
    private readonly IMediator _mediator;
    public InventoryMovementsController(IMediator mediator)
    {
        _mediator = mediator;
    }
    /// <summary>Lists inventory movements for a product, newest first.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<InventoryMovementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<InventoryMovementDto>>> GetMovements(int productId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await _mediator.Send(new GetInventoryMovementsByProductQuery(productId, page, pageSize));

        return Ok(result);
    }
    /// <summary>Registers a stock movement (In/Out). This is the only way a product's stock changes.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(InventoryMovementDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryMovementDto>> RegisterMovement(int productId, [FromBody] RegisterInventoryMovementRequest request)
    {
        var command = new RegisterInventoryMovementCommand(productId, request.MovementType, request.Quantity, request.Reason);
        var result = await _mediator.Send(command);

        return CreatedAtAction(nameof(GetMovements), new { productId }, result);
    }
}
