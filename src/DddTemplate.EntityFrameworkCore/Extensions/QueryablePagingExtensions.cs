using DddTemplate.Application.Contracts.Common;
using Microsoft.EntityFrameworkCore;

namespace DddTemplate.EntityFrameworkCore.Extensions;

internal static class QueryablePagingExtensions
{
    internal static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IOrderedQueryable<T> query,
        PagedRequest request,
        CancellationToken cancellationToken = default)
    {
        var clamped = request.Clamped();
        var total = await query.CountAsync(cancellationToken);

        if (total == 0)
        {
            return new PagedResult<T>
            {
                Items = [],
                Total = 0,
                Page = clamped.Page,
                PageSize = clamped.PageSize
            };
        }

        var items = await query
            .Skip(clamped.Skip)
            .Take(clamped.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>
        {
            Items = items,
            Total = total,
            Page = clamped.Page,
            PageSize = clamped.PageSize
        };
    }
}
