namespace GarageBuddy.Application.Common.Models;

/// <summary>Which page of a list to return, and what to search for in it. Take is limited to MaxTake.</summary>
public sealed record PageRequest(int Skip, int Take, string? Search = null)
{
    public const int MaxTake = 200;

    public int Skip { get; } = Math.Max(0, Skip);

    public int Take { get; } = Math.Clamp(Take, 1, MaxTake);

    public string? Search { get; } = Search.TrimToNull();
}
