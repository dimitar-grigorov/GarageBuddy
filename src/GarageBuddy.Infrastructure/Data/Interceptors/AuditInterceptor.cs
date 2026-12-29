using GarageBuddy.Infrastructure.Identity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GarageBuddy.Infrastructure.Data.Interceptors;

/// <summary>Writes who changed an entity or an account and when. For the entities it also counts the versions and refuses to delete what can be deactivated.</summary>
internal sealed class AuditInterceptor(ICurrentUser user, TimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        UpdateEntities(eventData.Context!.ChangeTracker);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        UpdateEntities(eventData.Context!.ChangeTracker);
        return ValueTask.FromResult(result);
    }

    private void UpdateEntities(ChangeTracker changes)
    {
        var now = clock.GetUtcNow();
        foreach (var entry in changes.Entries<IAuditable>().Where(e => !OnlyLoginCountersChanged(e)).ToList())
        {
            RefuseDeletion(entry);
            SetWhoAndWhen(entry, now);
            RaiseVersion(entry);
        }
    }

    private static void RefuseDeletion(EntityEntry<IAuditable> entry)
    {
        if (entry is { State: EntityState.Deleted, Entity: DeactivatableEntity })
        {
            throw new InvalidOperationException($"A {entry.Metadata.ClrType.Name} is never deleted, only deactivated.");
        }
    }

    private void SetWhoAndWhen(EntityEntry<IAuditable> entry, DateTimeOffset now)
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
    }

    private static void RaiseVersion(EntityEntry<IAuditable> entry)
    {
        if (entry is { State: EntityState.Added or EntityState.Modified, Entity: Entity })
        {
            var version = entry.Property<int>(nameof(Entity.Version));
            version.CurrentValue = entry.State == EntityState.Added ? 1 : version.OriginalValue + 1;
        }
    }

    // Logging in with a right or a wrong password is not a change of the account, although Identity saves it there.
    private static bool OnlyLoginCountersChanged(EntityEntry entry)
    {
        if (entry.Entity is not User || entry.State != EntityState.Modified)
        {
            return false;
        }

        // Identity marks every property as modified, so the values are compared. The stamp is new with every save.
        var changed = entry.Properties
            .Where(p => !Equals(p.OriginalValue, p.CurrentValue))
            .Select(p => p.Metadata.Name)
            .Where(name => name != nameof(User.ConcurrencyStamp))
            .ToList();
        return changed.Count > 0 && changed.TrueForAll(name => name is nameof(User.AccessFailedCount) or nameof(User.LockoutEnd));
    }
}
