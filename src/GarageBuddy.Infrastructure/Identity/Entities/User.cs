using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Infrastructure.Identity.Entities;

/// <summary>An account. Customers may have one too.</summary>
public sealed class User : IdentityUser<Guid>, IAuditable
{
    public const int EmailMaxLength = 256;
    public const int PhoneNumberMaxLength = 50;

    public User() => Id = Guid.CreateVersion7();

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid? CreatedBy { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    public Guid? UpdatedBy { get; private set; }

    /// <summary>When the account was deactivated. It is not deleted, because the history refers to it.</summary>
    public DateTimeOffset? DeactivatedAt { get; private set; }

    internal void SetActive(bool active, TimeProvider clock) => DeactivatedAt = active ? null : DeactivatedAt ?? clock.GetUtcNow();
}
