using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Tests.Support;
using GarageBuddy.Web.Mail;
using Microsoft.AspNetCore.TestHost;

namespace GarageBuddy.Tests.Web;

/// <summary>Who gets in, what they may open and what a stranger cannot do. It is the same on both databases, so one is enough.</summary>
public sealed class SecurityTests() : SiteTestBase(DatabaseProvider.PostgreSql)
{
    private const string Another = "zelena kotva 19 mart";
    private const string Wrong = "The e-mail or the password is wrong.";

    [Test]
    public void Only_these_pages_are_open_to_everyone()
    {
        var open = Pages().Where(p => p.IsOpen).Select(p => $"{p.Controller}.{p.Action}").Distinct();

        Assert.That(open, Is.EquivalentTo(["Home.Index", "Home.Privacy", "Home.Error", "Account.Login", "Account.ForgotPassword", "Account.ResetPassword"]));
    }

    [Test]
    public async Task A_visitor_sees_the_login_instead_of_any_closed_page()
    {
        using var visitor = CreateBrowser();

        foreach (var page in Pages().Where(p => !p.IsOpen))
        {
            Assert.That((await page.OpenAsync(visitor)).Location, Does.StartWith("http://localhost/Account/Login?ReturnUrl="), page.Path);
        }
    }

    [TestCase(Roles.Manager, "/Admin", "Account, Brand, BrandModel, Customer, DriveType, FuelType, Garage, GearboxType, Vehicle")]
    [TestCase(Roles.Mechanic, "/Admin", "Account, Brand, BrandModel, Customer, Vehicle")]
    [TestCase(Roles.User, "/", "Account")]
    public async Task Everyone_opens_only_what_their_role_allows(string role, string start, string allowed)
    {
        using var person = await LoggedInAsync(await CreateUserAsync(role));

        var opened = new HashSet<string>();
        foreach (var page in Pages().Where(p => !p.IsOpen))
        {
            if ((await page.OpenAsync(person)).Location?.Contains("/Home/Error/403") != true)
            {
                opened.Add(page.Controller);
            }
        }

        Assert.That(opened, Is.EquivalentTo(allowed.Split(", ")));
        Assert.That((await person.GetAsync("/Account/Start")).Location, Is.EqualTo(start), "where the login leads");
    }

    [TestCase("/Admin/Vehicle?page=2", "/Admin/Vehicle?page=2")]
    [TestCase("https://evil.example.com/", "/Account/Start")]
    [TestCase("//evil.example.com", "/Account/Start")]
    public async Task A_login_never_leads_to_another_site(string asked, string expected)
    {
        using var browser = CreateBrowser();

        Assert.That((await browser.LogInAsync(Email, Password, asked)).Location, Is.EqualTo(expected));
        Assert.That((await browser.GetAsync($"/Account/Login?returnUrl={Uri.EscapeDataString(asked)}")).Location, Is.EqualTo(expected), "already logged in");
    }

    [Test]
    public async Task After_five_wrong_passwords_a_stranger_waits_ten_minutes_and_the_owner_does_not()
    {
        var email = await CreateUserAsync(Roles.Mechanic);
        using var stranger = CreateBrowser();
        using var owner = CreateBrowser();

        await TryAsync(stranger, times: 5);
        var stopped = await stranger.LogInAsync(email, Password);
        var unknown = await stranger.LogInAsync("nobody@example.com", Password);
        await TryAsync(owner, times: 4);
        var elsewhere = await owner.LogInAsync(email, Password);
        await LogOutAsync(owner);
        await TryAsync(owner, times: 1);
        var again = await owner.LogInAsync(email, Password);
        Clock.Move(TimeSpan.FromMinutes(10));
        var later = await stranger.LogInAsync(email, Password);

        Assert.That(stopped.Text, Does.Contain(Wrong), "even the right password does not help there");
        Assert.That(stopped.Text, Is.EqualTo(unknown.Text), "the answer must not tell who has an account");
        Assert.That(elsewhere.Location, Is.EqualTo("/Account/Start"));
        Assert.That(again.Location, Is.EqualTo("/Account/Start"), "a right password forgets the wrong ones before it");
        Assert.That(later.Location, Is.EqualTo("/Account/Start"));

        async Task TryAsync(Browser browser, int times)
        {
            for (var i = 0; i < times; i++)
            {
                Assert.That((await browser.LogInAsync(email, "wrong password here")).Text, Does.Contain(Wrong));
            }
        }
    }

    [Test]
    public async Task One_address_cannot_try_many_accounts()
    {
        using var stranger = CreateBrowser();
        for (var i = 0; i < 10; i++)
        {
            Assert.That((await stranger.LogInAsync($"guess{i}@example.com", Password)).Text, Does.Contain(Wrong));
        }

        Assert.That((await stranger.LogInAsync(Email, Password)).Text, Does.Contain("Too many tries."));
        foreach (var secret in new[] { "Login", "ForgotPassword", "ResetPassword", "Index" })
        {
            Assert.That((await stranger.PostAsync($"/Account/{secret}", [])).Status, Is.EqualTo(HttpStatusCode.TooManyRequests), secret);
        }
    }

    [Test]
    public async Task A_forgotten_password_is_changed_through_the_mail()
    {
        var email = await CreateUserAsync(Roles.Mechanic);

        // The address of the request is a false one, as in an attack that wants the link to lead elsewhere.
        using var browser = new Browser(Site.GetTestServer(), "http://evil.example.com/");
        var known = await browser.SubmitAsync("/Account/ForgotPassword", new { Email = email.ToUpperInvariant() });
        var unknown = await browser.SubmitAsync("/Account/ForgotPassword", new { Email = "nobody@example.com" });
        Assert.That(() => Mails.To(email).Count, Is.EqualTo(1).After(10_000, 50), "it is sent in the background");

        var link = new HtmlParser().ParseDocument(Mails.To(email)[0].Html).QuerySelector("a")!.GetAttribute("href")!;
        var changed = await ChooseAnotherPasswordAsync(browser, link);
        var login = await browser.LogInAsync(email, Another);

        Assert.That(link, Does.StartWith(Address + "/Account/ResetPassword?"));
        Assert.That(known.Text, Is.EqualTo(unknown.Text), "the answer must not tell who has an account");
        Assert.That(Mails.To("nobody@example.com"), Is.Empty);
        Assert.That(changed.Location, Is.EqualTo("/Account/Login"));
        Assert.That(login.Location, Is.EqualTo("/Account/Start"));
    }

    [Test]
    public async Task A_second_mail_waits_five_minutes_unless_the_first_was_not_sent()
    {
        var email = await CreateUserAsync(Roles.Mechanic);
        var sender = Site.Services.GetRequiredService<PasswordResetSender>();

        Mails.IsBroken = true;
        sender.Enqueue(email);
        Assert.That(() => Mails.Failures, Is.EqualTo(1).After(10_000, 50));
        Mails.IsBroken = false;

        await AskAsync(email, email.ToUpperInvariant(), email);
        Assert.That(Mails.To(email), Has.Exactly(1).Items, "more would only fill the box");

        Clock.Move(TimeSpan.FromMinutes(5));
        await AskAsync(email);
        Assert.That(Mails.To(email), Has.Exactly(2).Items);

        // They are sent one after another, so when somebody else's has come, these are over too.
        async Task AskAsync(params string[] emails)
        {
            var last = await CreateUserAsync(Roles.Mechanic);
            foreach (var next in emails.Append(last))
            {
                sender.Enqueue(next);
            }

            Assert.That(() => Mails.To(last).Count, Is.EqualTo(1).After(10_000, 50));
        }
    }

    [Test]
    public async Task Without_a_mail_server_nobody_is_told_to_wait_for_a_mail()
    {
        using var browser = CreateBrowser();
        var form = await browser.GetAsync("/Account/ForgotPassword");

        Mails.IsConfigured = false;
        var instead = await browser.GetAsync("/Account/ForgotPassword");
        Mails.IsConfigured = true;

        Assert.That(form.Document.Forms, Is.Not.Empty);
        Assert.That(instead.Document.Forms, Is.Empty);
        Assert.That(instead.Text, Does.Contain("Ask its administrator"));
    }

    [Test]
    public async Task Fifty_wrong_passwords_lock_the_account_and_a_link_from_the_command_line_opens_it()
    {
        var email = await CreateUserAsync(Roles.Mechanic);
        await using var scope = Site.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DbContext>().Set<User>().Where(u => u.Email == email)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.AccessFailedCount, 45));
        using var browser = CreateBrowser();
        using var elsewhere = CreateBrowser();
        for (var i = 0; i < 5; i++)
        {
            await browser.LogInAsync(email, "wrong password here");
        }

        Assert.That((await elsewhere.LogInAsync(email, Password)).Text, Does.Contain(Wrong), "locked for everyone");

        // The command is another run of the program with the same database and data folder.
        await using var command = BuildGarage([.. ThisDatabase(), "--Site:PublicUrl", Address]);
        var link = await command.Services.GetRequiredService<PasswordResetMail>().CreateLinkAsync(email);
        await ChooseAnotherPasswordAsync(browser, link!.Url);

        Assert.That((await browser.LogInAsync(email, Another)).Location, Is.EqualTo("/Account/Start"));
    }

    [Test]
    public async Task What_the_administrator_changes_works_in_an_open_session_from_the_next_click()
    {
        var email = await CreateUserAsync(Roles.User);
        using var person = await LoggedInAsync(email);
        using var boss = await BossAsync();

        var given = await AfterAsync(new { Roles = Roles.Mechanic });
        var taken = await AfterAsync(new { Roles = Roles.User });
        var closed = await AfterAsync(new { IsDeactivated = true });

        Assert.That(given.Status, Is.EqualTo(HttpStatusCode.OK), "without another login");
        Assert.That(given.Cookies, Has.None.StartsWith("GarageBuddy-"), "a page that arrives after a logout must not log the person in again");
        Assert.That(taken.Location, Does.Contain("/Home/Error/403"));
        Assert.That(closed.Location, Does.Contain("/Account/Login"));
        Assert.That((await UserRowAsync()).TextContent, Does.Contain("Deactivated").And.Contain(Roles.User), "the form sends the role back too");
        Assert.That((await person.LogInAsync(email, Password)).Text, Does.Contain(Wrong), "the same answer as for a wrong password");

        async Task<Page> AfterAsync(object change)
        {
            await boss.SubmitAsync((await UserRowAsync()).QuerySelector("a")!.GetAttribute("href")!, change);
            Clock.Move(TimeSpan.FromSeconds(1));
            return await person.GetAsync("/Admin/Vehicle");
        }

        async Task<IElement> UserRowAsync() =>
            (await boss.GetAsync("/Admin/User")).Document.QuerySelectorAll("tr").Single(row => row.TextContent.Contains(email));
    }

    [Test]
    public async Task A_new_password_closes_the_sessions_on_other_devices()
    {
        var email = await CreateUserAsync(Roles.Mechanic);
        using var here = await LoggedInAsync(email);
        using var elsewhere = await LoggedInAsync(email);

        var refused = await here.SubmitAsync("/Account/Index", new { CurrentPassword = "not this one", Password = Another, PasswordAgain = Another });
        var changed = await here.SubmitAsync("/Account/Index", new { CurrentPassword = Password, Password = Another, PasswordAgain = Another });
        Clock.Move(TimeSpan.FromSeconds(1));

        Assert.That(refused.Text, Does.Contain("Incorrect password."));
        Assert.That(changed.Location, Is.EqualTo("/Account"));
        Assert.That((await here.GetAsync("/Admin/Vehicle")).Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await elsewhere.GetAsync("/Admin/Vehicle")).Location, Does.Contain("/Account/Login"));
    }

    [Test]
    public async Task After_logging_out_the_pages_are_closed()
    {
        using var boss = await BossAsync();

        await LogOutAsync(boss);

        Assert.That((await boss.GetAsync("/Admin/Customer")).Location, Does.Contain("/Account/Login"));
    }

    [Test]
    public async Task A_login_in_one_garage_does_not_open_another()
    {
        // Installed with Docker, every garage has the same address for its database, so only the folder can tell them apart.
        var otherFolder = DataFolder + "-other";
        try
        {
            await using var other = await OpenGarageAsync(["--DataFolder", otherFolder, .. ThisDatabase()]);
            using var boss = await BossAsync();
            using var thief = new Browser(other.GetTestServer());
            await thief.LogInAsync(Email, Password);
            Assert.That((await thief.GetAsync("/Admin/Customer")).Status, Is.EqualTo(HttpStatusCode.OK));
            var (mine, theirs) = (LoginOf(boss), LoginOf(thief));

            theirs.Value = mine.Value;

            Assert.That(mine.Name, Is.Not.EqualTo(theirs.Name), "otherwise two garages on one computer log each other out");
            Assert.That((await thief.GetAsync("/Admin/Customer")).Location, Does.Contain("/Account/Login"));
        }
        finally
        {
            Directory.Delete(otherFolder, recursive: true);
        }
    }

    [Test]
    public async Task A_form_without_its_token_is_refused()
    {
        using var boss = await BossAsync();

        var page = await boss.PostAsync("/Admin/Customer/Create", [new("Name", "Чужд сайт")]);

        Assert.That(page.Status, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(page.Text, Does.Contain("Go back, refresh it and try again."));
    }

    [Test]
    public async Task Pages_carry_the_rules_for_the_browser()
    {
        using var boss = await BossAsync();

        var page = await boss.GetAsync("/Admin/Customer");
        var data = await boss.GetAsync("/Admin/Brand/List");

        Assert.Multiple(() =>
        {
            Assert.That(page.Header("Content-Security-Policy"), Does.Contain("script-src 'self';").And.Contain("frame-ancestors 'none'"));
            Assert.That(page.Header("X-Content-Type-Options"), Is.EqualTo("nosniff"));
            Assert.That(page.Header("Cache-Control"), Does.Contain("no-store"));
            Assert.That(data.Header("Cache-Control"), Is.EqualTo("no-store"), "a page with a form gets it anyway, this one only from us");
            Assert.That(page.Header("Strict-Transport-Security"), Is.Null, "this site is not on https");
            Assert.That(page.Document.Scripts.Where(s => s.Source is null), Is.Empty, "a script inside the page would not run");
            Assert.That(page.Document.All.SelectMany(e => e.Attributes).Where(a => a.Name.StartsWith("on", StringComparison.Ordinal)), Is.Empty, "neither would one in an attribute");
            Assert.That(LoginOf(boss).HttpOnly, Is.True);
        });
    }

    [Test]
    public async Task Over_https_the_cookies_never_travel_in_the_open()
    {
        await using var secure = BuildGarage([.. ThisDatabase(), "--Site:PublicUrl", "https://garage.example.com"]);
        await secure.StartAsync();
        using var browser = new Browser(secure.GetTestServer(), "https://garage.example.com/");

        var form = await browser.GetAsync("/Account/Login");
        var login = await browser.LogInAsync(Email, Password);
        string[] cookies = [.. form.Cookies, .. login.Cookies];

        Assert.That(cookies, Has.Some.StartsWith("__Host-GarageBuddy-").And.Some.Contains("Antiforgery"));
        Assert.That(cookies, Is.All.Contains("secure").And.All.Contains("httponly").And.All.Contains("samesite="));
        Assert.That(form.Header("Strict-Transport-Security"), Is.EqualTo("max-age=31536000"));
    }

    [Test]
    public async Task Only_who_is_logged_in_sees_the_version()
    {
        using var visitor = CreateBrowser();
        using var boss = await BossAsync();

        Assert.That((await visitor.GetAsync("/Home/Privacy")).Text, Does.Contain("Privacy").And.Not.Match(@"GarageBuddy \d"));
        Assert.That((await boss.GetAsync("/Home/Privacy")).Text, Does.Match(@"GarageBuddy \d+\.\d+\.\d+"));
    }

    private static Task<Page> LogOutAsync(Browser browser) => browser.SubmitAsync("/Account/Logout", new { }, from: "/Admin/Customer/Create");

    private static Task<Page> ChooseAnotherPasswordAsync(Browser browser, string link) =>
        browser.SubmitAsync("/Account/ResetPassword", new { Password = Another, PasswordAgain = Another }, from: new Uri(link).PathAndQuery);

    private static Cookie LoginOf(Browser browser) => browser.Kept.Single(c => c.Name.StartsWith("GarageBuddy-", StringComparison.Ordinal));
}
