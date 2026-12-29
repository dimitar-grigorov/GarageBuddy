using GarageBuddy.Application.Common.Validation;
using GarageBuddy.Application.Garages.Models;

namespace GarageBuddy.UnitTests.Application.Garages;

public sealed class GarageInputTests
{
    [TestCase("42.6977, 23.3219", true)]
    [TestCase("-33.9,151.2", true)]
    [TestCase("91, 23", false)]
    [TestCase("42.6977", false)]
    public void Validate_Coordinates_AcceptsOnlyAPlaceOnTheMap(string coordinates, bool valid)
    {
        var errors = InputValidator.Validate(new GarageInput { Name = "Garage", Coordinates = coordinates });

        Assert.That(errors, valid ? Is.Empty : Is.Not.Empty);
    }
}
