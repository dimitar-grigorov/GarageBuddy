namespace GarageBuddy.Tests.Modules;

/// <summary>The rules for single fields that are easy to get wrong. They need no database.</summary>
public sealed class InputTests
{
    [TestCase("42.6977, 23.3219", true)]
    [TestCase("-33.9,151.2", true)]
    [TestCase("91, 23", false)]
    [TestCase("42.6977", false)]
    public void Coordinates_are_a_place_on_the_map(string coordinates, bool valid) =>
        Assert.That(new GarageInput { Name = "Garage", Coordinates = coordinates }.Validate(), valid ? Is.Empty : Is.Not.Empty);

    [TestCase("1700-01-01", false)]
    [TestCase("1886-01-29", true)]
    [TestCase("2101-01-01", false)]
    public void A_car_cannot_be_older_than_the_first_one(string made, bool valid)
    {
        Assert.That(
            new VehicleInput { CustomerId = Guid.NewGuid(), BrandId = Guid.NewGuid(), DateOfManufacture = DateOnly.Parse(made, System.Globalization.CultureInfo.InvariantCulture) }.Validate(),
            valid ? Is.Empty : Is.Not.Empty);
    }
}
