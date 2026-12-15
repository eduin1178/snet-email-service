using Core.Shared;

namespace Core.Modules.Samples;

// TEMPORAL (F0): entidad de ejemplo que recorre el flujo completo. Se elimina al cerrar F1.
internal sealed class Note : AuditableEntity
{
    public const int TitleMaxLength = 200;

    private Note()
    {
    }

    public string Title { get; private set; } = null!;

    // Lo marca el Worker al procesar NoteCreatedDomainEvent: prueba el viaje Api → outbox → cola → Worker.
    public DateTimeOffset? ProcessedAt { get; private set; }

    public static Result<Note> Create(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return NoteErrors.TitleRequired;
        }

        string trimmed = title.Trim();
        if (trimmed.Length > TitleMaxLength)
        {
            return NoteErrors.TitleTooLong;
        }

        var note = new Note { Title = trimmed };
        note.Raise(new NoteCreatedDomainEvent(note.Id));
        return note;
    }

    public Result MarkProcessed(DateTimeOffset now)
    {
        if (ProcessedAt is not null)
        {
            return NoteErrors.AlreadyProcessed;
        }

        ProcessedAt = now;
        return Result.Success();
    }
}
