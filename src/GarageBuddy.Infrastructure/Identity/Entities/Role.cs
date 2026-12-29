using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Infrastructure.Identity.Entities;

/// <summary>What somebody works as, and so what they may do. The names are in <see cref="Constants.Roles"/>.</summary>
public sealed class Role : IdentityRole<Guid>
{
    public Role() => Id = Guid.CreateVersion7();

    public Role(string name)
        : this() => Name = name;
}
