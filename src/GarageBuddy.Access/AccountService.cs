using System.Text;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace GarageBuddy.Access;

public enum SignInOutcome
{
    Success,
    Failed,
    LockedOut,
}

/// <summary>Signing in and out and everything a person does with their own account.</summary>
public sealed class AccountService(SignInManager<User> signIn, UserManager<User> users)
{
    public async Task<SignInOutcome> SignInAsync(string email, string password, bool remember)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            // The same work as for an existing account, so that the response time does not tell which addresses exist.
            users.PasswordHasher.HashPassword(new User(), password);
            return SignInOutcome.Failed;
        }

        var result = await signIn.PasswordSignInAsync(user, password, remember, lockoutOnFailure: true);
        return result.Succeeded ? SignInOutcome.Success
            : result.IsLockedOut ? SignInOutcome.LockedOut
            : SignInOutcome.Failed;
    }

    public Task SignOutAsync() => signIn.SignOutAsync();

    /// <summary>A code for the link in the mail, or null when there is no such account.</summary>
    public async Task<string?> CreatePasswordResetCodeAsync(string email)
    {
        var user = await users.FindByEmailAsync(email);
        return user is null ? null : Encode(await users.GeneratePasswordResetTokenAsync(user));
    }

    public async Task<Result> ResetPasswordAsync(string email, string code, string newPassword)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null || Decode(code) is not { } token)
        {
            return InvalidLink;
        }

        var result = await users.ResetPasswordAsync(user, token, newPassword);
        return result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken)) ? InvalidLink : result.ToResult();
    }

    public async Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return Error.NotFound("user");
        }

        var result = await users.ChangePasswordAsync(user, currentPassword, newPassword);
        if (result.Succeeded)
        {
            // Other devices are signed out, this one stays.
            await signIn.RefreshSignInAsync(user);
        }

        return result.ToResult();
    }

    private static Error InvalidLink => new("invalid_reset_link", "The link is not valid or has expired. Ask for a new one.");

    private static string Encode(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    private static string? Decode(string code)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
