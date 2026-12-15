using FluentValidation;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Core.Shared;

// Registro explícito de módulos desde los hosts (sin escaneo de assemblies).
public static class ModuleExtensions
{
    public static IHostApplicationBuilder AddModules(this IHostApplicationBuilder builder, params IModule[] modules)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddSingleton(new ModuleRegistry(modules));
        builder.Services.AddValidatorsFromAssembly(typeof(IModule).Assembly, includeInternalTypes: true);

        foreach (IModule module in modules)
        {
            module.AddServices(builder.Services, builder.Configuration);
        }

        return builder;
    }

    public static IEndpointRouteBuilder MapModules(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        ModuleRegistry registry = app.ServiceProvider.GetRequiredService<ModuleRegistry>();
        foreach (IModule module in registry.Modules)
        {
            module.MapEndpoints(app);
        }

        return app;
    }

    private sealed record ModuleRegistry(IReadOnlyList<IModule> Modules);
}
