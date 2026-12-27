namespace GarageBuddy.Tests.Modules;

public sealed class SettingsTests(DatabaseProvider provider) : GarageTests(provider)
{
    [Test]
    public async Task Only_one_garage_is_active()
    {
        var first = await UseAsync((GarageService g) => g.CreateAsync(new GarageInput { Name = "First", Coordinates = "42.6977, 23.3219" }));
        var refused = await UseAsync((GarageService g) => g.CreateAsync(new GarageInput { Name = "Second" }));
        var hidden = await UseAsync((GarageService g) => g.CreateAsync(new GarageInput { Name = "Second", IsDeactivated = true }));

        Assert.That(first.Succeeded, Is.True);
        Assert.That(refused.Errors.Single().Code, Is.EqualTo("one_active_garage"));
        Assert.That(hidden.Succeeded, Is.True);
        Assert.That(await UseAsync((GarageService g) => g.ActiveCoordinatesAsync()), Is.EqualTo("42.6977, 23.3219"));
    }

    [TestCase("42.6977, 23.3219", true)]
    [TestCase("-33.9,151.2", true)]
    [TestCase("91, 23", false)]
    [TestCase("42.6977", false)]
    [TestCase("<script>", false)]
    public void Coordinates_are_checked(string coordinates, bool valid) =>
        Assert.That(new GarageInput { Name = "Garage", Coordinates = coordinates }.Validate(), valid ? Is.Empty : Is.Not.Empty);
}
