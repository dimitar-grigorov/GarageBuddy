namespace GarageBuddy.Application.Common.Models;

/// <summary>How a piece of work ended: done, or refused with reasons for the person who asked. A method returns the reasons themselves.</summary>
public class Result
{
    protected Result() => Errors = [];

    protected Result(List<Error> errors)
    {
        ArgumentOutOfRangeException.ThrowIfZero(errors.Count);
        Errors = errors;
    }

    public static Result Success { get; } = new();

    public IReadOnlyList<Error> Errors { get; }

    public bool Succeeded => Errors.Count == 0;

    /// <summary>The record itself does not exist. What was chosen in its form and does not exist is an error with a field.</summary>
    public bool IsNotFound => Errors.Any(error => error is { Code: Error.NotFoundCode, Field: null });

    public static implicit operator Result(Error error) => new([error]);

    public static implicit operator Result(List<Error> errors) => new(errors);
}
