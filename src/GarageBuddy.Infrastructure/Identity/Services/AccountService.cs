using System.Text;
using GarageBuddy.Infrastructure.Identity.Entities;
using GarageBuddy.Infrastructure.Identity.Extensions;
using GarageBuddy.Infrastructure.Identity.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace GarageBuddy.Infrastructure.Identity.Services;

/// <summary>Signing in and out and everything a person does with their own account.</summary>
public sealed class AccountService(SignInManager<User> signInManager, UserManager<User> userManager)
{
    private static readonly Error InvalidLink = new("invalid_reset_link", "The link is not valid or has expired. Ask for a new one.");

    /// <summary>Returns false for every failure, so nobody can find out which accounts exist.</summary>
    public async Task<bool> SignInAsync(string email, string password, bool remember)
    {
        var user = await FindActiveUserAsync(email);
        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            // Hash anyway, so the response time does not reveal it either.
            userManager.PasswordHasher.HashPassword(new User(), password);
            return false;
        }

        var result = await signInManager.PasswordSignInAsync(user, password, remember, lockoutOnFailure: true);
        return result.Succeeded;
    }

    public Task SignOutAsync() => signInManager.SignOutAsync();

    /// <summary>Null when there is no such active account.</summary>
    public async Task<PasswordResetCode?> CreatePasswordResetAsync(string email)
    {
        var user = await FindActiveUserAsync(email);
        if (user is null)
        {
            return null;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        return new PasswordResetCode(user.Email!, Encode(token));
    }

    public async Task<Result> ResetPasswordAsync(string email, string code, string newPassword)
    {
        var user = await FindActiveUserAsync(email);
        var token = Decode(code);
        if (user is null || token is null)
        {
            return InvalidLink;
        }

        var result = await userManager.ResetPasswordAsync(user, token, newPassword);
        if (result.Succeeded)
        {
            // Whoever got the link has proved who they are. Failed attempts of someone else must not keep them out.
            await userManager.UnlockAsync(user);
        }

        return result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken)) ? InvalidLink : result.ToResult();
    }

    public async Task<Result> ChangePasswordAsync(Guid userId, ChangePasswordInput input)
    {
        var errors = InputValidator.Validate(input);
        if (errors.Count > 0)
        {
            return errors;
        }

        var user = await userManager.FindByIdAsync(userId.ToString());

        // A session that is still open must not renew itself here after the account was deactivated.
        if (user is null || user.DeactivatedAt is not null)
        {
            return Error.NotFound("user");
        }

        var result = await userManager.ChangePasswordAsync(user, input.CurrentPassword, input.Password);
        if (result.Succeeded)
        {
            // Other devices are signed out, this one stays.
            await signInManager.RefreshSignInAsync(user);
        }

        return result.ToResult();
    }

    private async Task<User?> FindActiveUserAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user?.DeactivatedAt is null ? user : null;
    }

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
