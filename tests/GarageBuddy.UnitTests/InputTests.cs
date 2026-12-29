using System.ComponentModel.DataAnnotations;
using System.Reflection;
using GarageBuddy.Application.Vehicles.Models;
using GarageBuddy.Infrastructure.Identity.Models;
using GarageBuddy.Web.Models;

namespace GarageBuddy.UnitTests;

/// <summary>What holds for every input of every project. A new input is included without a change here.</summary>
public sealed class InputTests
{
    private static IEnumerable<(Type Input, PropertyInfo Property)> TextProperties =>
        new[] { typeof(BrandInput), typeof(UserInput), typeof(LoginInput) }
            .SelectMany(t => t.Assembly.GetTypes())
            .Where(t => !t.IsAbstract && t.Name.EndsWith("Input", StringComparison.Ordinal))
            .SelectMany(t => t.GetProperties(), (input, property) => (Input: input, Property: property))
            .Where(t => t.Property.PropertyType == typeof(string) && t.Property.Name != nameof(UserInput.Version));

    [Test]
    public void TextProperties_SpacesAroundTheText_AreTrimmedExceptInPasswords()
    {
        const string Typed = "  two words  ";

        var wrong = TextProperties.Where(t => SetAndGet(t.Input, t.Property, Typed) != (IsPassword(t.Property) ? Typed : "two words"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(TextProperties.Count(), Is.GreaterThan(20));
            Assert.That(wrong.Select(t => $"{t.Input.Name}.{t.Property.Name}"), Is.Empty);
        }
    }

    // Without a limit a long text is an error of the database and not a message next to the field.
    [Test]
    public void TextProperties_SavedInTheDatabase_HaveAMaxLength()
    {
        // The inputs of the web project are not saved: a login is only compared. So is a password that is typed again.
        var saved = TextProperties.Where(t => t.Input.Assembly != typeof(LoginInput).Assembly && t.Property.GetCustomAttribute<CompareAttribute>() is null);

        var unlimited = saved.Where(t => t.Property.GetCustomAttribute<StringLengthAttribute>() is null);

        Assert.That(unlimited.Select(t => $"{t.Input.Name}.{t.Property.Name}"), Is.Empty);
    }

    private static string? SetAndGet(Type type, PropertyInfo property, string value)
    {
        var input = Activator.CreateInstance(type);
        property.SetValue(input, value);
        return (string?)property.GetValue(input);
    }

    private static bool IsPassword(PropertyInfo property) => property.GetCustomAttribute<DataTypeAttribute>()?.DataType == DataType.Password;
}
