namespace Inventory.Web.Options;

public sealed class OAuthClientOptions
{
    public const string SectionName = "OAuth";
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
}
