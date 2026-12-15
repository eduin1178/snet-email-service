---
name: domain-entities
description: Diseño de entidades ricas (Entity, Guid v7, setters privados, factory Create, invariantes con Result, errores por entidad). Úsala al crear o modificar una entidad del dominio.
---

# Entidades ricas

## Cuándo usarla
- Crear una entidad nueva o agregar comportamiento a una existente.
- Decidir dónde vive una regla de negocio.

## Reglas
1. Heredan de `Entity` (Id `Guid` v7 asignado en `Create`). Son `internal sealed class` dentro del módulo.
2. Propiedades con `private set`. Colecciones expuestas como `IReadOnlyCollection<T>` sobre un campo privado.
3. Constructor privado sin parámetros para EF Core + factory `static Result<T> Create(...)` que valida invariantes.
4. Cambios de estado solo mediante métodos con verbo de negocio (`Archive`, `Rename`) que devuelven `Result`.
5. Las invariantes (estado válido, transiciones) viven aquí, no en el handler.
6. Errores en `internal static class <Entity>Errors` con `Error` de código estable: `"projects.project.not_found"`.
7. Implementa `ITenantOwned` si pertenece a un tenant. Si requiere auditoría de cambios hereda de `AuditableEntity` (implementa `IAuditable`; el interceptor llena las fechas y el autor).
8. Cambios relevantes levantan un evento de dominio con `Raise(...)` (ver `domain-events`).
9. La hora entra como parámetro (`DateTimeOffset now`), nunca se lee dentro de la entidad.
10. Constantes de longitud públicas (`NameMaxLength`) reutilizadas por validador y configuración EF.

## Ejemplo
```csharp
internal sealed class Project : AuditableEntity, ITenantOwned
{
    public const int NameMaxLength = 200;
    private Project() { }

    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = null!;
    public ProjectStatus Status { get; private set; }
    public DateTimeOffset? ArchivedAt { get; private set; }
    // IAuditable: CreatedAt, CreatedBy, UpdatedAt, UpdatedBy (los llena el interceptor)

    public static Result<Project> Create(Guid tenantId, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return ProjectErrors.NameRequired;
        return new Project { Id = Guid.CreateVersion7(), TenantId = tenantId, Name = name.Trim(), Status = ProjectStatus.Active };
    }

    public Result Archive(DateTimeOffset now)
    {
        if (Status == ProjectStatus.Archived) return ProjectErrors.AlreadyArchived;
        Status = ProjectStatus.Archived;
        ArchivedAt = now;
        Raise(new ProjectArchivedDomainEvent(Id));
        return Result.Success();
    }
}
```

## Prohibido
- Setters públicos o entidades anémicas con lógica en el handler.
- `Guid.NewGuid()` o IDs autoincrementales.
- Lanzar excepciones para reglas de negocio.
- Referenciar entidades de otro módulo (usa su Id).
- Inyectar servicios en entidades.

## Verificación
- Unit tests de cada método de comportamiento: caso válido y cada error (ver `backend-unit-tests`).
