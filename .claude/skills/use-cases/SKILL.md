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
3. `Handler` es `internal sealed class` con constructor primario y `[WolverineIgnore]` (lo invoca el endpoint, no Wolverine; sin el atributo el analizador WOLV0001 de Wolverine lo marca). Se registra `AddScoped` en el módulo.
4. `Handle(Request, CancellationToken)` devuelve `Task<Result<Response>>` o `Task<Result>`.
5. Errores de negocio = `Result` con `Error` (de `<Entity>Errors`). Excepciones solo para lo inesperado.
6. Reglas de negocio en la entidad (`domain-entities`); el handler orquesta: cargar → invocar entidad → guardar → auditar.
7. Consultas: proyectar con `.Select(...)` a `Response`, `AsNoTracking()`; nunca cargar entidades para leer.
8. Los comandos guardan **una sola vez** con `IDbContextOutbox<AppDbContext>.SaveChangesAndFlushMessagesAsync(ct)`: cambios, auditoría y outbox en una transacción, y publica los eventos de dominio levantados con `Raise(...)`. Con `db.SaveChangesAsync` los eventos de dominio **no se publican** fuera de un handler de Wolverine. Las consultas usan `AppDbContext` directamente.
9. Efectos secundarios vía eventos de dominio, no llamando otros handlers (`domain-events`).
10. Datos de otro módulo solo vía `I<Module>Api` de su `Contracts`.
11. Propaga `CancellationToken` a toda llamada async. Hora con `TimeProvider`.

## Ejemplo
```csharp
public static class ArchiveProject
{
    public sealed record Request(Guid Id);

    [WolverineIgnore]
    internal sealed class Handler(IDbContextOutbox<AppDbContext> outbox, IAuditLog audit, TimeProvider clock)
    {
        public async Task<Result> Handle(Request request, CancellationToken ct)
        {
            var project = await outbox.DbContext.Set<Project>().FirstOrDefaultAsync(p => p.Id == request.Id, ct);
            if (project is null) return ProjectErrors.NotFound;

            var result = project.Archive(clock.GetUtcNow());
            if (result.IsFailure) return result;

            audit.RecordBusiness("projects.project.archived", nameof(Project), project.Id);
            await outbox.SaveChangesAndFlushMessagesAsync(ct); // cambios + auditoría + outbox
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
- Guardar un comando con `db.SaveChangesAsync` (los eventos de dominio no se publicarían) o guardar más de una vez.
- `DateTime.Now`/`UtcNow`.

## Verificación
- Unit tests de las reglas en la entidad; integración del endpoint (ver `backend-integration-tests`).
