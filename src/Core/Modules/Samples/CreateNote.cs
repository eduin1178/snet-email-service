using Core.Infrastructure.Persistence;
using Core.Shared;
using Core.Shared.Http;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine.Attributes;
using Wolverine.EntityFrameworkCore;

namespace Core.Modules.Samples;

public static class CreateNote
{
    public sealed record Request(string Title);

    public sealed record Response(Guid Id, string Title, DateTimeOffset CreatedAt);

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("El título es obligatorio.")
                .MaximumLength(Note.TitleMaxLength)
                .WithMessage($"El título admite máximo {Note.TitleMaxLength} caracteres.");
        }
    }

    // Guarda con el outbox de Wolverine: la nota y NoteCreatedDomainEvent se persisten en la misma transacción.
    // Lo invoca el endpoint, no Wolverine: se excluye del descubrimiento de handlers de mensajes.
    [WolverineIgnore]
    internal sealed class Handler(IDbContextOutbox<AppDbContext> outbox)
    {
        public async Task<Result<Response>> Handle(Request request, CancellationToken cancellationToken)
        {
            Result<Note> created = Note.Create(request.Title);
            if (created.IsFailure)
            {
                return created.Error;
            }

            Note note = created.Value;
            outbox.DbContext.Set<Note>().Add(note);
            await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);

            return new Response(note.Id, note.Title, note.CreatedAt);
        }
    }

    internal static void Map(RouteGroupBuilder group) =>
        group.MapPost(
                "/notes",
                async (Request request, Handler handler, CancellationToken cancellationToken) =>
                    (await handler.Handle(request, cancellationToken))
                    .ToHttpResult(response => TypedResults.Created($"/api/v1/samples/notes/{response.Id}", response)))
            .WithName(nameof(CreateNote))
            .WithSummary("Crea una nota de ejemplo")
            .WithValidation<Request>()
            .AllowAnonymous();
}
