using Core.Infrastructure.Persistence;
using Core.Shared.Http;
using Core.Shared.Pagination;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Wolverine.Attributes;

namespace Core.Modules.Samples;

public static class ListNotes
{
    // Página por cursor: `cursor` es el Id de la última nota recibida; las más recientes primero.
    public sealed record Request(
        [FromQuery(Name = "cursor")] Guid? Cursor,
        [FromQuery(Name = "pageSize")] int? PageSize);

    public sealed record Item(Guid Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset? ProcessedAt);

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.PageSize)
                .InclusiveBetween(1, CursorPageRequest.MaxPageSize)
                .When(x => x.PageSize is not null)
                .WithMessage($"El tamaño de página debe estar entre 1 y {CursorPageRequest.MaxPageSize}.");
        }
    }

    // Lo invoca el endpoint, no Wolverine: se excluye del descubrimiento de handlers de mensajes.
    [WolverineIgnore]
    internal sealed class Handler(AppDbContext db)
    {
        public Task<CursorPage<Item>> Handle(Request request, CancellationToken cancellationToken)
        {
            var page = new CursorPageRequest(request.Cursor, request.PageSize);

            return db.Set<Note>()
                .AsNoTracking()
                .Where(n => page.Cursor == null || n.Id < page.Cursor)
                .OrderByDescending(n => n.Id)
                .Select(n => new Item(n.Id, n.Title, n.CreatedAt, n.ProcessedAt))
                .ToCursorPageAsync(page, item => item.Id, cancellationToken);
        }
    }

    internal static void Map(RouteGroupBuilder group) =>
        group.MapGet(
                "/notes",
                async Task<Ok<CursorPage<Item>>> ([AsParameters] Request request, Handler handler, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await handler.Handle(request, cancellationToken)))
            .WithName(nameof(ListNotes))
            .WithSummary("Lista las notas de ejemplo, de la más reciente a la más antigua")
            .WithValidation<Request>()
            .AllowAnonymous();
}
