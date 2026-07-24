namespace Inventory.Web.Options;

public sealed class ApiClientOptions
{
    public const string SectionName = "Api";
    public string BaseUrl { get; set; } = string.Empty;
}
