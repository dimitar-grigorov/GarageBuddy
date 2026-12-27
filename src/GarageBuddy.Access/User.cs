using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Access;

/// <summary>An account. Customers may have one too.</summary>
public sealed class User : IdentityUser<Guid>, IAudited
{
    public User() => Id = Guid.CreateVersion7();

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid? CreatedBy { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    public Guid? UpdatedBy { get; private set; }

    /// <summary>Since when nobody can log in with it. Not deleted, because the history says who did what.</summary>
    public DateTimeOffset? DeactivatedAt { get; private set; }

    internal void SetActive(bool active, TimeProvider clock) => DeactivatedAt = active ? null : DeactivatedAt ?? clock.GetUtcNow();
}

public sealed class Role : IdentityRole<Guid>
{
    public Role() => Id = Guid.CreateVersion7();

    public Role(string name)
        : this() => Name = name;
}
