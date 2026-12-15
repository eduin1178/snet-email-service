using System.Reflection;

namespace Core.Infrastructure;

// Detecta la generación del documento OpenAPI en build (Microsoft.Extensions.ApiDescription.Server):
// el host se construye en el proceso GetDocument.Insider, sin arrancar y sin las cadenas que inyecta Aspire.
internal static class BuildTimeDocument
{
    public static bool IsGenerating { get; } =
        string.Equals(Assembly.GetEntryAssembly()?.GetName().Name, "GetDocument.Insider", StringComparison.Ordinal);
}
