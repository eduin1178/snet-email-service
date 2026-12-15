using Microsoft.EntityFrameworkCore;

namespace Core.Shared.Pagination;

// Parámetros de una página por cursor (keyset). El cursor es el Id (Guid v7) del último elemento recibido.
public sealed record CursorPageRequest(Guid? Cursor = null, int? PageSize = null)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public int Size => Math.Clamp(PageSize ?? DefaultPageSize, 1, MaxPageSize);
}

// Página de resultados por cursor. NextCursor es null cuando no hay más elementos.
public sealed record CursorPage<T>(IReadOnlyList<T> Items, Guid? NextCursor);

public static class CursorPageExtensions
{
    // La consulta debe venir filtrada por el cursor y ordenada por Id descendente.
    // Pide un elemento extra para saber si hay otra página sin hacer un COUNT.
    public static async Task<CursorPage<T>> ToCursorPageAsync<T>(
        this IQueryable<T> query,
        CursorPageRequest page,
        Func<T, Guid> idSelector,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(idSelector);

        int size = page.Size;
        List<T> items = await query.Take(size + 1).ToListAsync(cancellationToken);

        if (items.Count <= size)
        {
            return new CursorPage<T>(items, null);
        }

        items.RemoveAt(size);
        return new CursorPage<T>(items, idSelector(items[^1]));
    }
}
