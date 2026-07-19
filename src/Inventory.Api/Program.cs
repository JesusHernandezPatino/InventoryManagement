using Inventory.Api.Extensions;
using Inventory.Api.Middleware;
using Inventory.Application;
using Inventory.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddSwaggerWithOAuth2();
var app = builder.Build();
await app.ApplyPendingMigrationsAsync();
app.UseExceptionHandling();
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.OAuthClientId(builder.Configuration["OAuth:ClientId"]);
    options.OAuthClientSecret(builder.Configuration["OAuth:ClientSecret"]);
});
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program
{
}
