using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Access;

/// <summary>The user name is always the e-mail, so what Identity says about the name is said about the e-mail, and only once.</summary>
internal sealed class IdentityErrors : IdentityErrorDescriber
{
    public override IdentityError DuplicateUserName(string userName) => DuplicateEmail(userName);

    public override IdentityError InvalidUserName(string? userName) => InvalidEmail(userName);
}
