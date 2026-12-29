using GarageBuddy.Domain.Vehicles;
using Microsoft.Extensions.Time.Testing;

namespace GarageBuddy.UnitTests.Domain.Common;

public sealed class DeactivatableEntityTests
{
    private readonly FakeTimeProvider _clock = new();

    [Test]
    public void SetActive_FalseTwice_KeepsTheFirstDate()
    {
        var brand = new Brand();
        var firstDate = _clock.GetUtcNow();

        brand.SetActive(false, _clock);
        _clock.Advance(TimeSpan.FromHours(3));
        brand.SetActive(false, _clock);

        Assert.That(brand.DeactivatedAt, Is.EqualTo(firstDate));
    }

    [Test]
    public void SetActive_TrueAfterDeactivation_ClearsTheDate()
    {
        var brand = new Brand();

        brand.SetActive(false, _clock);
        brand.SetActive(true, _clock);

        Assert.That(brand.DeactivatedAt, Is.Null);
    }
}
