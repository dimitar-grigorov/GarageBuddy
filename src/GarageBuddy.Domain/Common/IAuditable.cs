namespace GarageBuddy.Domain.Common;

/// <summary>Who created or changed an entity and when. Filled in on save, never by hand.</summary>
public interface IAuditable
{
    DateTimeOffset CreatedAt { get; }

    Guid? CreatedBy { get; }

    DateTimeOffset? UpdatedAt { get; }

    Guid? UpdatedBy { get; }
}
