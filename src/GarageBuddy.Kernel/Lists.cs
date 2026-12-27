namespace GarageBuddy.Kernel;

/// <summary>One choice in a drop-down list.</summary>
public sealed record Option(Guid Id, string Text);

/// <summary>Which part of a long list is wanted. <see cref="Take"/> is limited, so that nobody asks for everything at once.</summary>
public sealed record PageRequest(int Skip, int Take, string? Search = null)
{
    public const int MaxTake = 200;

    public int Skip { get; } = Math.Max(0, Skip);

    public int Take { get; } = Math.Clamp(Take, 1, MaxTake);
}

public sealed record Page<T>(IReadOnlyList<T> Items, int Total);
