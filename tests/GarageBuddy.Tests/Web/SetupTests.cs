using System.Net;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Tests.Support;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;

namespace GarageBuddy.Tests.Web;

/// <summary>The setup in the browser, from the code to the first login. Every test begins without a database and without settings.</summary>
[TestFixture(DatabaseProvider.PostgreSql)]
[TestFixture(DatabaseProvider.SqlServer)]
public sealed class SetupTests(DatabaseProvider provider) : WebTestBase(provider)
{
    private const string Code = "ABCD-EFGH-JKLM";

    private static object Garage => new
    {
        GarageName = "Сервиз Иванов",
        Email,
        Password,
        PasswordAgain = Password,
        PublicUrl = Address,
        LoadCatalogue = false,
    };

    private string SettingsFile => Path.Combine(DataFolder, "settings.json");

    [TearDown]
    public async Task ForgetAsync()
    {
        await TestServers.DropAsync(Database);
        File.Delete(SettingsFile);
    }

    [Test]
    [MaxTime(30_000)] // A wrong password has to be reported at once, and the client of a database likes to repeat it for a minute.
    public async Task From_an_empty_server_to_the_first_login()
    {
        await using (var setup = await StartSetupAsync())
        {
            using var browser = new Browser(setup.GetTestServer());

            Assert.That((await browser.GetAsync("/")).Location, Is.EqualTo("/Setup/Index"));
            Assert.That((await browser.SubmitAsync("/Setup/Code", new { code = "abcdefghjklm" }, from: "/Setup/Index")).Location, Is.EqualTo("/Setup/ChooseDatabase"));
            Assert.That((await browser.SubmitAsync("/Setup/ChooseDatabase", DatabaseFields(password: "wrong"))).Text, Does.Contain("The server refused the user name or the password."));
            Assert.That((await browser.SubmitAsync("/Setup/ChooseDatabase", DatabaseFields())).Location, Is.EqualTo("/Setup/CreateGarage"));

            // A double click: the second one waits for the first and gets the same answer.
            foreach (var done in await Task.WhenAll(browser.SubmitAsync("/Setup/CreateGarage", Garage), browser.SubmitAsync("/Setup/CreateGarage", Garage)))
            {
                Assert.That(done.Document.QuerySelector("#login")?.GetAttribute("href"), Is.EqualTo(Address + "/Account/Login"));
                Assert.That(done.Html, Does.Not.Contain("setupDone.js"), "the chosen address is not this one, so the page does not go on by itself");
            }
        }

        // From here on only the file written by the setup says where the database is.
        await using var garage = await OpenGarageAsync();
        using var visitor = new Browser(garage.GetTestServer());

        // Whoever refreshes the last page of the setup is asked to log in and would be sent back to it.
        Assert.That((await visitor.LogInAsync(Email, Password, returnUrl: "/Setup/CreateGarage")).Location, Is.EqualTo("/Account/Start"));
        Assert.That((await visitor.GetAsync("/Setup")).Status, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await visitor.GetAsync("/Setup/CreateGarage")).Status, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task A_garage_whose_settings_were_lost_is_found_again()
    {
        await (await OpenGarageAsync([.. ThisDatabase(), .. Administrator()])).DisposeAsync();

        await using (var setup = await StartSetupAsync())
        {
            using var browser = await PastTheCodeAsync(setup);
            var done = await browser.SubmitAsync("/Setup/ChooseDatabase", DatabaseFields());
            Assert.That(done.Text, Does.Contain("The garage is ready"), "it already has an administrator, so nobody can become another one");
        }

        await using var garage = await OpenGarageAsync();
    }

    [Test]
    public async Task A_database_given_from_outside_is_not_asked_for_and_not_written_down()
    {
        await using var setup = await StartSetupAsync(ThisDatabase());
        using var browser = await PastTheCodeAsync(setup);

        Assert.That((await browser.GetAsync("/Setup")).Location, Is.EqualTo("/Setup/CreateGarage"));
        Assert.That((await browser.GetAsync("/Setup/ChooseDatabase")).Location, Is.EqualTo("/Setup/CreateGarage"));
        Assert.That((await browser.GetAsync("/Setup/CreateGarage")).Document.QuerySelector("#LoadCatalogue:checked"), Is.Not.Null, "the brands and models come unless they are refused");
        await browser.SubmitAsync("/Setup/CreateGarage", Garage);

        Assert.That(await File.ReadAllTextAsync(SettingsFile), Does.Contain(Address).And.Not.Contain("Database"));
    }

    [Test]
    public async Task An_interrupted_setup_goes_on_and_forgets_nothing()
    {
        await using (var first = await StartSetupAsync())
        {
            using var browser = await PastTheCodeAsync(first);
            await browser.SubmitAsync("/Setup/ChooseDatabase", DatabaseFields());

            var refused = await browser.SubmitAsync("/Setup/CreateGarage", new { GarageName = "Garage 7", Email, Password = "password1234", PasswordAgain = "password1234" });

            Assert.That(refused.Document.QuerySelector("[data-valmsg-for=Password]")!.TextContent, Does.Contain("This password is easy to guess."), "next to the field");
            Assert.That(refused.Html, Does.Contain("Garage 7").And.Not.Contain("password1234"), "the rest stays filled in, but a password never comes back in a page");
        }

        // Meanwhile someone adds the mail server by hand and does not care about capital letters.
        var settings = (await File.ReadAllTextAsync(SettingsFile)).Replace("\"Site\"", "\"site\"").Replace("\"PublicUrl\"", "\"publicUrl\"");
        await File.WriteAllTextAsync(SettingsFile, settings.TrimEnd()[..^1] + """, "mail": { "host": "mail.example.com", "from": "garage@example.com" } }""");

        await using (var second = await StartSetupAsync())
        {
            using var browser = await PastTheCodeAsync(second);
            Assert.That((await browser.GetAsync("/Setup")).Location, Is.EqualTo("/Setup/CreateGarage"), "the database is already chosen");
            await browser.SubmitAsync("/Setup/CreateGarage", Garage);
        }

        await using var garage = await OpenGarageAsync();
        Assert.That(garage.Configuration["Mail:Host"], Is.EqualTo("mail.example.com"));
    }

    private async Task<WebApplication> StartSetupAsync(params string[] args)
    {
        var setup = BuildSetup(["--Setup:Code", Code, .. args]);
        await setup.StartAsync();
        return setup;
    }

    private static async Task<Browser> PastTheCodeAsync(WebApplication setup)
    {
        var browser = new Browser(setup.GetTestServer());
        await browser.SubmitAsync("/Setup/Code", new { code = Code }, from: "/Setup");
        return browser;
    }

    // The setup asks for separate fields, the tests know a whole connection string.
    private object DatabaseFields(string? password = null)
    {
        var parts = new System.Data.Common.DbConnectionStringBuilder { ConnectionString = Database.ConnectionString };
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
