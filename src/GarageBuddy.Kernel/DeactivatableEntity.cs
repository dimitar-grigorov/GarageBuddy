namespace GarageBuddy.Kernel;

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
