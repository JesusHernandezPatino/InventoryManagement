using System.Reflection;
using Microsoft.OpenApi.Models;

namespace Inventory.Api.Extensions;

public static class SwaggerExtensions
{
    public static IServiceCollection AddSwaggerWithOAuth2(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Inventory Management API", Version = "v1" });
            options.AddSecurityDefinition("OAuth2", BuildSecurityScheme());
            options.AddSecurityRequirement(BuildSecurityRequirement());
            options.IncludeXmlComments(BuildXmlDocumentationPath());
        });

        return services;
    }
    private static OpenApiSecurityScheme BuildSecurityScheme()
    {
        return new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.OAuth2,
            Flows = new OpenApiOAuthFlows
            {
                ClientCredentials = new OpenApiOAuthFlow
                {
                    TokenUrl = new Uri("/connect/token", UriKind.Relative)
                }
            }
        };
    }
    private static OpenApiSecurityRequirement BuildSecurityRequirement()
    {
        var scheme = new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "OAuth2" } };

        return new OpenApiSecurityRequirement { { scheme, Array.Empty<string>() } };
    }
    private static string BuildXmlDocumentationPath()
    {
        var xmlFileName = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";

        return Path.Combine(AppContext.BaseDirectory, xmlFileName);
    }
}
