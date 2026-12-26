using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GarageBuddy.Infrastructure;

/// <summary>Writes who changed a record and when, and counts its versions.</summary>
internal sealed class AuditInterceptor(ICurrentUser user, TimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Fill(eventData.Context!.ChangeTracker);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Fill(eventData.Context!.ChangeTracker);
        return ValueTask.FromResult(result);
    }

    private void Fill(ChangeTracker changes)
    {
        var now = clock.GetUtcNow();
        foreach (var entry in changes.Entries<IAudited>().ToList())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(e => e.CreatedAt).CurrentValue = now;
                entry.Property(e => e.CreatedBy).CurrentValue = user.Id;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(e => e.UpdatedAt).CurrentValue = now;
                entry.Property(e => e.UpdatedBy).CurrentValue = user.Id;
            }
            else
            {
                continue;
            }

            if (entry.Entity is Entity)
            {
                var version = entry.Property<int>(nameof(Entity.Version));
                version.CurrentValue = entry.State == EntityState.Added ? 1 : version.OriginalValue + 1;
            }
        }
    }
}
