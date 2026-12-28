using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Tests.Support;

namespace GarageBuddy.Tests.Modules;

public sealed class SettingsTests(DatabaseProvider provider) : GarageTestBase(provider)
{
    private GarageService Garages => Service<GarageService>();

    [Test]
    public async Task A_database_belongs_to_one_garage()
    {
        var first = await Garages.CreateAsync(Samples.Garage);
        var second = await Garages.CreateAsync(new GarageInput { Name = "Second" });
        var input = (await Garages.FindAsync())!;
        AssertSame(input, Samples.Garage);

        input.Name = "Renamed";
        var changed = await Garages.UpdateAsync(input);
        input.Name = "Renamed from an old page";
        var stale = await Garages.UpdateAsync(input);

        Assert.That(first.Succeeded, Is.True);
        Assert.That(second.Errors.Single().Code, Is.EqualTo("one_garage"));
        Assert.That(changed.Succeeded, Is.True);
        Assert.That(stale.Errors.Single().Code, Is.EqualTo("changed_meanwhile"));
        Assert.That((await Garages.FindAsync())!.Name, Is.EqualTo("Renamed"));
    }
}
