namespace GarageBuddy.Kernel;

/// <summary>Who created or changed a record and when. Filled in on save, never by hand.</summary>
public interface IAudited
{
    DateTimeOffset CreatedAt { get; }

    Guid? CreatedBy { get; }

    DateTimeOffset? UpdatedAt { get; }

    Guid? UpdatedBy { get; }
}

/// <summary>What every record has.</summary>
public abstract class Entity : IAudited
{
    // Created by the application, not by the database, so that a phone without a connection can do it too.
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid? CreatedBy { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    public Guid? UpdatedBy { get; private set; }

    /// <summary>Grows with every change. A save with an old value is refused.</summary>
    public int Version { get; private set; }
}

/// <summary>A record that can be deactivated: it stays in the history and is no longer offered for choice.</summary>
public abstract class DeactivatableEntity : Entity
{
    public DateTimeOffset? DeactivatedAt { get; private set; }

    public void SetActive(bool active, TimeProvider clock)
    {
        if (active)
        {
            DeactivatedAt = null;
        }
        else
        {
            DeactivatedAt ??= clock.GetUtcNow();
        }
    }
}
