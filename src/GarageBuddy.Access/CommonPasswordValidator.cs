using Microsoft.AspNetCore.Identity;

namespace GarageBuddy.Access;

/// <summary>Length matters more than forced digits and symbols. What anyone would guess first is refused.</summary>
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
            || RemoveCommonWords(password).Length < AccessLimits.MinPasswordLength / 2;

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
        var assembly = typeof(CommonPasswordValidator).Assembly;
        using var stream = assembly.GetManifestResourceStream($"{assembly.GetName().Name}.Data.common-passwords.txt")
            ?? throw new InvalidOperationException("The list of common passwords is missing from the program.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
