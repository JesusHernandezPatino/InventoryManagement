using System.Globalization;
using Inventory.Web.Options;
using Inventory.Web.Services;
using Microsoft.AspNetCore.Localization;
var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddKeyPerFile("/run/secrets", optional: true);
builder.Services.AddControllersWithViews().AddMvcOptions(options =>
{
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(fieldName => $"El campo \"{fieldName}\" debe ser un número.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((value, fieldName) => $"El valor \"{value}\" no es válido para \"{fieldName}\".");
    options.ModelBindingMessageProvider.SetValueIsInvalidAccessor(value => $"El valor \"{value}\" no es válido.");
    options.ModelBindingMessageProvider.SetMissingBindRequiredValueAccessor(fieldName => $"El campo \"{fieldName}\" es obligatorio.");
});
builder.Services.AddMemoryCache();
builder.Services.Configure<ApiClientOptions>(builder.Configuration.GetSection(ApiClientOptions.SectionName));
builder.Services.Configure<OAuthClientOptions>(builder.Configuration.GetSection(OAuthClientOptions.SectionName));
var apiBaseUrl = builder.Configuration[$"{ApiClientOptions.SectionName}:BaseUrl"]
    ?? throw new InvalidOperationException("Api:BaseUrl must be configured.");
builder.Services.AddHttpClient<IApiTokenProvider, ApiTokenProvider>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});
builder.Services.AddTransient<BearerTokenHandler>();
builder.Services.AddHttpClient<IInventoryApiClient, InventoryApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
}).AddHttpMessageHandler<BearerTokenHandler>();
var app = builder.Build();
var spanishCulture = new CultureInfo("es-MX");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(spanishCulture),
    SupportedCultures = [spanishCulture],
    SupportedUICultures = [spanishCulture],
});
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
public partial class Program
{
}
