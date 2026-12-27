namespace GarageBuddy.Tests;

/// <summary>Time that moves only when a test says so.</summary>
public sealed class ManualClock : TimeProvider
{
    private DateTimeOffset now = new(2026, 3, 2, 8, 30, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => now;

    public DateTimeOffset Move(TimeSpan by) => now += by;
}
