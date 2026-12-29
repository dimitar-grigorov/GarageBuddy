using Microsoft.Extensions.Internal;

namespace GarageBuddy.IntegrationTests.Support;

/// <summary>The clock of a test for the cache in memory, which does not take a TimeProvider yet.</summary>
internal sealed class FakeSystemClock(TimeProvider clock) : ISystemClock
{
    public DateTimeOffset UtcNow => clock.GetUtcNow();
}
