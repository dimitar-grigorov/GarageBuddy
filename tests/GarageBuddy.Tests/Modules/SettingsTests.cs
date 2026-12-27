namespace GarageBuddy.Tests.Modules;

public sealed class SettingsTests(DatabaseProvider provider) : GarageTests(provider)
{
    [Test]
    public async Task A_database_belongs_to_one_garage()
    {
        var first = await UseAsync((GarageService g) => g.CreateAsync(new GarageInput { Name = "First", Coordinates = "42.6977, 23.3219" }));
        var refused = await UseAsync((GarageService g) => g.CreateAsync(new GarageInput { Name = "Second" }));

        var input = (await UseAsync((GarageService g) => g.FindAsync()))!;
        input.Name = "Renamed";
        var changed = await UseAsync((GarageService g) => g.UpdateAsync(input));
        var stale = await UseAsync((GarageService g) => g.UpdateAsync(input));

        Assert.That(first.Succeeded, Is.True);
        Assert.That(refused.Errors.Single().Code, Is.EqualTo("one_garage"));
        Assert.That(changed.Succeeded, Is.True);
        Assert.That(stale.Errors.Single().Code, Is.EqualTo("changed_meanwhile"));
        Assert.That((await UseAsync((GarageService g) => g.FindAsync()))!.Name, Is.EqualTo("Renamed"));
        Assert.That(await UseAsync((GarageService g) => g.CoordinatesAsync()), Is.EqualTo("42.6977, 23.3219"));
    }

    [TestCase("42.6977, 23.3219", true)]
    [TestCase("-33.9,151.2", true)]
    [TestCase("91, 23", false)]
    [TestCase("42.6977", false)]
    [TestCase("<script>", false)]
    public void Coordinates_are_checked(string coordinates, bool valid) =>
        Assert.That(new GarageInput { Name = "Garage", Coordinates = coordinates }.Validate(), valid ? Is.Empty : Is.Not.Empty);
}
