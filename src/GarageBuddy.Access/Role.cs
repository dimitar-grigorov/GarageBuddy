using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Access;

public sealed class Role : IdentityRole<Guid>
{
    public Role() => Id = Guid.CreateVersion7();

    public Role(string name)
        : this() => Name = name;
}
