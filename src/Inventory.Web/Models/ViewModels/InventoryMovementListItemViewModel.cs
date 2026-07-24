using Inventory.Web.Models.Api;

namespace Inventory.Web.Models.ViewModels;

public sealed class InventoryMovementListItemViewModel
{
    public int Id { get; set; }
    public MovementType MovementType { get; set; }
    public int Quantity { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}
