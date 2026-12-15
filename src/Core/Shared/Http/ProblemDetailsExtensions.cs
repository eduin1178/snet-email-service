using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Core.Shared.Http;

// Configuración común de ProblemDetails: toda respuesta de error lleva `traceId` para correlacionarla con los logs.
public static class ProblemDetailsExtensions
{
    public const string CodeKey = "code";
    public const string TraceIdKey = "traceId";

    public static IServiceCollection AddApiProblemDetails(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            context.ProblemDetails.Extensions[TraceIdKey] =
                Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
            context.ProblemDetails.Instance ??=
                $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";
        });
        services.AddExceptionHandler<ApiExceptionHandler>();

        return services;
    }
}
