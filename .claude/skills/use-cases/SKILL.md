---
name: use-cases
description: Anatomía de un caso de uso (vertical slice en un archivo: Request, Response, Validator, Handler, Map) y el Result pattern. Úsala al crear o modificar cualquier comando o consulta del backend.
---

# Casos de uso (slices)

## Cuándo usarla
- Agregar una operación nueva (comando o consulta) a un módulo.
- Modificar el flujo de un handler o su manejo de errores.

## Reglas
1. Un archivo `Modules/<M>/<Verbo><Sustantivo>.cs` con `public static class <UseCase>` que contiene: `Request`, `Response`, `Validator`, `Handler`, `Map`.
2. `Request`/`Response` son `sealed record` públicos (los consume OpenAPI/Orval). Nunca exponer entidades.
3. `Handler` es `internal sealed class` con constructor primario; se registra `AddScoped` en el módulo.
4. `Handle(Request, CancellationToken)` devuelve `Task<Result<Response>>` o `Task<Result>`.
5. Errores de negocio = `Result` con `Error` (de `<Entity>Errors`). Excepciones solo para lo inesperado.
6. Reglas de negocio en la entidad (`domain-entities`); el handler orquesta: cargar → invocar entidad → guardar → auditar.
7. Consultas: proyectar con `.Select(...)` a `Response`, `AsNoTracking()`; nunca cargar entidades para leer.
8. Un solo `SaveChangesAsync` por handler (outbox y auditoría van en la misma transacción).
9. Efectos secundarios vía eventos de dominio, no llamando otros handlers (`domain-events`).
10. Datos de otro módulo solo vía `I<Module>Api` de su `Contracts`.
11. Propaga `CancellationToken` a toda llamada async. Hora con `TimeProvider`.

## Ejemplo
```csharp
public static class ArchiveProject
{
    public sealed record Request(Guid Id);

    internal sealed class Handler(AppDbContext db, IAuditLog audit, TimeProvider clock)
    {
        public async Task<Result> Handle(Request request, CancellationToken ct)
        {
            var project = await db.Set<Project>().FirstOrDefaultAsync(p => p.Id == request.Id, ct);
            if (project is null) return ProjectErrors.NotFound;

            var result = project.Archive(clock.GetUtcNow());
            if (result.IsFailure) return result;

            audit.RecordBusiness("projects.project.archived", nameof(Project), project.Id);
            await db.SaveChangesAsync(ct);
            return Result.Success();
        }
    }

    internal static void Map(RouteGroupBuilder group) => /* ver skill endpoints */;
}
```

## Prohibido
- Un handler que llama a otro handler.
- `throw` para validación, no encontrado o conflictos.
- Repositorios genéricos o servicios "Manager"; usa `AppDbContext` directamente.
- Varios `SaveChangesAsync` en un handler.
- `DateTime.Now`/`UtcNow`.

## Verificación
- Unit tests de las reglas en la entidad; integración del endpoint (ver `backend-integration-tests`).
