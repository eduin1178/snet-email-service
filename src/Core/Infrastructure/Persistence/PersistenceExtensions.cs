using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Core.Infrastructure.Persistence;

public static class PersistenceExtensions
{
    // Nombre de la base de datos declarada en el AppHost (postgres.AddDatabase("appdb")).
    public const string DatabaseName = "appdb";

    // Registra AppDbContext (sin pool, para poder usar interceptores con servicios del scope en F1),
    // nombres snake_case y la instrumentación de Aspire (health check, trazas, métricas).
    public static IHostApplicationBuilder AddPersistence(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<AuditableInterceptor>();

        string? connectionString = builder.Configuration.GetConnectionString(DatabaseName);
        builder.Services.AddDbContext<AppDbContext>((services, options) => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(services.GetRequiredService<AuditableInterceptor>()));

        // Sin reintentos de EF Core: Wolverine abre transacciones explícitas (outbox), incompatibles con la
        // estrategia de reintentos, y los reintentos de mensajes los gobiernan sus políticas de error.
        builder.EnrichNpgsqlDbContext<AppDbContext>(settings => settings.DisableRetry = true);

        return builder;
    }

    // MigrationService: aplica las migraciones y provisiona la mensajería al arrancar, y luego detiene el host.
    // Debe registrarse antes de AddMessaging para que corra antes de que el runtime de Wolverine arranque.
    public static IHostApplicationBuilder AddDatabaseMigration(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddHostedService<DatabaseMigrator>();

        return builder;
    }
}
