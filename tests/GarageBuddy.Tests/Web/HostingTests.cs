using System.Net;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Tests.Support;
using GarageBuddy.Web.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Tests.Web;

/// <summary>Before there is a garage: the setup code, the data folder and the settings. No database is touched here.</summary>
public sealed class HostingTests() : WebTestBase(DatabaseProvider.PostgreSql)
{
    private const string Code = "ABCD-EFGH-JKLM";

    [Test]
    public async Task Without_the_setup_code_no_step_opens()
    {
        await using var setup = await StartSetupAsync(Code, ThisDatabase());
        using var stranger = new Browser(setup.GetTestServer());

        // The token of the first page is not a secret, everyone who opens the site has it.
        var token = (await stranger.GetAsync("/Setup")).Document.QuerySelector("[name=__RequestVerificationToken]")!.GetAttribute("value");
        foreach (var step in new[] { "/Setup/ChooseDatabase", "/Setup/CreateGarage" })
        {
            Assert.That((await stranger.GetAsync(step)).Location, Is.EqualTo("/Setup"), step);
            Assert.That((await stranger.PostAsync(step, [new("__RequestVerificationToken", token)])).Location, Is.EqualTo("/Setup"), step);
        }
    }

    [TestCase("1234")]
    [TestCase("----")]
    public async Task A_setup_code_that_is_easy_to_guess_is_not_used(string code)
    {
        await using var setup = await StartSetupAsync(code);
        using var browser = new Browser(setup.GetTestServer());

        Assert.That((await TryAsync(browser, code)).Text, Does.Contain("This is not the code."));
        Assert.That((await TryAsync(browser, "")).Text, Does.Contain("This is not the code."));
    }

    [TestCase("10.0.0.0/8", HttpStatusCode.Redirect, TestName = "Behind_a_known_proxy_every_visitor_has_ten_tries")]
    [TestCase("192.0.2.1", HttpStatusCode.TooManyRequests, TestName = "Pretending_to_be_someone_else_gives_no_new_tries")]
    public async Task Ten_wrong_codes_and_no_more(string trustedProxy, HttpStatusCode anotherVisitor)
    {
        await using var setup = await StartSetupAsync(Code, "--Site:TrustedProxies:0", trustedProxy);
        using var proxy = new Browser(setup.GetTestServer());

        proxy.SpeakFor("203.0.113.1");
        for (var i = 0; i < 10; i++)
        {
            Assert.That((await TryAsync(proxy, "WRONG")).Text, Does.Contain("This is not the code."));
        }

        Assert.That((await TryAsync(proxy, Code)).Status, Is.EqualTo(HttpStatusCode.TooManyRequests), "even the right one is too late");
        proxy.SpeakFor("203.0.113.2");
        Assert.That((await TryAsync(proxy, Code)).Status, Is.EqualTo(anotherVisitor));
    }

    [TestCase("--Site:TrustedProxies:0", "my-proxy", "Site__TrustedProxies__0")]
    [TestCase("--Site:TrustedProxies", "172.16.0.0/12", "Site__TrustedProxies__0")]
    [TestCase("--Site:PublicUrl", "garage.example.com", "Site__PublicUrl")]
    [TestCase("--Backup:Reminder", "no", "'no' at 'Backup:Reminder'")]
    [TestCase("--Mail:Port", "smtp", "'smtp' at 'Mail:Port'")]
    [TestCase("--Mail:Port", "0", "Mail__Port")]
    [TestCase("--Mail:Host", "mail.example.com", "Mail__From")]
    public void A_wrong_setting_is_named_on_start(string setting, string mistake, string name)
    {
        Assert.That(CheckAsync, Throws.TypeOf<OptionsValidationException>().With.Message.Contains(name));

        async Task CheckAsync()
        {
            await using var garage = BuildGarage(setting, mistake);
            await garage.CheckSettingsAsync();
        }
    }

    [Test]
    public void One_home_is_one_place()
    {
        Assert.That(GetKey("2001:db8:1:2:aaaa::1"), Is.EqualTo(GetKey("2001:db8:1:2:bbbb::2")));
        Assert.That(GetKey("2001:db8:1:2::1"), Is.Not.EqualTo(GetKey("2001:db8:1:3::1")));
        Assert.That(GetKey("::ffff:203.0.113.7"), Is.EqualTo(GetKey("203.0.113.7")).And.Not.EqualTo(GetKey("203.0.113.8")));

        static string GetKey(string address) => ClientNetwork.GetKey(new DefaultHttpContext { Connection = { RemoteIpAddress = IPAddress.Parse(address) } });
    }

    [Test]
    public async Task What_is_given_on_start_is_stronger_than_the_file_of_the_setup()
    {
        var folder = Directory.CreateDirectory(Path.Combine(DataFolder, "with-settings")).FullName;
        await File.WriteAllTextAsync(Path.Combine(folder, "settings.json"), """{ "Site": { "PublicUrl": "http://file" }, "AllowedHosts": "file" }""");

        await using var garage = BuildGarage("--DataFolder", folder, "--Site:PublicUrl", "http://command");

        Assert.That(garage.Configuration["Site:PublicUrl"], Is.EqualTo("http://command"));
        Assert.That(garage.Configuration["AllowedHosts"], Is.EqualTo("file"), "and the file is stronger than appsettings.json");
    }

    [Test]
    public async Task Only_the_program_can_read_its_folder()
    {
        var folder = new DirectoryInfo(Path.Combine(DataFolder, "new"));
        await using var setup = BuildSetup("--DataFolder", folder.FullName);

        if (OperatingSystem.IsWindows())
        {
            Assert.That(folder.GetAccessControl().AreAccessRulesProtected, Is.True, "nothing comes from the folder above");
        }
        else
        {
            Assert.That(folder.UnixFileMode, Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute));
        }
    }

    private async Task<WebApplication> StartSetupAsync(string code, params string[] args)
    {
        var setup = BuildSetup(["--Setup:Code", code, .. args]);
        await setup.StartAsync();
        return setup;
    }

    private static Task<Page> TryAsync(Browser browser, string code) => browser.SubmitAsync("/Setup/Code", new { code }, from: "/Setup");
}
