namespace Inventory.Web.Models.Api;

public sealed record UpdateProductPayload(string Name, decimal Price, int CategoryId);
