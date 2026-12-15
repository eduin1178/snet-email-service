using Core.Shared;
using Microsoft.EntityFrameworkCore;
using Wolverine.EntityFrameworkCore;

namespace Core.Infrastructure.Persistence;

// DbContext único de la aplicación. Cada módulo aporta sus IEntityTypeConfiguration (ver skill `persistence`).
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Esquema de las tablas de Wolverine (inbox, outbox, nodos). Lo provisiona Wolverine, no las migraciones de EF.
    public const string WolverineSchema = "wolverine";

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Los enums se guardan como texto: legibles en la BD y estables ante reordenamientos.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(50);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        ApplyEntityConventions(modelBuilder);

        // Mapea inbox/outbox de Wolverine para que los mensajes se guarden en la misma transacción que los cambios.
        modelBuilder.MapWolverineEnvelopeStorage(WolverineSchema);
        ExcludeWolverineTablesFromMigrations(modelBuilder);
    }

    // Convenciones de toda entidad que hereda de Entity: concurrencia optimista con la columna de sistema
    // `xmin` de PostgreSQL y eventos de dominio fuera del modelo.
    private static void ApplyEntityConventions(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(t => typeof(Entity).IsAssignableFrom(t.ClrType) && t.BaseType is null))
        {
            var entity = modelBuilder.Entity(entityType.ClrType);
            entity.Ignore(nameof(Entity.DomainEvents));
            entity.Property<uint>("xmin").IsRowVersion();
        }
    }

    private static void ExcludeWolverineTablesFromMigrations(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(t => t.GetSchema() == WolverineSchema))
        {
            entityType.SetIsTableExcludedFromMigrations(true);
        }
    }
}
