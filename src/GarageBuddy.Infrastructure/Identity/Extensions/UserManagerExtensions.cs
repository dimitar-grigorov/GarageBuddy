using GarageBuddy.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Infrastructure.Identity.Extensions;

internal static class UserManagerExtensions
{
    /// <summary>Lets a person log in again after too many wrong passwords.</summary>
    public static async Task<IdentityResult> UnlockAsync(this UserManager<User> userManager, User user)
    {
        var result = await userManager.SetLockoutEndDateAsync(user, null);
        return result.Succeeded ? await userManager.ResetAccessFailedCountAsync(user) : result;
    }
}
