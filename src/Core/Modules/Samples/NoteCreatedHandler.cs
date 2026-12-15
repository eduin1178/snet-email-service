using Core.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Core.Modules.Samples;

// Corre en el Worker. Idempotente: si la nota no existe o ya fue procesada, no hace nada.
// Wolverine guarda los cambios al terminar (AutoApplyTransactions) y solo descubre handlers públicos.
public static class NoteCreatedHandler
{
    public static async Task Handle(
        NoteCreatedDomainEvent domainEvent,
        AppDbContext db,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(clock);

        Note? note = await db.Set<Note>().FirstOrDefaultAsync(n => n.Id == domainEvent.NoteId, cancellationToken);
        if (note is null || note.ProcessedAt is not null)
        {
            return;
        }

        note.MarkProcessed(clock.GetUtcNow());
    }
}
