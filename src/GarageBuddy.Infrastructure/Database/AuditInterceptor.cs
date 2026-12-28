using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GarageBuddy.Infrastructure.Database;

/// <summary>Writes who changed a record and when, counts its versions, and refuses to delete what can be deactivated.</summary>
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
            else if (entry is { State: EntityState.Deleted, Entity: DeactivatableEntity })
            {
                throw new InvalidOperationException($"A {entry.Metadata.ClrType.Name} is never deleted, only deactivated.");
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
