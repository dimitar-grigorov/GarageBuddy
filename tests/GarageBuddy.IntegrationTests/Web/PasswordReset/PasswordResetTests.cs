using AngleSharp.Html.Parser;
using GarageBuddy.IntegrationTests.Support;
using GarageBuddy.Web.Services;

namespace GarageBuddy.IntegrationTests.Web.PasswordReset;

/// <summary>A forgotten password and the mail with the link for a new one.</summary>
public sealed class PasswordResetTests() : PageTestBase(DatabaseProvider.PostgreSql)
{
    [Test]
    public async Task ForgotPassword_LinkFromTheMail_ChangesThePassword()
    {
        var email = await CreateUserAsync(Roles.Mechanic);

        // The address of the request is a false one, as in an attack that wants the link to lead elsewhere.
        using var browser = new Browser(App.Server, "http://evil.example.com/");
        var knownEmail = await browser.SubmitAsync("/Account/ForgotPassword", new { Email = email.ToUpperInvariant() });
        var unknownEmail = await browser.SubmitAsync("/Account/ForgotPassword", new { Email = "nobody@example.com" });
        AssertMailIsSentTo(email);

        var link = new HtmlParser().ParseDocument(MailSender.GetMailsTo(email)[0].Html).QuerySelector("a")!.GetAttribute("href")!;
        await browser.SubmitAsync("/Account/ResetPassword", new { Password = NewPassword, ConfirmPassword = NewPassword }, from: new Uri(link).PathAndQuery);
        var login = await browser.LogInAsync(email, NewPassword);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(link, Does.StartWith(PublicUrl + "/Account/ResetPassword?"));
            Assert.That(knownEmail.Text, Is.EqualTo(unknownEmail.Text), "the answer must not tell who has an account");
            Assert.That(login.Location, Is.EqualTo("/Account/AfterLogin"));
        }
    }

    [Test]
    public async Task ForgotPassword_MailServerWasDown_SendsTheNextMail()
    {
        var email = await CreateUserAsync(Roles.Mechanic);
        var worker = App.Services.GetRequiredService<PasswordResetWorker>();

        MailSender.IsBroken = true;
        worker.Enqueue(email);
        Assert.That(() => MailSender.FailureCount, Is.EqualTo(1).After(10_000, 50));
        MailSender.IsBroken = false;
        worker.Enqueue(email);

        AssertMailIsSentTo(email);
    }

    // Otherwise a stranger could fill the box of somebody whose address they know.
    [Test]
    public async Task ForgotPassword_AskedAgainWithinFiveMinutes_SendsNoSecondMail()
    {
        var email = await CreateUserAsync(Roles.Mechanic);
        var mailer = App.Services.GetRequiredService<PasswordResetMailer>();

        await mailer.SendAsync(email);
        await mailer.SendAsync(email.ToUpperInvariant());
        var atOnce = MailSender.GetMailsTo(email).Count;
        Clock.Advance(TimeSpan.FromMinutes(5));
        await mailer.SendAsync(email);

        Assert.That((atOnce, MailSender.GetMailsTo(email).Count), Is.EqualTo((1, 2)));
    }

    [Test]
    public async Task ForgotPassword_NoMailServer_SendsThePersonToTheAdministrator()
    {
        using var browser = CreateBrowser();

        MailSender.IsConfigured = false;
        var page = await browser.GetAsync("/Account/ForgotPassword");
        MailSender.IsConfigured = true;

        Assert.That(page.Text, Does.Contain("Ask its administrator"));
    }

    // It is sent in the background.
    private void AssertMailIsSentTo(string email) => Assert.That(() => MailSender.GetMailsTo(email).Count, Is.EqualTo(1).After(10_000, 50));
}
