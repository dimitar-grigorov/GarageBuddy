using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Access;

internal static class IdentityExtensions
{
    public static Result ToResult(this IdentityResult result) => result.Succeeded
        ? Result.Success
        : Result.Failure([.. result.Errors.Select(e => new Error(e.Code, e.Description, Field(e.Code)))]);

    public static async Task<IdentityResult> UnlockAsync(this UserManager<User> users, User user)
    {
        var result = await users.SetLockoutEndDateAsync(user, null);
        return result.Succeeded ? await users.ResetAccessFailedCountAsync(user) : result;
    }

    private static string? Field(string code) => code switch
    {
        nameof(IdentityErrorDescriber.PasswordMismatch) => "CurrentPassword",
        _ when code.StartsWith("Password", StringComparison.Ordinal) => "Password",
        _ when code.Contains("Email", StringComparison.Ordinal) => "Email",
        _ => null,
    };
}
