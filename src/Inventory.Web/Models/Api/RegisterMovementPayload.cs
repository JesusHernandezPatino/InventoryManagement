namespace Inventory.Web.Models.Api;

public sealed record RegisterMovementPayload(MovementType MovementType, int Quantity, string? Reason);
