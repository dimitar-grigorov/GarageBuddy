namespace GarageBuddy.Domain.Common;

/// <summary>An entity that is deactivated instead of deleted. It stays in the history but cannot be chosen any more.</summary>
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
