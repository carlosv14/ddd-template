namespace DddTemplate.Application.Contracts.Common;

/// <summary>
/// Paging parameters shared by paged queries.
/// Endpoints needing search or sorting should derive a dedicated query record with typed filters or sort enums.
/// </summary>
public record PagedRequest
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 200;

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = DefaultPageSize;

    private int ClampedPage => Math.Max(1, Page);
    private int ClampedPageSize => Math.Clamp(PageSize, 1, MaxPageSize);

    /// <summary>Zero-based row offset computed from the clamped values.</summary>
    public int Skip => (ClampedPage - 1) * ClampedPageSize;

    public PagedRequest Clamped() => this with
    {
        Page = ClampedPage,
        PageSize = ClampedPageSize
    };
}
