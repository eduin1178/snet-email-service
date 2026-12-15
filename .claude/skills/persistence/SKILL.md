---
name: persistence
description: Acceso a datos con EF Core y PostgreSQL (AppDbContext único, configuraciones por módulo, snake_case, xmin, filtros, proyecciones y paginación). Úsala al mapear entidades o escribir consultas.
---

# Persistencia (EF Core + PostgreSQL)

## Cuándo usarla
- Mapear una entidad nueva o cambiar su esquema.
- Escribir consultas, paginación o actualizaciones masivas.

## Reglas
1. Un solo `AppDbContext` (`Core.Infrastructure.Persistence`). Aplica todas las configuraciones con `ApplyConfigurationsFromAssembly`.
2. Cada entidad tiene `internal sealed class <Entity>Configuration : IEntityTypeConfiguration<Entity>` en su módulo.
3. Nombres en snake_case automáticos (`UseSnakeCaseNamingConvention`). No escribas `ToTable`/`HasColumnName` salvo excepción justificada.
4. Concurrencia optimista con `xmin`: `AppDbContext` la aplica **por convención** a toda entidad que hereda de `Entity` (no la declares en la configuración). Un conflicto lanza `DbUpdateConcurrencyException`, que el manejador global traduce a 409.
5. Strings con `HasMaxLength` usando la constante de la entidad. Los enums se guardan como texto por convención global (`ConfigureConventions`).
6. Colecciones privadas: `builder.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field)`.
7. `ITenantOwned` → filtro global por tenant e índice que empiece por `tenant_id` (ver `multitenancy`).
8. Fechas `DateTimeOffset` (timestamptz) en UTC.
9. Lecturas: `AsNoTracking()` + `.Select(...)` a DTO. Nunca `Include` para leer.
10. Paginación: keyset (`CursorPage<T>`) en listas grandes ordenando por `Id` (v7 es ordenable); offset (`PagedList<T>`) solo en listas pequeñas.
11. Actualizaciones/borrados masivos con `ExecuteUpdateAsync`/`ExecuteDeleteAsync` (no disparan interceptores: audita manualmente con `IAuditLog`).
12. SQL manual solo parametrizado: `FromSql($"...")` / `SqlQuery<T>($"...")` con interpolación segura.
13. `AppDbContext` se registra **sin pool** (`AddDbContext` + `EnrichNpgsqlDbContext`) para poder usar interceptores con servicios del scope, y **sin reintentos** de EF Core: Wolverine abre transacciones explícitas (outbox) y los reintentos los gobiernan sus políticas de error.
14. Las tablas de Wolverine (`wolverine.*`) se mapean en el modelo (`MapWolverineEnvelopeStorage`) pero están excluidas de las migraciones; las provisiona el MigrationService.

## Ejemplo
```csharp
internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).HasMaxLength(Project.NameMaxLength).IsRequired();
        // Status (enum) como texto y xmin: por convención en AppDbContext.
        builder.HasIndex(p => new { p.TenantId, p.Name }).IsUnique();
    }
}

// Consulta con keyset
var items = await db.Set<Project>().AsNoTracking()
    .Where(p => cursor == null || p.Id < cursor)
    .OrderByDescending(p => p.Id)
    .Take(pageSize + 1)
    .Select(p => new ProjectItem(p.Id, p.Name, p.Status.ToString()))
    .ToListAsync(ct);
```

## Prohibido
- Repositorios genéricos o `IUnitOfWork` sobre EF Core.
- Un DbContext por módulo.
- `FromSqlRaw`/`ExecuteSqlRaw` con concatenación o interpolación de strings.
- `IgnoreQueryFilters()` sin justificación de SuperAdmin y auditoría.
- Lazy loading.
- Cargar entidades completas para devolver listados.

## Verificación
- Migración generada y revisada (ver `migrations`).
- Test de aislamiento de tenant para cada entidad `ITenantOwned`.
