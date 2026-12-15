using Core.Shared;

namespace Core.Modules.Samples;

internal static class NoteErrors
{
    public static readonly Error TitleRequired =
        Error.Validation("samples.note.title_required", "El título es obligatorio.");

    public static readonly Error TitleTooLong =
        Error.Validation("samples.note.title_too_long", $"El título admite máximo {Note.TitleMaxLength} caracteres.");

    public static readonly Error NotFound =
        Error.NotFound("samples.note.not_found", "La nota no existe.");

    public static readonly Error AlreadyProcessed =
        Error.Conflict("samples.note.already_processed", "La nota ya fue procesada.");
}
