using System.Text.Json.Serialization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;

namespace Core.Shared.Http;

// Convenciones HTTP de la Api: JSON camelCase con enums como texto, ProblemDetails y nombres de esquemas OpenAPI.
public static class ApiConventionsExtensions
{
    public static IServiceCollection AddApiConventions(this IServiceCollection services)
    {
        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());

            // Números estrictos: el contrato OpenAPI los publica como `integer` y no como `integer | string`.
            options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
        });

        services.AddApiProblemDetails();

        services.AddOpenApi(options => options.CreateSchemaReferenceId = typeInfo =>
            OpenApiOptions.CreateDefaultSchemaReferenceId(typeInfo) is null
                ? null
                : SchemaNames.For(typeInfo.Type));

        return services;
    }
}
