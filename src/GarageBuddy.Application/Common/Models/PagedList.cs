namespace GarageBuddy.Application.Common.Models;

/// <summary>One page of a list and the total number of items.</summary>
public sealed record PagedList<T>(IReadOnlyList<T> Items, int Total);
