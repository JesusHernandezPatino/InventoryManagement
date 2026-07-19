using Inventory.Application.InventoryMovements.Dtos;
using Inventory.Domain.Enums;
using MediatR;

namespace Inventory.Application.InventoryMovements.Commands.RegisterInventoryMovement;

public sealed record RegisterInventoryMovementCommand(int ProductId, MovementType MovementType, int Quantity, string? Reason) : IRequest<InventoryMovementDto>;
