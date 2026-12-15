using Core.Infrastructure;
using Core.Shared;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Core.Modules.Samples;

// TEMPORAL (F0): módulo que valida el esqueleto de punta a punta. Se elimina al cerrar F1.
internal sealed class SamplesModule : IModule
{
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SamplesOptions>()
            .BindConfiguration(SamplesOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<CreateNote.Handler>();
        services.AddScoped<GetNote.Handler>();
        services.AddScoped<ListNotes.Handler>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        // Al generar el documento OpenAPI en build se mapea siempre, para que Orval tenga el contrato.
        bool enabled = app.ServiceProvider.GetRequiredService<IOptions<SamplesOptions>>().Value.Enabled;
        if (!enabled && !BuildTimeDocument.IsGenerating)
        {
            return;
        }

        RouteGroupBuilder group = app.MapGroup("/api/v1/samples").WithTags("Samples");
        CreateNote.Map(group);
        GetNote.Map(group);
        ListNotes.Map(group);
    }
}
