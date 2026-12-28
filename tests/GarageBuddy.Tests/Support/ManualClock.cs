using Microsoft.Extensions.Internal;

namespace GarageBuddy.Tests.Support;

/// <summary>Time that moves only when a test says so, also for what is kept in memory for a while.</summary>
public sealed class ManualClock : TimeProvider, ISystemClock
{
    public DateTimeOffset UtcNow { get; private set; } = new(2026, 3, 2, 8, 30, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => UtcNow;

    public DateTimeOffset Move(TimeSpan by) => UtcNow += by;
}
