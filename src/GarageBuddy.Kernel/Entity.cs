namespace GarageBuddy.Kernel;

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
