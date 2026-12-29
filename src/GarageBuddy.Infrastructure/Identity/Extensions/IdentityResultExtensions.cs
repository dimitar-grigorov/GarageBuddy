using GarageBuddy.Infrastructure.Identity.Models;
using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Infrastructure.Identity.Extensions;

internal static class IdentityResultExtensions
{
    public static Result ToResult(this IdentityResult result) => result.Succeeded ? Result.Success : result.ToErrors();

    /// <summary>The errors of Identity as our own, each with the field that it is about.</summary>
    public static List<Error> ToErrors(this IdentityResult result)
    {
        return [.. result.Errors.Select(e => e.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)
            ? Error.ChangedMeanwhile()
            : new Error(e.Code, e.Description, GetFieldName(e.Code))).Distinct()];
    }

    private static string? GetFieldName(string code) => code switch
    {
        nameof(IdentityErrorDescriber.PasswordMismatch) => nameof(ChangePasswordInput.CurrentPassword),
        _ when code.StartsWith("Password", StringComparison.Ordinal) => nameof(UserInput.Password),
        _ when code.Contains("Email", StringComparison.Ordinal) => nameof(UserInput.Email),
        _ => null,
    };
}
