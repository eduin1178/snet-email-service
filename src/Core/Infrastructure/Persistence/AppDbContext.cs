using Microsoft.EntityFrameworkCore;

namespace Core.Infrastructure.Persistence;

// DbContext único de la aplicación. Cada módulo aporta sus IEntityTypeConfiguration (ver skill `persistence`).
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
