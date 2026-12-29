using System.Net;
using GarageBuddy.IntegrationTests.Support;

namespace GarageBuddy.IntegrationTests.Web;

/// <summary>What happens to a person who is already logged in.</summary>
public sealed class SessionTests() : PageTestBase(DatabaseProvider.PostgreSql)
{
    [Test]
    public async Task Session_AccountChangedByTheAdministrator_FollowsFromTheNextPage()
    {
        var email = await CreateUserAsync(Roles.Customer);
        using var person = await LogInAsync(email);
        using var administrator = await LogInAsAdministratorAsync();
        var row = (await administrator.GetAsync("/Admin/User")).Document.QuerySelectorAll("tr").Single(r => r.TextContent.Contains(email));
        var editPath = row.QuerySelector("a")!.GetAttribute("href")!;

        var roleGiven = await OpenVehiclesAfterAsync(new { Roles = Roles.Mechanic });
        var roleTaken = await OpenVehiclesAfterAsync(new { Roles = Roles.Customer });
        var deactivated = await OpenVehiclesAfterAsync(new { IsDeactivated = true });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(roleGiven.Status, Is.EqualTo(HttpStatusCode.OK), "without another login");
            Assert.That(roleGiven.SetCookies, Has.None.StartsWith("GarageBuddy-"), "a page that arrives after a logout must not log the person in again");
            Assert.That(roleTaken.Location, Does.Contain("/Home/Error/403"));
            Assert.That(deactivated.Location, Does.Contain("/Account/Login"));
        }

        async Task<PageResponse> OpenVehiclesAfterAsync(object change)
        {
            await administrator.SubmitAsync(editPath, change);
            Clock.Advance(TimeSpan.FromSeconds(1));
            return await person.GetAsync("/Admin/Vehicle");
        }
    }

    [Test]
    public async Task ChangePassword_OtherDevices_AreLoggedOut()
    {
        var email = await CreateUserAsync(Roles.Mechanic);
        using var here = await LogInAsync(email);
        using var elsewhere = await LogInAsync(email);

        var refused = await here.SubmitAsync("/Account/ChangePassword", new { CurrentPassword = "not this one", Password = NewPassword, ConfirmPassword = NewPassword });
        await here.SubmitAsync("/Account/ChangePassword", new { CurrentPassword = Password, Password = NewPassword, ConfirmPassword = NewPassword });
        Clock.Advance(TimeSpan.FromSeconds(1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(refused.Text, Does.Contain("Incorrect password."));
            Assert.That((await here.GetAsync("/Admin/Vehicle")).Status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That((await elsewhere.GetAsync("/Admin/Vehicle")).Location, Does.Contain("/Account/Login"));
        }
    }

    [Test]
    public async Task Logout_PageOpenedAfterwards_AsksForTheLogin()
    {
        using var administrator = await LogInAsAdministratorAsync();

        await administrator.SubmitAsync("/Account/Logout", new { }, from: "/Admin/Customer/Create");

        Assert.That((await administrator.GetAsync("/Admin/Customer")).Location, Does.Contain("/Account/Login"));
    }

    // Installed with Docker, every garage has the same address for its database, so only the data folder can tell them apart.
    [Test]
    public async Task LoginCookie_UsedInAnotherGarage_IsRefused()
    {
        await using var otherApp = StartSiteApp(["--DataFolder", Path.Combine(DataFolder, "other"), .. DatabaseArguments]);
        using var here = await LogInAsAdministratorAsync();
        using var there = new Browser(otherApp.Server);
        await there.LogInAsync(AdminEmail, Password);
        var (cookieFromHere, cookieFromThere) = (GetLoginCookie(here), GetLoginCookie(there));

        cookieFromThere.Value = cookieFromHere.Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cookieFromHere.Name, Is.Not.EqualTo(cookieFromThere.Name), "otherwise two garages on one computer log each other out");
            Assert.That((await there.GetAsync("/Admin/Customer")).Location, Does.Contain("/Account/Login"));
        }

        static Cookie GetLoginCookie(Browser browser) => browser.Cookies.Single(c => c.Name.StartsWith("GarageBuddy-", StringComparison.Ordinal));
    }

    [Test]
    public async Task Form_SentFromAnotherSite_IsRefused()
    {
        using var administrator = await LogInAsAdministratorAsync();

        var page = await administrator.PostAsync("/Admin/Customer/Create", [new("Name", "Without the token of the form")]);

        Assert.That(page.Status, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
