namespace GarageBuddy.Kernel;

/// <summary>Who created or changed a record and when. Filled in on save, never by hand.</summary>
public interface IAudited
{
    DateTimeOffset CreatedAt { get; }

    Guid? CreatedBy { get; }

    DateTimeOffset? UpdatedAt { get; }

    Guid? UpdatedBy { get; }
}
