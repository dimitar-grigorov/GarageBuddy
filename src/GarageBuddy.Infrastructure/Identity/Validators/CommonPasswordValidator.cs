using GarageBuddy.Infrastructure.Identity.Constants;
using GarageBuddy.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Infrastructure.Identity.Validators;

/// <summary>Refuses passwords that are easy to guess: common ones, common words, or the user's own e-mail name.</summary>
internal sealed class CommonPasswordValidator : IPasswordValidator<User>
{
    private static readonly string[] CommonWords =
        ["password", "qwerty", "123456", "abc123", "letmein", "welcome", "admin", "garagebuddy", "парола"];

    private static readonly HashSet<string> CommonPasswords = ReadCommonPasswords();

    public Task<IdentityResult> ValidateAsync(UserManager<User> manager, User user, string? password)
    {
        var name = user.Email?.Split('@')[0];
        var guessable = password is null
            || (name?.Length >= 4 && password.Contains(name, StringComparison.OrdinalIgnoreCase))
            || CommonPasswords.Contains(password)
            || RemoveCommonWords(password).Length < AccountLimits.MinPasswordLength / 2;

        return Task.FromResult(guessable
            ? IdentityResult.Failed(new IdentityError
            {
                Code = "PasswordTooCommon",
                Description = "This password is easy to guess. A few unrelated words work well.",
            })
            : IdentityResult.Success);
    }

    private static string RemoveCommonWords(string password) =>
        CommonWords.Aggregate(password, (rest, word) => rest.Replace(word, string.Empty, StringComparison.OrdinalIgnoreCase));

    private static HashSet<string> ReadCommonPasswords()
    {
        var validator = typeof(CommonPasswordValidator);
        using var stream = validator.Assembly.GetManifestResourceStream(validator, "common-passwords.txt")
            ?? throw new InvalidOperationException("The list of common passwords is missing from the program.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
