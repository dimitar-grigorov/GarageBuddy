using GarageBuddy.UnitTests.Support;
using GarageBuddy.Web.Infrastructure;
using Microsoft.Extensions.Options;

namespace GarageBuddy.UnitTests.Web.Infrastructure;

/// <summary>A mistake is found on the start and not days later. CommandLineTests shows that the person reads a sentence and not a stack trace.</summary>
public sealed class SettingsValidationTests : TempFolderTestBase
{
    [TestCase("--Site:TrustedProxies:0", "my-proxy", "Site__TrustedProxies__0")]
    [TestCase("--Site:TrustedProxies", "172.16.0.0/12", "Site__TrustedProxies__0")]
    [TestCase("--Site:PublicUrl", "garage.example.com", "Site__PublicUrl")]
    [TestCase("--Mail:Port", "smtp", "'smtp' at 'Mail:Port'")]
    [TestCase("--Mail:Host", "mail.example.com", "Mail__From")]
    public async Task ValidateSettingsAsync_WrongSetting_ThrowsWithItsName(string setting, string mistake, string expectedName)
    {
        await using var services = SiteServices.Create(["--DataFolder", TempFolder.FullName, setting, mistake]);

        Assert.That(services.ValidateSettingsAsync, Throws.TypeOf<OptionsValidationException>().With.Message.Contains(expectedName));
    }
}
