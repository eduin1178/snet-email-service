using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace Core.Infrastructure.Persistence;

public static class PersistenceExtensions
{
    // Nombre de la base de datos declarada en el AppHost (postgres.AddDatabase("appdb")).
    public const string DatabaseName = "appdb";

    // Registra AppDbContext con la integración de Aspire para PostgreSQL y nombres snake_case.
    public static IHostApplicationBuilder AddPersistence(this IHostApplicationBuilder builder)
    {
        builder.AddNpgsqlDbContext<AppDbContext>(
            DatabaseName,
            configureDbContextOptions: options => options.UseSnakeCaseNamingConvention());

        return builder;
    }
}
