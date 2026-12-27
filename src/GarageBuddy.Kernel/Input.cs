using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Kernel;

/// <summary>What a form or an API client sends to create or change a record.</summary>
public abstract class RecordInput
{
    /// <summary>The version that was read, returned unchanged, so that parallel edits are noticed.</summary>
    public int Version { get; set; }
}

/// <summary>The same for a record that can be deactivated.</summary>
public abstract class DeactivatableInput : RecordInput
{
    [Display(Name = "Deactivated")]
    public bool IsDeactivated { get; set; }
}

public static class InputExtensions
{
    /// <summary>Checks the rules on the input itself, no matter whether a form, an API or another module sent it.</summary>
    public static IReadOnlyList<Error> Validate(this object input)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);
        return [.. results.Select(r => new Error("invalid", r.ErrorMessage ?? "Invalid value.", r.MemberNames.FirstOrDefault()))];
    }

    /// <summary>Without surrounding spaces, and null instead of an empty text.</summary>
    public static string? Clean(this string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
