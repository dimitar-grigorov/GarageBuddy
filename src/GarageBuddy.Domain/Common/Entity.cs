namespace GarageBuddy.Domain.Common;

/// <summary>What every entity has.</summary>
public abstract class Entity : IAuditable
{
    // Set by the application, so the id is known before saving.
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid? CreatedBy { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    public Guid? UpdatedBy { get; private set; }

    /// <summary>Increases with every save. Used to detect parallel edits.</summary>
    public int Version { get; private set; }
}
