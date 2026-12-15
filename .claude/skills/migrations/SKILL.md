---
name: migrations
description: Migraciones de EF Core, MigrationService y tablas particionadas por mes con retención. Úsala al cambiar el esquema de la BD o crear tablas de alto volumen.
---

# Migraciones y particiones

## Cuándo usarla
- Cualquier cambio en entidades o configuraciones EF Core.
- Crear una tabla de alto volumen (logs, eventos, historial).

## Reglas
1. Crear migración:
   `dotnet ef migrations add <Name> --project src/Core --startup-project src/MigrationService --output-dir Infrastructure/Persistence/Migrations`
2. Nombre en PascalCase descriptivo: `AddProjectArchivedAt`, no `Update1`.
3. Revisa siempre el archivo generado antes de seguir: renombres detectados como drop+add, pérdida de datos, índices.
4. Las migraciones las aplica **solo** `MigrationService` (Aspire lo ejecuta antes de Api/Worker con `WaitForCompletion`; en el compose, `service_completed_successfully`). Su lógica vive en Core (`DatabaseMigrator`): migra (crea la base si no existe) y después provisiona el almacenamiento de Wolverine, antes de que arranque el runtime de Wolverine.
4b. Los archivos de `Infrastructure/Persistence/Migrations` son código generado (`generated_code = true` en `.editorconfig`): no se editan a mano salvo `migrationBuilder.Sql(...)` justificado.
5. Migraciones compatibles hacia atrás (expand/contract): agregar columna nullable → desplegar → backfill → hacer requerida en otra migración.
6. Nunca edites una migración ya aplicada en otro entorno; crea una nueva.
7. **Tablas de alto volumen**: particionadas por rango mensual sobre la columna de fecha. EF Core no crea particiones: créalas con `migrationBuilder.Sql(...)` en la migración (tabla padre `PARTITION BY RANGE`), y la PK debe incluir la columna de partición.
8. Un job recurrente de Wolverine crea las particiones de los próximos meses y elimina (`DROP`) las que superan la retención configurada (Options), conservando antes los agregados que se necesiten.
9. Datos semilla de referencia (roles, permisos) en `MigrationService` de forma idempotente, no en `HasData` si cambian por entorno.

## Ejemplo
```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.Sql("""
        CREATE TABLE activity_log (
            id uuid NOT NULL,
            tenant_id uuid NOT NULL,
            occurred_at timestamptz NOT NULL,
            payload jsonb NOT NULL,
            PRIMARY KEY (id, occurred_at)
        ) PARTITION BY RANGE (occurred_at);
        CREATE INDEX ix_activity_log_tenant_occurred ON activity_log (tenant_id, occurred_at DESC);
        """);
}
```
```csharp
// Registro del job (configuración de Wolverine)
opts.Schedules.ScheduleRecurring<MaintainPartitions>("0 3 * * *");
```

## Prohibido
- `Database.Migrate()`/`EnsureCreated()` en Api o Worker.
- Borrar datos en una migración sin respaldo/plan explícito.
- `DELETE` masivo para retención en tablas particionadas (usa `DROP` de partición).
- Migraciones generadas sin revisar.

## Verificación
- `dotnet build` y tests de integración en verde (aplican migraciones en Testcontainers).
- La migración tiene `Down` coherente o se documenta que es irreversible.
