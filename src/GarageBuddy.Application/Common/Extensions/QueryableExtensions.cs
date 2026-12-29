using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Application.Common.Extensions;

public static class QueryableExtensions
{
    /// <summary>What can be chosen: the active entities, and the selected one even if it was deactivated later.</summary>
    public static IQueryable<T> WhereActive<T>(this IQueryable<T> query, Guid? orSelectedId = null)
        where T : DeactivatableEntity => query.Where(e => e.DeactivatedAt == null || e.Id == orSelectedId);

    /// <summary>The choices for a drop-down list, by name.</summary>
    public static Task<List<SelectOption>> ToOptionsAsync<T>(this IQueryable<T> query, Guid? selectedId, CancellationToken cancellationToken)
        where T : NamedEntity
    {
        return query
            .WhereActive(selectedId)
            .OrderBy(e => e.Name)
            .Select(e => new SelectOption(e.Id, e.Name))
            .ToListAsync(cancellationToken);
    }

    public static async Task<PagedList<T>> ToPagedListAsync<T>(this IQueryable<T> query, PageRequest request, CancellationToken cancellationToken)
    {
        var items = await query.Skip(request.Skip).Take(request.Take).ToListAsync(cancellationToken);
        var total = await query.CountAsync(cancellationToken);
        return new PagedList<T>(items, total);
    }
}
