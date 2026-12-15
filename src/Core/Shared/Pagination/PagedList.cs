using Microsoft.EntityFrameworkCore;

namespace Core.Shared.Pagination;

// Parámetros de paginación por offset. Solo para listas pequeñas (ver skill `persistence`).
public sealed record PageRequest(int? Page = null, int? PageSize = null)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public int Number => Math.Max(Page ?? 1, 1);

    public int Size => Math.Clamp(PageSize ?? DefaultPageSize, 1, MaxPageSize);
}

public sealed record PagedList<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => TotalCount == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public static class PagedListExtensions
{
    // La consulta debe venir ordenada de forma estable.
    public static async Task<PagedList<T>> ToPagedListAsync<T>(
        this IQueryable<T> query,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(page);

        int total = await query.CountAsync(cancellationToken);
        List<T> items = await query
            .Skip((page.Number - 1) * page.Size)
            .Take(page.Size)
            .ToListAsync(cancellationToken);

        return new PagedList<T>(items, page.Number, page.Size, total);
    }
}
