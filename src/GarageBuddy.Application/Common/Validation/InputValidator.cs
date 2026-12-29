using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Application.Common.Validation;

/// <summary>Checks the rules written on an input, whoever sent it: a form, an API or another service.</summary>
public static class InputValidator
{
    public static List<Error> Validate(object input)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), results, validateAllProperties: true);
        return [.. results.Select(r => new Error("invalid", r.ErrorMessage ?? "Invalid value.", r.MemberNames.FirstOrDefault()))];
    }
}
