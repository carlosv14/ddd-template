namespace DddTemplate.Application.Contracts.Common;

/// <summary>
/// One page of a filtered query, plus the paging metadata the caller needs to render a pager. Reused by
/// every paged listing so the API and the client speak one shape (<see cref="PagedRequest"/>).
/// </summary>
public record PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int Total { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = PagedRequest.DefaultPageSize;

    public int TotalPages => PageSize <= 0 ? 0 : (Total + PageSize - 1) / PageSize;
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    /// <summary>Projects the page items while carrying the paging metadata across.</summary>
    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map) => new()
    {
        Items = Items.Select(map).ToList(),
        Total = Total,
        Page = Page,
        PageSize = PageSize
    };
}
