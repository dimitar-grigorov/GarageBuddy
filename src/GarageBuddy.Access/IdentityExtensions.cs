using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Access;

/// <summary>Between Identity and our own results.</summary>
internal static class IdentityExtensions
{
    public static Result ToResult(this IdentityResult result)
    {
        return result.Succeeded
            ? Result.Success
            : Result.Failure([.. result.Errors.Select(e => e.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)
                ? Error.ChangedMeanwhile()
                : new Error(e.Code, e.Description, GetFieldName(e.Code))).Distinct()]);
    }

    public static async Task<IdentityResult> UnlockAsync(this UserManager<User> users, User user)
    {
        var result = await users.SetLockoutEndDateAsync(user, null);
        return result.Succeeded ? await users.ResetAccessFailedCountAsync(user) : result;
    }

    private static string? GetFieldName(string code) => code switch
    {
        nameof(IdentityErrorDescriber.PasswordMismatch) => "CurrentPassword",
        _ when code.StartsWith("Password", StringComparison.Ordinal) => "Password",
        _ when code.Contains("Email", StringComparison.Ordinal) => "Email",
        _ => null,
    };
}
