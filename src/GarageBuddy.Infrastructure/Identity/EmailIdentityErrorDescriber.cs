using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Infrastructure.Identity;

/// <summary>The user name is always the e-mail, so user name errors are reported as e-mail errors.</summary>
internal sealed class EmailIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DuplicateUserName(string userName) => DuplicateEmail(userName);

    public override IdentityError InvalidUserName(string? userName) => InvalidEmail(userName);
}
