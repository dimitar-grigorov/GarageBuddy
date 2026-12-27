using System.Net;
using System.Text.RegularExpressions;

using GarageBuddy.Web;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;

namespace GarageBuddy.Tests.Web;

public sealed partial class GarageSiteTests(DatabaseProvider provider) : WebTests(provider)
{
    private const string Address = "http://garage.example.com";
    private const string Mechanic = "mechanic@example.com";

    private WebApplication site = null!;

    private TestServer Server => site.GetTestServer();

    [OneTimeSetUp]
    public async Task OpenAsync()
    {
        site = BuildGarage(change: null, [.. ThisDatabase(), .. Administrator(), "--Site:PublicUrl", Address]);
        Assert.That(await StartCheck.RunAsync(site.Services, TimeSpan.Zero), Is.EqualTo(StartState.Ready));
        await site.StartAsync();

        using var boss = await BossAsync();
        foreach (var email in new[] { Mechanic, "locked@example.com", "forgetful@example.com", "nomail@example.com" })
        {
            Assert.That((await boss.SubmitAsync("/Admin/User/Create", new { Email = email, Password, Roles = Roles.Mechanic })).Status, Is.EqualTo(HttpStatusCode.Redirect));
        }
    }

    [OneTimeTearDown]
    public async Task CloseAsync() => await site.DisposeAsync();

    [Test]
    public async Task A_visitor_sees_the_login_instead_of_any_closed_page()
    {
        using var visitor = new Browser(Server);

        var closed = Pages().Where(p => p.Metadata.GetMetadata<IAllowAnonymous>() is null).Select(PathOf).Distinct().ToList();

        Assert.That(closed, Has.Count.GreaterThan(25));
        foreach (var path in closed)
        {
            Assert.That((await visitor.GetAsync(path)).Location, Does.StartWith("http://localhost/Account/Login?ReturnUrl="), path);
        }
    }

    [Test]
    public async Task Every_page_without_a_record_opens()
    {
        using var boss = await BossAsync();

        foreach (var path in Pages().Where(p => NameOf(p).ActionName is "Index" or "Create" or "Privacy").Select(PathOf).Distinct())
        {
            var page = await boss.GetAsync(path);
            Assert.That(page.Status, Is.EqualTo(HttpStatusCode.OK), path);
            Assert.That(page.Html, Does.Contain("</html>"), path);
        }
    }

    [Test]
    public async Task A_page_that_is_missing_says_so_nicely()
    {
        using var boss = await BossAsync();

        var page = await boss.GetAsync($"/Admin/Customer/Edit/{Guid.NewGuid()}");

        Assert.That(page.Status, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(page.Html, Does.Contain("There is no such page or record."));
    }

    [Test]
    public async Task A_customer_is_entered_changed_and_listed()
    {
        using var boss = await BossAsync();
        const string Name = "Петя <script>alert(1)</script> & \"синове\"";
        var everything = new
        {
            Name,
            Phone = "0899 000 000",
            Email = "petya@example.com",
            Address = "ул. Шипка 6",
            CompanyName = "Петя ЕООД",
            ImageUrl = "https://example.com/petya.jpg",
            Description = "плаща навреме",
            Version = 1,
        };

        var created = await boss.SubmitAsync("/Admin/Customer/Create", new { Name, Phone = "0888 123 456" });
        var list = await boss.GetAsync(created.Location!);
        var edit = EditLink().Match(list.Html).Value;
        var form = await boss.GetAsync(edit);
        var changed = await boss.SubmitAsync(edit, everything);
        var after = WebUtility.HtmlDecode((await boss.GetAsync(edit)).Html);
        var stale = await boss.SubmitAsync(edit, new { Name, Phone = "0877 000 000", Version = 1 });

        Assert.Multiple(() =>
        {
            Assert.That(list.Html, Does.Contain("The customer was created."));
            Assert.That(WebUtility.HtmlDecode(list.Html), Does.Contain(Name));
            Assert.That(list.Html + form.Html, Does.Not.Contain("<script>alert"));
            Assert.That(changed.Status, Is.EqualTo(HttpStatusCode.Redirect));
            foreach (var value in new[] { everything.Phone, everything.Email, everything.Address, everything.CompanyName, everything.ImageUrl, everything.Description })
            {
                Assert.That(after, Does.Contain(value));
            }

            Assert.That(stale.Status, Is.EqualTo(HttpStatusCode.OK), "someone else has changed it since the page was opened");
        });
    }

    [Test]
    public async Task An_empty_form_comes_back_with_its_lists()
    {
        using var boss = await BossAsync();
        await boss.SubmitAsync("/Admin/Customer/Create", new { Name = "Собственик" });

        var page = await boss.SubmitAsync("/Admin/Vehicle/Create", new { Description = "няма клиент" });

        Assert.That(page.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(page.Html, Does.Contain("field-validation-error"));
        Assert.That(WebUtility.HtmlDecode(page.Html), Does.Contain("няма клиент").And.Contain("Собственик"));
    }

    [Test]
    public async Task A_mechanic_works_with_vehicles_but_not_with_users_and_settings()
    {
        using var mechanic = new Browser(Server);
        await mechanic.LogInAsync(Mechanic, Password);

        Assert.That((await mechanic.GetAsync("/Admin/Vehicle")).Status, Is.EqualTo(HttpStatusCode.OK));
        foreach (var path in new[] { "/Admin/User", "/Admin/User/Create", "/Admin/Garage" })
        {
            Assert.That((await mechanic.GetAsync(path)).Location, Does.Contain("/Home/Error/403"), path);
        }

        var forced = await mechanic.SubmitAsync("/Admin/User/Create", new { Email = "friend@example.com", Password, Roles = Roles.Administrator }, from: "/Admin/Customer/Create");
        Assert.That(forced.Location, Does.Contain("/Home/Error/403"));
    }

    [Test]
    public async Task A_form_without_its_token_is_refused()
    {
        using var boss = await BossAsync();

        var page = await boss.PostAsync("/Admin/Customer/Create", [new("Name", "Чужд сайт")]);

        Assert.That(page.Status, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(page.Html, Does.Contain("Go back, refresh it and try again."));
    }

    [Test]
    public async Task Pages_carry_the_rules_for_the_browser()
    {
        using var boss = await BossAsync();

        var closed = await boss.GetAsync("/Admin/Customer");
        var cookie = LoginOf(boss);

        Assert.Multiple(() =>
        {
            Assert.That(closed.Header("Content-Security-Policy"), Does.Contain("script-src 'self';").And.Contain("frame-ancestors 'none'"));
            Assert.That(closed.Header("X-Content-Type-Options"), Is.EqualTo("nosniff"));
            Assert.That(closed.Header("Cache-Control"), Does.Contain("no-store"));
            Assert.That(closed.Html, Does.Not.Match("<script(?![^>]*\\ssrc=)[^>]*>"), "a script inside the page would not run");
            Assert.That(closed.Html, Does.Not.Match("\\son[a-z]+=\""), "neither would one in an attribute");
            Assert.That(cookie.HttpOnly, Is.True);
            Assert.That(closed.Header("Strict-Transport-Security"), Is.Null, "this site is not on https");
        });
    }

    [Test]
    public async Task Over_https_the_cookies_never_travel_in_the_open()
    {
        await using var secure = BuildGarage(change: null, [.. ThisDatabase(), "--Site:PublicUrl", "https://garage.example.com"]);
        await secure.StartAsync();
        using var browser = new Browser(secure.GetTestServer(), "https://garage.example.com/");

        var form = await browser.GetAsync("/Account/Login");
        var login = await browser.LogInAsync(Email, Password);
        var cookies = form.Response.Headers.GetValues("Set-Cookie").Concat(login.Response.Headers.GetValues("Set-Cookie")).ToList();

        Assert.That(cookies, Has.Some.StartsWith("__Host-GarageBuddy-").And.Some.Contains("Antiforgery"));
        Assert.That(cookies, Is.All.Contains("secure").And.All.Contains("httponly").And.All.Contains("samesite="));
        Assert.That(form.Header("Strict-Transport-Security"), Is.EqualTo("max-age=31536000"));
    }

    [Test]
    public async Task A_login_in_one_garage_does_not_open_another()
    {
        // The worst case: the second garage began as a copy of the first one, with the same data folder and the keys in it.
        var otherDatabase = TestServers.NewDatabase(Provider);
        try
        {
            await using var other = BuildGarage(change: null, ["--Database:Provider", Provider.ToString(), "--Database:ConnectionString", otherDatabase.ConnectionString!, .. Administrator()]);
            Assert.That(await StartCheck.RunAsync(other.Services, TimeSpan.Zero), Is.EqualTo(StartState.Ready));
            await other.StartAsync();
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
            await TestServers.DropAsync(otherDatabase);
        }
    }

    [TestCase("/Admin/Vehicle?page=2", "/Admin/Vehicle?page=2")]
    [TestCase("https://evil.example.com/", "/")]
    [TestCase("//evil.example.com", "/")]
    [TestCase("/\\evil.example.com", "/")]
    [TestCase("javascript:alert(1)", "/")]
    public async Task A_login_never_leads_to_another_site(string asked, string expected)
    {
        using var browser = new Browser(Server);

        Assert.That((await browser.LogInAsync(Email, Password, asked)).Location, Is.EqualTo(expected));
        Assert.That((await browser.GetAsync($"/Account/Login?returnUrl={Uri.EscapeDataString(asked)}")).Location, Is.EqualTo(expected));
    }

    [Test]
    public async Task After_five_wrong_passwords_a_stranger_is_stopped_and_the_owner_is_not()
    {
        using var stranger = new Browser(Server);
        for (var i = 0; i < 5; i++)
        {
            Assert.That((await stranger.LogInAsync("locked@example.com", $"wrong password {i}")).Status, Is.EqualTo(HttpStatusCode.OK));
        }

        var stopped = await stranger.LogInAsync("locked@example.com", Password);
        var unknown = await stranger.LogInAsync("nobody@example.com", Password);
        using var owner = new Browser(Server);

        Assert.That(stopped.Status, Is.EqualTo(HttpStatusCode.OK), "even the right password does not help there");
        Assert.That(WithoutToken(stopped.Html).Replace("locked@", "nobody@", StringComparison.Ordinal), Is.EqualTo(WithoutToken(unknown.Html)), "the answer must not tell who has an account");
        Assert.That((await owner.LogInAsync("locked@example.com", Password)).Location, Is.EqualTo("/"));
    }

    [Test]
    public async Task A_person_who_left_cannot_log_in()
    {
        const string Left = "left@example.com";
        using var boss = await BossAsync();
        await boss.SubmitAsync("/Admin/User/Create", new { Email = Left, Password, Roles = Roles.Mechanic });
        var edit = EditLeftLink().Match((await boss.GetAsync("/Admin/User")).Html).Groups[1].Value;
        var version = Version().Match((await boss.GetAsync(edit)).Html).Groups[1].Value;

        var saved = await boss.SubmitAsync(edit, new { Email = Left, Roles = Roles.Mechanic, IsDeactivated = true, Version = version });
        using var mechanic = new Browser(Server);
        var refused = await mechanic.LogInAsync(Left, Password);

        Assert.That(saved.Status, Is.EqualTo(HttpStatusCode.Redirect));
        Assert.That(refused.Html, Does.Contain("The e-mail or the password is wrong."), "the same answer as for a wrong password");
    }

    [Test]
    public async Task A_mechanic_does_not_see_who_the_administrators_are()
    {
        using var mechanic = new Browser(Server);
        await mechanic.LogInAsync(Mechanic, Password);

        Assert.That((await mechanic.GetAsync("/Admin/Customer/Create")).Html, Does.Contain("UserId").And.Not.Contain(Email));
    }

    [Test]
    public void One_home_is_one_place()
    {
        Assert.That(PlaceOf("2001:db8:1:2:aaaa::1"), Is.EqualTo(PlaceOf("2001:db8:1:2:bbbb::2")));
        Assert.That(PlaceOf("2001:db8:1:2::1"), Is.Not.EqualTo(PlaceOf("2001:db8:1:3::1")));
        Assert.That(PlaceOf("::ffff:203.0.113.7"), Is.EqualTo(PlaceOf("203.0.113.7")).And.Not.EqualTo(PlaceOf("203.0.113.8")));

        static string PlaceOf(string address) => Visitor.PlaceOf(new DefaultHttpContext { Connection = { RemoteIpAddress = IPAddress.Parse(address) } });
    }

    [Test]
    public async Task One_address_cannot_try_many_accounts()
    {
        using var stranger = new Browser(Server);
        for (var i = 0; i < 10; i++)
        {
            Assert.That((await stranger.LogInAsync($"guess{i}@example.com", Password)).Html, Does.Contain("The e-mail or the password is wrong."));
        }

        var page = await stranger.LogInAsync(Email, Password);
        Assert.That(page.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
        Assert.That(page.Html, Does.Contain("Too many tries."));
    }

    [Test]
    public async Task A_forgotten_password_is_changed_through_the_mail()
    {
        const string Forgetful = "forgetful@example.com";

        // The address of the request is a false one, as in an attack that wants the link to lead elsewhere.
        using var browser = new Browser(Server, "http://evil.example.com/");
        var known = await browser.SubmitAsync("/Account/ForgotPassword", new { Email = Forgetful });
        var unknown = await browser.SubmitAsync("/Account/ForgotPassword", new { Email = "nobody@example.com" });
        await browser.SubmitAsync("/Account/ForgotPassword", new { Email = Forgetful.ToUpperInvariant() });
        Assert.That(() => Mails.To(Forgetful).Count, Is.EqualTo(1).After(10_000, 50));
        await Task.Delay(500);
        Assert.That(Mails.To(Forgetful), Has.Exactly(1).Items, "a second mail right after the first would only fill the box");

        var link = WebUtility.HtmlDecode(Link().Match(Mails.To(Forgetful)[0].Html).Groups[1].Value);
        var form = await browser.GetAsync(new Uri(link).PathAndQuery);
        var code = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri(link).Query)["code"].ToString();
        var changed = await browser.SubmitAsync("/Account/ResetPassword", new { Email = Forgetful, Code = code, Password = "zelena kotva 19 mart", PasswordAgain = "zelena kotva 19 mart" });
        var login = await browser.LogInAsync(Forgetful, "zelena kotva 19 mart");

        Assert.Multiple(() =>
        {
            Assert.That(link, Does.StartWith(Address + "/Account/ResetPassword?"));
            Assert.That(WithoutToken(known.Html), Is.EqualTo(WithoutToken(unknown.Html)), "the answer must not tell who has an account");
            Assert.That(Mails.To("nobody@example.com"), Is.Empty);
            Assert.That(form.Html, Does.Contain(Forgetful));
            Assert.That(changed.Location, Is.EqualTo("/Account/Login"));
            Assert.That(login.Location, Is.EqualTo("/"));
        });
    }

    [Test]
    public async Task A_mail_that_was_not_sent_can_be_asked_for_again_at_once()
    {
        var mail = site.Services.GetRequiredService<PasswordResetMail>();

        Mails.IsBroken = true;
        await mail.SendAsync(Mechanic);
        Mails.IsBroken = false;
        await mail.SendAsync(Mechanic);

        Assert.That(Mails.To(Mechanic), Has.Exactly(1).Items);
    }

    [Test]
    public async Task A_link_from_the_command_line_opens_even_a_locked_account()
    {
        const string NoMail = "nomail@example.com";
        using var browser = new Browser(Server);
        for (var i = 0; i < 6; i++)
        {
            await browser.LogInAsync(NoMail, "wrong password here");
        }

        // The command is another run of the program with the same database and data folder.
        await using var command = BuildGarage(change: null, [.. ThisDatabase(), "--Site:PublicUrl", Address]);
        var link = await command.Services.GetRequiredService<PasswordResetMail>().CreateLinkAsync(NoMail);
        var code = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri(link!.Url).Query)["code"].ToString();
        await browser.SubmitAsync("/Account/ResetPassword", new { Email = NoMail, Code = code, Password = "zelena kotva 19 mart", PasswordAgain = "zelena kotva 19 mart" });

        Assert.That((await browser.LogInAsync(NoMail, "zelena kotva 19 mart")).Location, Is.EqualTo("/"));
        Assert.That(await command.Services.GetRequiredService<PasswordResetMail>().CreateLinkAsync("nobody@example.com"), Is.Null);
    }

    [Test]
    public async Task After_logging_out_the_pages_are_closed()
    {
        using var boss = await BossAsync();

        await boss.SubmitAsync("/Account/Logout", new { }, from: "/Admin/Customer/Create");

        Assert.That((await boss.GetAsync("/Admin/Customer")).Location, Does.Contain("/Account/Login"));
    }

    [Test]
    public async Task The_program_says_that_it_is_well()
    {
        using var visitor = new Browser(Server);

        Assert.That((await visitor.GetAsync("/health/live")).Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await visitor.GetAsync("/health/ready")).Status, Is.EqualTo(HttpStatusCode.OK));
    }

    private async Task<Browser> BossAsync()
    {
        var browser = new Browser(Server);
        Assert.That((await browser.LogInAsync(Email, Password)).Location, Is.EqualTo("/"));
        return browser;
    }

    private IEnumerable<Endpoint> Pages() => site.Services.GetRequiredService<EndpointDataSource>().Endpoints
        .Where(e => e.Metadata.GetMetadata<ControllerActionDescriptor>() is not null
            && e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains("GET") == true);

    private static ControllerActionDescriptor NameOf(Endpoint page) => page.Metadata.GetMetadata<ControllerActionDescriptor>()!;

    private static string PathOf(Endpoint page)
    {
        var name = NameOf(page);
        var area = name.RouteValues.TryGetValue("area", out var value) && value is not null ? $"/{value}" : string.Empty;
        return $"{area}/{name.ControllerName}/{name.ActionName}";
    }

    private static Cookie LoginOf(Browser browser) => browser.Kept.Single(c => c.Name.StartsWith("GarageBuddy-", StringComparison.Ordinal));

    private static string WithoutToken(string html) => Token().Replace(html, string.Empty);

    [GeneratedRegex("/Admin/Customer/Edit/[0-9a-f-]+")]
    private static partial Regex EditLink();

    [GeneratedRegex("<td>left@example.com</td>.+?href=\"(/Admin/User/Edit/[0-9a-f-]+)\"", RegexOptions.Singleline)]
    private static partial Regex EditLeftLink();

    [GeneratedRegex("name=\"Version\" value=\"([0-9A-F]+)\"")]
    private static partial Regex Version();

    [GeneratedRegex("href=\"([^\"]+)\"")]
    private static partial Regex Link();

    [GeneratedRegex("value=\"CfDJ8[^\"]+\"")]
    private static partial Regex Token();
}
