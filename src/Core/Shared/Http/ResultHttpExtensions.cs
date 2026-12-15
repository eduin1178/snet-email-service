using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Core.Shared.Http;

// Traduce Result a respuestas HTTP: éxito → el resultado tipado del endpoint; error → ProblemDetails.
// El tipo de retorno Results<TSuccess, ProblemHttpResult> conserva la metadata de OpenAPI del éxito.
public static class ResultHttpExtensions
{
    public static Results<TSuccess, ProblemHttpResult> ToHttpResult<TSuccess>(
        this Result result,
        Func<TSuccess> onSuccess)
        where TSuccess : IResult
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(onSuccess);

        return result.IsSuccess ? onSuccess() : ToProblem(result.Error);
    }

    public static Results<TSuccess, ProblemHttpResult> ToHttpResult<TValue, TSuccess>(
        this Result<TValue> result,
        Func<TValue, TSuccess> onSuccess)
        where TSuccess : IResult
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(onSuccess);

        return result.IsSuccess ? onSuccess(result.Value) : ToProblem(result.Error);
    }

    // ProblemDetails con el código estable del error en la extensión `code`. El `traceId` lo agrega
    // la personalización global de ProblemDetails (ver ProblemDetailsExtensions).
    public static ProblemHttpResult ToProblem(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        int status = StatusCodeFor(error.Type);
        var problem = new ProblemDetails
        {
            Status = status,
            Title = TitleFor(error.Type),
            Detail = error.Description,
            Type = $"https://httpstatuses.io/{status}",
        };
        problem.Extensions[ProblemDetailsExtensions.CodeKey] = error.Code;

        return TypedResults.Problem(problem);
    }

    public static int StatusCodeFor(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        _ => StatusCodes.Status500InternalServerError,
    };

    private static string TitleFor(ErrorType type) => type switch
    {
        ErrorType.Validation => "La solicitud no es válida.",
        ErrorType.NotFound => "El recurso no existe.",
        ErrorType.Conflict => "La operación entra en conflicto con el estado actual.",
        ErrorType.Forbidden => "No tienes permiso para esta operación.",
        ErrorType.Unauthorized => "Debes iniciar sesión.",
        _ => "Ocurrió un error inesperado.",
    };
}
