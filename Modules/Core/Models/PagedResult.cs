namespace AdvancedAccounting.Modules.Core.Models;

public sealed class PagedResult<T>
{
    public required IReadOnlyList<T> Items { get; init; }

    public int TotalCount { get; init; }

    public int PageIndex { get; init; }

    public int PageSize { get; init; }

    public int TotalPages =>
        PageSize <= 0
            ? 0
            : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public static PagedResult<T> Create(
        IReadOnlyList<T> items,
        int totalCount,
        int pageIndex,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (pageIndex < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageIndex));
        }

        if (pageSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }

        return new PagedResult<T>
        {
            Items = items,
            TotalCount = Math.Max(0, totalCount),
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }
}
