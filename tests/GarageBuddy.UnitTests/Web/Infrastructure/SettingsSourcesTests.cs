using GarageBuddy.UnitTests.Support;
using GarageBuddy.Web.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GarageBuddy.UnitTests.Web.Infrastructure;

/// <summary>The files in /run/secrets are tried by the scripts in tests/docker, because their folder cannot be another one.</summary>
public sealed class SettingsSourcesTests : TempFolderTestBase
{
    [Test]
    public async Task AddDataFolderAndSettings_SameSettingInTheFileAndTheEnvironment_TakesTheEnvironment()
    {
        await File.WriteAllTextAsync(Path.Combine(TempFolder.FullName, "settings.json"), """{ "Mail": { "FromName": "file", "User": "file" } }""");
        Environment.SetEnvironmentVariable("Mail__User", "environment");
        try
        {
            await using var services = SiteServices.Create(["--DataFolder", TempFolder.FullName]);

            var mail = services.GetRequiredService<IConfiguration>().GetSection("Mail");
            Assert.That((mail["FromName"], mail["User"]), Is.EqualTo(("file", "environment")));
        }
        finally
        {
            Environment.SetEnvironmentVariable("Mail__User", null);
        }
    }

    [Test]
    public async Task AddDataFolderAndSettings_DamagedSettingsFile_ThrowsWithItsName()
    {
        var file = Path.Combine(TempFolder.FullName, "settings.json");
        await File.WriteAllTextAsync(file, """{ "Site": { "PublicUrl": "http://garage.example.com" """);

        Assert.That(() => SiteServices.Create(["--DataFolder", TempFolder.FullName]), Throws.TypeOf<OptionsValidationException>().With.Message.Contains(file));
    }

    [Test]
    public async Task AddDataFolderAndSettings_FolderCannotBeMade_ThrowsWithItsName()
    {
        var file = Path.Combine(TempFolder.FullName, "data");
        await File.WriteAllTextAsync(file, "a file in the way");

        Assert.That(() => SiteServices.Create(["--DataFolder", file]), Throws.TypeOf<OptionsValidationException>().With.Message.Contains(file));
    }
}
