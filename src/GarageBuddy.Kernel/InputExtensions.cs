using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Kernel;

public static class InputExtensions
{
    /// <summary>Checks the rules written on the input, whoever sent it: a form, an API or another module.</summary>
    public static IReadOnlyList<Error> Validate(this object input)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);
        return [.. results.Select(r => new Error("invalid", r.ErrorMessage ?? "Invalid value.", r.MemberNames.FirstOrDefault()))];
    }

    /// <summary>Without surrounding spaces, and null instead of an empty text.</summary>
    public static string? TrimToNull(this string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
