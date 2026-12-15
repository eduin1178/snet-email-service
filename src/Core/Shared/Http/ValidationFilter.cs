using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Core.Shared.Http;

// Filtro de endpoint que valida el Request con su Validator de FluentValidation.
// Si falla responde 400 ValidationProblem con las claves en camelCase (coinciden con el JSON del frontend).
public static class ValidationFilter
{
    public static RouteHandlerBuilder WithValidation<TRequest>(this RouteHandlerBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder
            .AddEndpointFilter(async (context, next) =>
            {
                TRequest? request = context.Arguments.OfType<TRequest>().FirstOrDefault();
                if (request is null)
                {
                    return await next(context);
                }

                IValidator<TRequest> validator =
                    context.HttpContext.RequestServices.GetRequiredService<IValidator<TRequest>>();
                ValidationResult result =
                    await validator.ValidateAsync(request, context.HttpContext.RequestAborted);

                return result.IsValid
                    ? await next(context)
                    : TypedResults.ValidationProblem(
                        ToErrorDictionary(result),
                        title: "La solicitud tiene datos inválidos.",
                        type: "https://httpstatuses.io/400");
            })
            .ProducesValidationProblem();
    }

    internal static Dictionary<string, string[]> ToErrorDictionary(ValidationResult result) =>
        result.Errors
            .GroupBy(e => ToCamelCasePath(e.PropertyName), StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray(), StringComparer.Ordinal);

    // "Items[0].Name" → "items[0].name"
    internal static string ToCamelCasePath(string propertyName) =>
        string.Join('.', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
