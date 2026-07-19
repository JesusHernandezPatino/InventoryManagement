using Inventory.Application.Abstractions;
using Inventory.Infrastructure.Auth;
using Inventory.Infrastructure.Data;
using Inventory.Infrastructure.Persistence;
using Inventory.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
        services.AddSingleton<IDbConnectionFactory>(_ => new SqlConnectionFactory(connectionString));
        services.AddScoped<IProductReadRepository, EfProductReadRepository>();
        services.AddScoped<ICategoryReadRepository, EfCategoryReadRepository>();
        services.AddScoped<IInventoryMovementReadRepository, EfInventoryMovementReadRepository>();
        services.AddScoped<IProductWriteRepository, DapperProductWriteRepository>();
        services.AddScoped<ICategoryWriteRepository, DapperCategoryWriteRepository>();
        services.AddScoped<IInventoryMovementWriteRepository, DapperInventoryMovementWriteRepository>();
        services.Configure<OAuthClientOptions>(configuration.GetSection("OAuth"));
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IClientCredentialsValidator, ClientCredentialsValidator>();

        return services;
    }
}
