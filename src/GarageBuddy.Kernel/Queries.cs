using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.Kernel;

public static class Queries
{
    /// <summary>
    /// Only the records offered for choice. It is written out in every query on purpose: a hidden global filter
    /// would silently drop the vehicles of a deactivated customer.
    /// </summary>
    public static IQueryable<T> Active<T>(this IQueryable<T> query)
        where T : DeactivatableEntity => query.Where(e => e.DeactivatedAt == null);

    public static async Task<Page<T>> ToPageAsync<T>(this IQueryable<T> query, PageRequest request, CancellationToken cancellation) =>
        new(await query.Skip(request.Skip).Take(request.Take).ToListAsync(cancellation), await query.CountAsync(cancellation));

    /// <summary>Saves a change of a record that was read earlier, and refuses it if the record has changed since.</summary>
    public static async Task<Result> SaveChangesAsync(this DbContext db, Entity entity, int readVersion, CancellationToken cancellation)
    {
        db.Entry(entity).Property(e => e.Version).OriginalValue = readVersion;
        try
        {
            await db.SaveChangesAsync(cancellation);
            return Result.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return Error.ChangedMeanwhile();
        }
    }
}
