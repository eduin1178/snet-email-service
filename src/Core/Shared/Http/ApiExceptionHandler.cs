using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Core.Shared.Http;

// Último recurso para excepciones no controladas. Nunca expone el stack trace ni el mensaje interno.
// La concurrencia optimista (xmin) se traduce a 409 porque es un conflicto esperable, no un fallo.
internal sealed partial class ApiExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ProblemDetails problem;
        if (exception is DbUpdateConcurrencyException)
        {
            LogConcurrencyConflict(logger, httpContext.Request.Path);
            problem = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "El recurso fue modificado por otra operación.",
                Detail = "Recarga los datos e intenta de nuevo.",
                Type = "https://httpstatuses.io/409",
            };
            problem.Extensions[ProblemDetailsExtensions.CodeKey] = "common.concurrency_conflict";
        }
        else
        {
            LogUnhandled(logger, exception, httpContext.Request.Path);
            problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Ocurrió un error inesperado.",
                Type = "https://httpstatuses.io/500",
            };
            problem.Extensions[ProblemDetailsExtensions.CodeKey] = "common.unexpected";
        }

        httpContext.Response.StatusCode = problem.Status.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Conflicto de concurrencia en {Path}")]
    private static partial void LogConcurrencyConflict(ILogger logger, PathString path);

    [LoggerMessage(Level = LogLevel.Error, Message = "Excepción no controlada en {Path}")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, PathString path);
}
