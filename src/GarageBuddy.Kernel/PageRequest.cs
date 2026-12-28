namespace GarageBuddy.Kernel;

/// <summary>Which part of a long list is wanted. Nobody can ask for everything at once.</summary>
public sealed record PageRequest(int Skip, int Take, string? Search = null)
{
    public const int MaxTake = 200;

    public int Skip { get; } = Math.Max(0, Skip);

    public int Take { get; } = Math.Clamp(Take, 1, MaxTake);
}
