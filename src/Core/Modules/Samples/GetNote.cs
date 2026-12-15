using Core.Infrastructure.Persistence;
using Core.Shared;
using Core.Shared.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;

namespace Core.Modules.Samples;

public static class GetNote
{
    public sealed record Response(Guid Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset? ProcessedAt);

    // Lo invoca el endpoint, no Wolverine: se excluye del descubrimiento de handlers de mensajes.
    [WolverineIgnore]
    internal sealed class Handler(AppDbContext db)
    {
        public async Task<Result<Response>> Handle(Guid id, CancellationToken cancellationToken)
        {
            Response? note = await db.Set<Note>()
                .AsNoTracking()
                .Where(n => n.Id == id)
                .Select(n => new Response(n.Id, n.Title, n.CreatedAt, n.ProcessedAt))
                .FirstOrDefaultAsync(cancellationToken);

            return note is null ? NoteErrors.NotFound : note;
        }
    }

    internal static void Map(RouteGroupBuilder group) =>
        group.MapGet(
                "/notes/{id:guid}",
                async (Guid id, Handler handler, CancellationToken cancellationToken) =>
                    (await handler.Handle(id, cancellationToken)).ToHttpResult(TypedResults.Ok))
            .WithName(nameof(GetNote))
            .WithSummary("Obtiene una nota de ejemplo")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .AllowAnonymous();
}
