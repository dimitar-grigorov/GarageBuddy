using System.Net;
using GarageBuddy.IntegrationTests.Support;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.TestHost;

namespace GarageBuddy.IntegrationTests.Web;

/// <summary>Who may open what. It does not depend on the database, so one is enough.</summary>
public sealed class AuthorizationTests() : PageTestBase(DatabaseProvider.PostgreSql)
{
    [Test]
    public void Pages_OpenToEveryone_AreOnlyThese()
    {
        var open = GetPageRoutes().Where(p => p.AllowsAnonymous).Select(p => $"{p.Controller}.{p.Action}").Distinct();

        Assert.That(open, Is.EquivalentTo(["Home.Index", "Home.Privacy", "Home.Error", "Account.Login", "Account.ForgotPassword", "Account.ResetPassword"]));
    }

    [Test]
    public async Task ClosedPages_OpenedByAVisitor_LeadToTheLogin()
    {
        using var visitor = CreateBrowser();

        foreach (var page in GetPageRoutes().Where(p => !p.AllowsAnonymous))
        {
            Assert.That((await page.OpenAsync(visitor)).Location, Does.StartWith("http://localhost/Account/Login?ReturnUrl="), page.Path);
        }
    }

    [Test]
    public async Task SetupPages_OpenedOnTheSite_DoNotExist()
    {
        using var administrator = await LogInAsAdministratorAsync();
        string[] steps = [.. App.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
            .Select(a => a.RouteValues).Where(values => values["area"] == "Setup").Select(values => values["action"]!).Distinct()];

        Assert.That(steps, Does.Contain("CreateGarage"), "otherwise nothing is checked here");
        foreach (var path in steps.SelectMany(step => new[] { $"/Setup/{step}", $"/Setup/Setup/{step}" }).Append("/Setup"))
        {
            Assert.That((await administrator.GetAsync(path)).Status, Is.EqualTo(HttpStatusCode.NotFound), path);
        }
    }

    [Test]
    public async Task SitePages_OpenedDuringTheSetup_LeadToTheSetup()
    {
        await using var setup = await StartSetupAppAsync(DatabaseArguments);
        using var visitor = new Browser(setup.GetTestServer());

        foreach (var page in GetPageRoutes())
        {
            Assert.That((await page.OpenAsync(visitor)).Location, Is.EqualTo("/Setup/Index"), page.Path);
        }
    }

    [TestCase(Roles.Manager, "/Admin", "Account, Brand, BrandModel, Customer, DrivetrainType, FuelType, Garage, GearboxType, Vehicle")]
    [TestCase(Roles.Mechanic, "/Admin", "Account, Brand, BrandModel, Customer, Vehicle")]
    [TestCase(Roles.Customer, "/", "Account")]
    public async Task ClosedPages_OpenedWithARole_AreOnlyThoseOfTheRole(string role, string startPage, string allowed)
    {
        using var browser = await LogInAsync(await CreateUserAsync(role));

        var opened = new HashSet<string>();
        foreach (var page in GetPageRoutes().Where(p => !p.AllowsAnonymous))
        {
            if ((await page.OpenAsync(browser)).Location?.Contains("/Home/Error/403") != true)
            {
                opened.Add(page.Controller);
            }
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(opened, Is.EquivalentTo(allowed.Split(", ")));
            Assert.That((await browser.GetAsync("/Account/AfterLogin")).Location, Is.EqualTo(startPage), "where the login leads");
        }
    }
}
