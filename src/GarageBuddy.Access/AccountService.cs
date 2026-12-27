using System.Text;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace GarageBuddy.Access;

/// <summary>What the link in a mail needs. The address is the one of the account, which may be written differently from what was typed.</summary>
public sealed record PasswordReset(string Email, string Code);

/// <summary>Signing in and out and everything a person does with their own account.</summary>
public sealed class AccountService(SignInManager<User> signIn, UserManager<User> users, WrongPasswords wrongPasswords)
{
    /// <summary>One answer for a wrong password, an unknown or deactivated account and too many tries, because the difference would tell a stranger which accounts exist.</summary>
    public async Task<bool> SignInAsync(string email, string password, bool remember)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is not { DeactivatedAt: null } || wrongPasswords.AreTooMany(email) || await users.IsLockedOutAsync(user))
        {
            // The same work as for a real check, so that the response time does not tell it either.
            users.PasswordHasher.HashPassword(new User(), password);
            return false;
        }

        if ((await signIn.PasswordSignInAsync(user, password, remember, lockoutOnFailure: true)).Succeeded)
        {
            wrongPasswords.Forget(email);
            return true;
        }

        wrongPasswords.Add(email);
        return false;
    }

    public Task SignOutAsync() => signIn.SignOutAsync();

    /// <summary>Null when there is no such active account.</summary>
    public async Task<PasswordReset?> CreatePasswordResetAsync(string email) => await users.FindByEmailAsync(email) is { Email: { } stored, DeactivatedAt: null } user
        ? new PasswordReset(stored, Encode(await users.GeneratePasswordResetTokenAsync(user)))
        : null;

    public async Task<Result> ResetPasswordAsync(string email, string code, string newPassword)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is not { DeactivatedAt: null } || Decode(code) is not { } token)
        {
            return InvalidLink;
        }

        var result = await users.ResetPasswordAsync(user, token, newPassword);
        if (result.Succeeded)
        {
            // Whoever got the link has proved who they are. Someone else's wrong tries must not keep them out.
            await users.UnlockAsync(user);
            wrongPasswords.Forget(email);
        }

        return result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken)) ? InvalidLink : result.ToResult();
    }

    public async Task<Result> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        var user = await users.FindByIdAsync(userId.ToString());

        // A session that is still open must not renew itself here after the account was deactivated.
        if (user is not { DeactivatedAt: null })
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
