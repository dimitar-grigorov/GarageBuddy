namespace GarageBuddy.Kernel;

/// <summary>The wanted part and how many there are in all.</summary>
public sealed record Page<T>(IReadOnlyList<T> Items, int Total);
