using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Inventory.Web.TagHelpers;

[HtmlTargetElement("icon")]
public sealed class IconTagHelper : TagHelper
{
    private static readonly Dictionary<string, string> IconContent = new()
    {
        ["box"] = "<polyline points=\"21 8 12 3 3 8\"></polyline><polyline points=\"21 8 21 19 12 22 3 19 3 8\"></polyline><line x1=\"12\" y1=\"12\" x2=\"12\" y2=\"22\"></line><line x1=\"3\" y1=\"8\" x2=\"12\" y2=\"12\"></line><line x1=\"21\" y1=\"8\" x2=\"12\" y2=\"12\"></line>",
        ["tag"] = "<path d=\"M20.59 13.41 11 3.83A2 2 0 0 0 9.59 3H4a1 1 0 0 0-1 1v5.59a2 2 0 0 0 .59 1.41l9.58 9.59a2 2 0 0 0 2.82 0l4.6-4.6a2 2 0 0 0 0-2.82Z\"></path><circle cx=\"7.5\" cy=\"7.5\" r=\"1.2\" fill=\"currentColor\" stroke=\"none\"></circle>",
        ["alert-triangle"] = "<polygon points=\"12 2 22 20 2 20\"></polygon><line x1=\"12\" y1=\"9\" x2=\"12\" y2=\"14\"></line><circle cx=\"12\" cy=\"17.3\" r=\"0.6\" fill=\"currentColor\" stroke=\"none\"></circle>",
        ["wallet"] = "<rect x=\"2\" y=\"6\" width=\"20\" height=\"14\" rx=\"2\"></rect><path d=\"M2 10h20\"></path><circle cx=\"17\" cy=\"14\" r=\"1.3\" fill=\"currentColor\" stroke=\"none\"></circle>",
        ["list"] = "<line x1=\"8\" y1=\"6\" x2=\"21\" y2=\"6\"></line><line x1=\"8\" y1=\"12\" x2=\"21\" y2=\"12\"></line><line x1=\"8\" y1=\"18\" x2=\"21\" y2=\"18\"></line><line x1=\"3\" y1=\"6\" x2=\"3.01\" y2=\"6\"></line><line x1=\"3\" y1=\"12\" x2=\"3.01\" y2=\"12\"></line><line x1=\"3\" y1=\"18\" x2=\"3.01\" y2=\"18\"></line>",
        ["plus"] = "<line x1=\"12\" y1=\"5\" x2=\"12\" y2=\"19\"></line><line x1=\"5\" y1=\"12\" x2=\"19\" y2=\"12\"></line>",
        ["pencil"] = "<path d=\"M12 20h9\"></path><path d=\"M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4Z\"></path>",
        ["trash"] = "<polyline points=\"3 6 5 6 21 6\"></polyline><path d=\"M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6\"></path><path d=\"M10 11v6\"></path><path d=\"M14 11v6\"></path><path d=\"M9 6V4a1 1 0 0 1 1-1h4a1 1 0 0 1 1 1v2\"></path>",
        ["arrow-right"] = "<line x1=\"5\" y1=\"12\" x2=\"19\" y2=\"12\"></line><polyline points=\"12 5 19 12 12 19\"></polyline>",
        ["home"] = "<path d=\"M3 11l9-8 9 8\"></path><path d=\"M5 10v10a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1V10\"></path><path d=\"M9 21v-6h6v6\"></path>",
        ["check-circle"] = "<circle cx=\"12\" cy=\"12\" r=\"10\"></circle><polyline points=\"8 12 11 15 16 9\"></polyline>",
        ["alert-circle"] = "<circle cx=\"12\" cy=\"12\" r=\"10\"></circle><line x1=\"12\" y1=\"8\" x2=\"12\" y2=\"12\"></line><circle cx=\"12\" cy=\"16\" r=\"0.6\" fill=\"currentColor\" stroke=\"none\"></circle>",
        ["arrow-down-circle"] = "<circle cx=\"12\" cy=\"12\" r=\"10\"></circle><polyline points=\"8 12 12 16 16 12\"></polyline><line x1=\"12\" y1=\"8\" x2=\"12\" y2=\"16\"></line>",
        ["arrow-up-circle"] = "<circle cx=\"12\" cy=\"12\" r=\"10\"></circle><polyline points=\"16 12 12 8 8 12\"></polyline><line x1=\"12\" y1=\"16\" x2=\"12\" y2=\"8\"></line>",
    };
    public string Name { get; set; } = string.Empty;
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "svg";
        output.TagMode = TagMode.StartTagAndEndTag;
        var extraClass = output.Attributes["class"]?.Value?.ToString();
        output.Attributes.SetAttribute("class", string.IsNullOrWhiteSpace(extraClass) ? "icon" : $"icon {extraClass}");
        output.Attributes.SetAttribute("viewBox", "0 0 24 24");
        output.Attributes.SetAttribute("fill", "none");
        output.Attributes.SetAttribute("stroke", "currentColor");
        output.Attributes.SetAttribute("stroke-width", "2");
        output.Attributes.SetAttribute("stroke-linecap", "round");
        output.Attributes.SetAttribute("stroke-linejoin", "round");
        output.Attributes.SetAttribute("aria-hidden", "true");
        var content = IconContent.TryGetValue(Name, out var svg) ? svg : string.Empty;
        output.Content.SetHtmlContent(content);
    }
}
