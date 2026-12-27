namespace GarageBuddy.Kernel;

/// <summary>An expected failure. The code is stable, so that a client can translate it.</summary>
public sealed record Error(string Code, string Message, string? Field = null)
{
    public static Error NotFound(string what, string? field = null) => new("not_found", $"The {what} cannot be found.", field);

    public static Error AlreadyExists(string what, string name, string? field = null) =>
        new("already_exists", $"The {what} \"{name}\" already exists.", field);

    public static Error ChangedMeanwhile() =>
        new("changed_meanwhile", "Someone else changed this record in the meantime. Open it again and repeat your change.");
}

/// <summary>How a piece of work ended: done, or refused with reasons for the person who asked.</summary>
public class Result
{
    protected Result(IReadOnlyList<Error> errors) => Errors = errors;

    public IReadOnlyList<Error> Errors { get; }

    public bool Succeeded => Errors.Count == 0;

    public static Result Success { get; } = new([]);

    public static Result Failure(IReadOnlyList<Error> errors) => new(errors);

    public static implicit operator Result(Error error) => new([error]);
}

public sealed class Result<T> : Result
{
    private readonly T? value;

    private Result(T? value, IReadOnlyList<Error> errors)
        : base(errors) => this.value = value;

    public T Value => Succeeded ? value! : throw new InvalidOperationException("A failed result has no value.");

    public static new Result<T> Failure(IReadOnlyList<Error> errors) => new(default, errors);

    public static implicit operator Result<T>(T value) => new(value, []);

    public static implicit operator Result<T>(Error error) => new(default, [error]);
}
