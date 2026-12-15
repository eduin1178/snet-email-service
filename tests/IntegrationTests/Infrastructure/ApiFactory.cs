using Core.Infrastructure.Messaging;
using Core.Infrastructure.Persistence;
using JasperFx.Resources;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Respawn;
using Testcontainers.PostgreSql;
using Wolverine;
using Wolverine.Postgresql;

namespace IntegrationTests.Infrastructure;

// Api real contra PostgreSQL en Testcontainers (misma versión que el AppHost). Wolverine corre en modo solo y
// además escucha la cola `worker`, para que los tests vean el viaje completo Api → outbox → cola → handler.
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18.6")
        .WithDatabase(PersistenceExtensions.DatabaseName)
        .Build();

    private Respawner? _respawner;

    // Reloj controlado por los tests. Solo avanza (FakeTimeProvider no permite retroceder).
    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));

    public string ConnectionString => _postgres.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        // La Api lee la cadena al construirse (Program.cs), antes de que apliquen los overrides del factory.
        Environment.SetEnvironmentVariable($"ConnectionStrings__{PersistenceExtensions.DatabaseName}", ConnectionString);
        Environment.SetEnvironmentVariable("Samples__Enabled", "true");

        await using (var db = CreateDbContext())
        {
            await db.Database.MigrateAsync();
        }

        // Arranca el host (provisiona Wolverine) y prepara la limpieza entre tests.
        _ = Services;

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = ["public"],
            TablesToIgnore = ["__EFMigrationsHistory"],
        });
    }

    public async Task ResetStateAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await _respawner!.ResetAsync(connection);
    }

    // Contexto nuevo e independiente de la petición, para verificar efectos en la base.
    public AppDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString)
            .UseSnakeCaseNamingConvention()
            .Options);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);

            // En producción lo provisiona el MigrationService; aquí lo hace el propio host al arrancar.
            services.AddResourceSetupOnStartup();
            services.RunWolverineInSoloMode();
            services.ConfigureWolverine(opts => opts.ListenToPostgresqlQueue(MessagingExtensions.WorkerQueue));
        });
    }
}
