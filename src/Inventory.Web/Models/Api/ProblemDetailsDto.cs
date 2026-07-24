namespace Inventory.Web.Models.Api;

public sealed record ProblemDetailsDto(string? Title, int? Status, string? Detail);
