using System.Net;

using GarageBuddy.Web;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;

namespace GarageBuddy.Tests.Web;

public sealed class SetupTests(DatabaseProvider provider) : WebTests(provider)
{
    private const string Code = "ABCD-EFGH-JKLM";
    private const string Address = "http://garage.example.com";

    private static object Garage => new
    {
        GarageName = "Сервиз Иванов",
        Email,
        Password,
        PasswordAgain = Password,
        PublicUrl = Address,
        LoadCatalogue = false,
    };

    [TearDown]
    public async Task ForgetAsync()
    {
        await TestServers.DropAsync(Database);
        File.Delete(Path.Combine(DataFolder, "settings.json"));
    }

    [Test]
    public async Task From_an_empty_server_to_the_first_login()
    {
        await using (var setup = await StartSetupAsync())
        {
            using var browser = new Browser(setup.GetTestServer());

            Assert.That((await browser.GetAsync("/")).Location, Is.EqualTo("/Setup/Index"));
            Assert.That((await browser.SubmitAsync("/Setup/Code", new { code = "abcdefghjklm" }, from: "/Setup/Index")).Location, Is.EqualTo("/Setup/ChooseDatabase"));

            var wrong = await browser.SubmitAsync("/Setup/ChooseDatabase", DatabaseFields(password: "wrong"));
            Assert.That(wrong.Html, Does.Contain("The server refused the user name or the password."));

            Assert.That((await browser.SubmitAsync("/Setup/ChooseDatabase", DatabaseFields())).Location, Is.EqualTo("/Setup/CreateGarage"));
            Assert.That((await browser.SubmitAsync("/Setup/CreateGarage", Garage)).Status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(setup.Services.GetRequiredService<SetupSession>().IsCompleted, Is.True);
        }

        // From here on only the file written by the setup says where the database is.
        await using var garage = BuildGarage();
        Assert.That(await StartCheck.RunAsync(garage.Services, TimeSpan.Zero), Is.EqualTo(StartState.Ready));
        await garage.StartAsync();
        using var visitor = new Browser(garage.GetTestServer());

        Assert.That((await visitor.LogInAsync(Email, Password)).Location, Is.EqualTo("/"));
        Assert.That((await visitor.GetAsync("/Setup")).Status, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That((await visitor.GetAsync("/Setup/CreateGarage")).Status, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Without_the_code_no_step_opens()
    {
        await using var setup = await StartSetupAsync(ThisDatabase());
        using var stranger = new Browser(setup.GetTestServer());

        foreach (var step in new[] { "ChooseDatabase", "CreateGarage" })
        {
            Assert.That((await stranger.GetAsync($"/Setup/{step}")).Location, Is.EqualTo("/Setup"), step);
            Assert.That((await stranger.SubmitAsync($"/Setup/{step}", Garage, from: "/Setup")).Location, Is.EqualTo("/Setup"), step);
        }

        Assert.That((await DatabaseCheck.RunAsync(Database)).Value, Is.EqualTo(DatabaseState.Missing));
    }

    [Test]
    public async Task The_code_cannot_be_guessed_by_trying()
    {
        await using var setup = await StartSetupAsync();
        using var stranger = new Browser(setup.GetTestServer());

        for (var i = 0; i < 10; i++)
        {
            Assert.That((await stranger.SubmitAsync("/Setup/Code", new { code = $"WRONG{i}" }, from: "/Setup")).Html, Does.Contain("This is not the code."));
        }

        Assert.That((await stranger.SubmitAsync("/Setup/Code", new { code = Code }, from: "/Setup")).Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
    }

    [Test]
    public async Task A_database_given_from_outside_is_not_asked_for_and_not_written_down()
    {
        await using var setup = await StartSetupAsync(ThisDatabase());
        using var browser = new Browser(setup.GetTestServer());

        Assert.That((await browser.SubmitAsync("/Setup/Code", new { code = Code }, from: "/Setup")).Location, Is.EqualTo("/Setup/CreateGarage"));
        Assert.That((await browser.GetAsync("/Setup/ChooseDatabase")).Location, Is.EqualTo("/Setup/CreateGarage"));
        await browser.SubmitAsync("/Setup/CreateGarage", Garage);

        var settings = await File.ReadAllTextAsync(Path.Combine(DataFolder, "settings.json"));
        Assert.That(settings, Does.Contain(Address).And.Not.Contain("Database"));
    }

    [Test]
    public async Task A_wrong_answer_is_explained_and_the_rest_stays_filled_in()
    {
        await using var setup = await StartSetupAsync(ThisDatabase());
        using var browser = new Browser(setup.GetTestServer());
        await browser.SubmitAsync("/Setup/Code", new { code = Code }, from: "/Setup");

        var page = await browser.SubmitAsync("/Setup/CreateGarage", new { GarageName = "Garage 7", Email, Password = "password1234", PasswordAgain = "password1234", PublicUrl = Address });

        Assert.That(page.Html, Does.Contain("Garage 7").And.Contain("field-validation-error"));
        Assert.That(page.Html, Does.Not.Contain("password1234"), "a password never comes back in a page");
        Assert.That(setup.Services.GetRequiredService<SetupSession>().IsCompleted, Is.False);
    }

    private async Task<WebApplication> StartSetupAsync(params string[] args)
    {
        var setup = BuildSetup(["--Setup:Code", Code, .. args]);
        await setup.StartAsync();
        return setup;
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
