using System.Data.Common;
using GarageBuddy.IntegrationTests.Support;
using Microsoft.AspNetCore.TestHost;

namespace GarageBuddy.IntegrationTests.Web.Areas.Setup;

/// <summary>The setup in the browser, from the code to the first login. Every test begins without a database and without settings.</summary>
public sealed class SetupTests(DatabaseProvider provider) : EmptyServerTestBase(provider)
{
    private static object GarageFields { get; } = new
    {
        GarageName = "Сервиз Иванов",
        Email = AdminEmail,
        Password,
        ConfirmPassword = Password,
        PublicUrl,
        LoadCatalogue = false,
    };

    private string SettingsFile => Path.Combine(DataFolder, "settings.json");

    [TearDown]
    public void DeleteSettings() => File.Delete(SettingsFile);

    [Test]
    [MaxTime(30_000)] // A wrong password has to be reported at once, and the client of a database likes to repeat it for a minute.
    public async Task Setup_EmptyServer_LeadsFromTheCodeToTheFirstLogin()
    {
        await using (var setup = await StartSetupAppAsync())
        {
            using var browser = new Browser(setup.GetTestServer());
            Assert.That((await browser.GetAsync("/")).Location, Is.EqualTo("/Setup/Index"));
            var typedCode = GetSetupCode(setup).ToLowerInvariant().Insert(4, "-");
            Assert.That((await browser.EnterSetupCodeAsync(typedCode)).Location, Is.EqualTo("/Setup/ChooseDatabase"));

            var wrongPassword = await browser.SubmitAsync("/Setup/ChooseDatabase", GetDatabaseFields(password: "wrong"));
            Assert.That(wrongPassword.Text, Does.Contain("The server refused the user name or the password."));

            var databaseChosen = await browser.SubmitAsync("/Setup/ChooseDatabase", GetDatabaseFields());
            Assert.That(databaseChosen.Location, Is.EqualTo("/Setup/CreateGarage"));

            // A double click: the second one waits for the first and gets the same answer.
            foreach (var done in await Task.WhenAll(browser.SubmitAsync("/Setup/CreateGarage", GarageFields), browser.SubmitAsync("/Setup/CreateGarage", GarageFields)))
            {
                Assert.That(done.Document.QuerySelector("#login")?.GetAttribute("href"), Is.EqualTo(PublicUrl + "/Account/Login"));
            }
        }

        // From here on only the file written by the setup says where the database is.
        await using var site = StartSiteApp();
        using var visitor = new Browser(site.Server);

        // Whoever refreshes the last page of the setup is asked to log in and would be sent back to it.
        var login = await visitor.LogInAsync(AdminEmail, Password, returnUrl: "/Setup/CreateGarage");
        Assert.That(login.Location, Is.EqualTo("/Account/AfterLogin"));
    }

    [Test]
    public async Task Setup_DatabaseOfAGarageThatLostItsSettings_FindsItAgain()
    {
        await StartSiteApp([.. DatabaseArguments, .. SetupArguments]).DisposeAsync();
        await File.WriteAllTextAsync(SettingsFile, """{ "mail": { "host": "mail.example.com", "from": "garage@example.com" } }""");

        await using (var setup = await StartSetupAppAsync())
        {
            using var browser = new Browser(setup.GetTestServer());
            await browser.EnterSetupCodeAsync(GetSetupCode(setup));

            await using (File.Open(SettingsFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                var refused = await browser.SubmitAsync("/Setup/ChooseDatabase", GetDatabaseFields());
                Assert.That(refused.Text, Does.Contain("The settings cannot be written in"), "another program holds the file");
            }

            var done = await browser.SubmitAsync("/Setup/ChooseDatabase", GetDatabaseFields());
            Assert.That(done.Text, Does.Contain("The garage is ready"), "it already has an administrator, so nobody can become another one");
        }

        Assert.That(await File.ReadAllTextAsync(SettingsFile), Does.Contain("mail.example.com"), "what was written by hand stays");
        await using var site = StartSiteApp();
    }

    [Test]
    public async Task Setup_InterruptedAndStartedAgain_GoesOnWithTheChosenDatabase()
    {
        await using (var first = await StartSetupAppAsync())
        {
            using var browser = new Browser(first.GetTestServer());
            await browser.EnterSetupCodeAsync(GetSetupCode(first));
            await browser.SubmitAsync("/Setup/ChooseDatabase", GetDatabaseFields());

            var refused = await browser.SubmitAsync("/Setup/CreateGarage", new { GarageName = "Garage 7", Email = AdminEmail, Password = "password1234", ConfirmPassword = "password1234" });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(refused.Document.QuerySelector("[data-valmsg-for=Password]")!.TextContent, Does.Contain("This password is easy to guess."), "next to the field");
                Assert.That(refused.Html, Does.Contain("Garage 7").And.Not.Contain("password1234"), "the rest stays filled in, but a password never comes back in a page");
            }
        }

        await using var second = await StartSetupAppAsync();
        using var later = new Browser(second.GetTestServer());
        Assert.That((await later.EnterSetupCodeAsync(GetSetupCode(second))).Location, Is.EqualTo("/Setup/CreateGarage"));

        var done = await later.SubmitAsync("/Setup/CreateGarage", GarageFields);
        Assert.That(done.Text, Does.Contain("The garage is ready"));
    }

    // The setup asks for separate fields, the tests know a whole connection string.
    private object GetDatabaseFields(string? password = null)
    {
        var parts = new DbConnectionStringBuilder { ConnectionString = Database.ConnectionString };
        var server = Provider == DatabaseProvider.PostgreSql ? $"{parts["Host"]},{parts["Port"]}" : (string)parts["Data Source"];
        return new
        {
            Provider,
            Host = server.Split(',')[0],
            Port = server.Split(',')[1],
            Name = (string)parts[Provider == DatabaseProvider.PostgreSql ? "Database" : "Initial Catalog"],
            User = (string)parts[Provider == DatabaseProvider.PostgreSql ? "Username" : "User ID"],
            Password = password ?? (string)parts["Password"],
            TrustServerCertificate = true,
        };
    }
}
