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
4. Concurrencia optimista con `xmin` en toda entidad modificable (`builder.Property<uint>("xmin").IsRowVersion()` o equivalente de Npgsql). Conflicto → `Error` Conflict (409).
5. Strings con `HasMaxLength` usando la constante de la entidad. Enums como string (`HasConversion<string>()`).
6. Colecciones privadas: `builder.Navigation(x => x.Items).UsePropertyAccessMode(PropertyAccessMode.Field)`.
7. `ITenantOwned` → filtro global por tenant e índice que empiece por `tenant_id` (ver `multitenancy`).
8. Fechas `DateTimeOffset` (timestamptz) en UTC.
9. Lecturas: `AsNoTracking()` + `.Select(...)` a DTO. Nunca `Include` para leer.
10. Paginación: keyset (`CursorPage<T>`) en listas grandes ordenando por `Id` (v7 es ordenable); offset (`PagedList<T>`) solo en listas pequeñas.
11. Actualizaciones/borrados masivos con `ExecuteUpdateAsync`/`ExecuteDeleteAsync` (no disparan interceptores: audita manualmente con `IAuditLog`).
12. SQL manual solo parametrizado: `FromSql($"...")` / `SqlQuery<T>($"...")` con interpolación segura.

## Ejemplo
```csharp
internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).HasMaxLength(Project.NameMaxLength).IsRequired();
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property<uint>("xmin").IsRowVersion();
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
