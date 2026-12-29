namespace GarageBuddy.Application.Common.Models;

/// <summary>An expected failure. The code is stable, so that a client can translate it.</summary>
public sealed record Error(string Code, string Message, string? Field = null)
{
    public const string NotFoundCode = "not_found";

    public static Error NotFound(string what, string? field = null) => new(NotFoundCode, $"The {what} cannot be found.", field);

    public static Error AlreadyExists(string what, string name, string? field = null) =>
        new("already_exists", $"The {what} \"{name}\" already exists.", field);

    public static Error ChangedMeanwhile() =>
        new("changed_meanwhile", "Someone else changed this record in the meantime. Open it again and repeat your change.");
}
