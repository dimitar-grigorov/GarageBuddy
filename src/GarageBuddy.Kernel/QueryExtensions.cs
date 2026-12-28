using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Kernel;

/// <summary>What every service does with the database in the same way.</summary>
public static class QueryExtensions
{
    /// <summary>Only what is offered for choice. A global filter would also hide the vehicles of a deactivated customer.</summary>
    public static IQueryable<T> WhereActive<T>(this IQueryable<T> query)
        where T : DeactivatableEntity => query.Where(e => e.DeactivatedAt == null);

    public static async Task<Page<T>> ToPageAsync<T>(this IQueryable<T> query, PageRequest request, CancellationToken cancellationToken) =>
        new(await query.Skip(request.Skip).Take(request.Take).ToListAsync(cancellationToken), await query.CountAsync(cancellationToken));

    /// <summary>Refuses when someone has changed the record since it was read. A change in its lines counts too.</summary>
    public static async Task<Result> SaveIfUnchangedAsync(this DbContext db, Entity entity, int readVersion, CancellationToken cancellationToken)
    {
        // The version is compared with the one the person saw, not with the one read a moment ago.
        // When only a line of the record has changed, the record counts as changed too.
        var version = db.Entry(entity).Property(e => e.Version);
        version.OriginalValue = readVersion;
        version.IsModified |= db.ChangeTracker.HasChanges();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Result.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return Error.ChangedMeanwhile();
        }
    }
}
