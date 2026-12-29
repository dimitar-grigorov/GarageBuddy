using GarageBuddy.IntegrationTests.Support;

namespace GarageBuddy.IntegrationTests.Web.Infrastructure;

/// <summary>What the application tells the browser about its pages and its cookies.</summary>
public sealed class SecurityHeadersTests() : PageTestBase(DatabaseProvider.PostgreSql)
{
    [Test]
    public async Task Page_WithCustomerData_RunsNoForeignScriptAndStaysInNoCache()
    {
        using var administrator = await LogInAsAdministratorAsync();

        var page = await administrator.GetAsync("/Admin/Customer");
        var data = await administrator.GetAsync("/Admin/Brand/List");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.GetHeader("Content-Security-Policy"), Does.Contain("script-src 'self';").And.Contain("frame-ancestors 'none'"));
            Assert.That(page.Document.Scripts.Where(s => s.Source is null), Is.Empty, "a script inside the page would not run");
            Assert.That(page.Document.All.SelectMany(e => e.Attributes).Where(a => a.Name.StartsWith("on", StringComparison.Ordinal)), Is.Empty, "neither would one in an attribute");
            Assert.That(data.GetHeader("Cache-Control"), Is.EqualTo("no-store"));
        }
    }

    [Test]
    public async Task Cookies_OverHttps_AreSecure()
    {
        await using var app = StartSiteApp([.. DatabaseArguments, "--Site:PublicUrl", "https://garage.example.com"]);
        using var browser = new Browser(app.Server, "https://garage.example.com/");

        var form = await browser.GetAsync("/Account/Login");
        var login = await browser.LogInAsync(AdminEmail, Password);
        string[] cookies = [.. form.SetCookies, .. login.SetCookies];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cookies, Has.Some.StartsWith("__Host-GarageBuddy-").And.Some.Contains("Antiforgery"));
            Assert.That(cookies, Is.All.Contains("secure").And.All.Contains("httponly").And.All.Contains("samesite="));
            Assert.That(form.GetHeader("Strict-Transport-Security"), Is.EqualTo("max-age=31536000"));
        }
    }
}
