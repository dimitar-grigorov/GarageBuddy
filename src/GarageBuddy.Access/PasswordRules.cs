using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Access;

/// <summary>Length matters more than forced digits and symbols. Passwords that anyone would guess first are refused.</summary>
internal sealed class PasswordRules : IPasswordValidator<User>
{
    public const int MinLength = 12;

    private static readonly string[] Common =
        ["password", "qwerty", "123456", "abc123", "letmein", "welcome", "admin", "garagebuddy", "парола"];

    public Task<IdentityResult> ValidateAsync(UserManager<User> manager, User user, string? password)
    {
        var name = user.Email?.Split('@')[0];
        var guessable = password is null
            || (name?.Length >= 4 && password.Contains(name, StringComparison.OrdinalIgnoreCase))
            || Common.Any(word => password.Replace(word, string.Empty, StringComparison.OrdinalIgnoreCase).Length < MinLength / 2);

        return Task.FromResult(guessable
            ? IdentityResult.Failed(new IdentityError
            {
                Code = "PasswordTooCommon",
                Description = "This password is easy to guess. A few unrelated words work well.",
            })
            : IdentityResult.Success);
    }
}
