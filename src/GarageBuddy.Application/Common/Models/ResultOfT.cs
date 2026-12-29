namespace GarageBuddy.Application.Common.Models;

/// <summary>A <see cref="Result"/> that also brings a value when the work is done. A method returns the value itself.</summary>
public sealed class Result<T> : Result
{
    private Result(T value) => Value = value;

    private Result(List<Error> errors)
        : base(errors)
    {
    }

    public T Value => Succeeded ? field! : throw new InvalidOperationException("A failed result has no value.");

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(Error error) => new([error]);

    public static implicit operator Result<T>(List<Error> errors) => new(errors);
}
