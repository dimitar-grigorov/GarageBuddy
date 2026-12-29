using System.Net;
using GarageBuddy.Infrastructure.Data;
using GarageBuddy.IntegrationTests.Support;
using GarageBuddy.Web.Services;

namespace GarageBuddy.IntegrationTests.Web;

/// <summary>Who gets in and what stops a stranger who guesses. It does not depend on the database, so one is enough.</summary>
public sealed class LoginTests() : PageTestBase(DatabaseProvider.PostgreSql)
{
    private const string LoginFailedMessage = "The e-mail or the password is wrong.";

    [TestCase("/Admin/Vehicle?page=2", "/Admin/Vehicle?page=2")]
    [TestCase("https://evil.example.com/", "/Account/AfterLogin")]
    [TestCase("//evil.example.com", "/Account/AfterLogin")]
    [TestCase("/Account/Logout", "/Account/AfterLogin")]
    public async Task Login_ReturnUrl_IsFollowedOnlyToAPageOfTheSite(string returnUrl, string expected)
    {
        using var browser = CreateBrowser();

        Assert.That((await browser.LogInAsync(AdminEmail, Password, returnUrl)).Location, Is.EqualTo(expected));
    }

    [Test]
    public async Task Login_WrongPassword_KeepsTheReturnUrl()
    {
        using var browser = CreateBrowser();

        var page = await browser.LogInAsync(AdminEmail, "wrong password here", "/Admin/Vehicle");

        Assert.That(page.Document.Forms[0].Action, Does.EndWith("/Account/Login?returnUrl=%2FAdmin%2FVehicle"));
    }

    [Test]
    public async Task Login_TenAccountsTriedFromOneAddress_StopsThatAddress()
    {
        using var stranger = CreateBrowser();
        for (var i = 0; i < 10; i++)
        {
            await stranger.LogInAsync($"guess{i}@example.com", Password);
        }

        foreach (var action in new[] { "Login", "ForgotPassword", "ResetPassword", "ChangePassword" })
        {
            Assert.That((await stranger.PostAsync($"/Account/{action}", [])).Status, Is.EqualTo(HttpStatusCode.TooManyRequests), action);
        }
    }

    [Test]
    public async Task Login_FiftyWrongPasswords_LocksTheAccountUntilALinkForANewPassword()
    {
        var email = await CreateUserAsync(Roles.Mechanic);
        await using var scope = App.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<GarageDbContext>().Users.Where(u => u.Email == email)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.AccessFailedCount, 45));
        using var stranger = CreateBrowser();
        using var owner = CreateBrowser();
        await EnterWrongPasswordAsync(stranger, email, times: 5);

        var locked = await owner.LogInAsync(email, Password);
        var unknownEmail = await owner.LogInAsync("nobody@example.com", Password);

        Assert.That(locked.Text, Does.Contain(LoginFailedMessage), "locked for everyone");
        Assert.That(locked.Text, Is.EqualTo(unknownEmail.Text), "the answer must not tell who has an account");

        // The command reset-password is another run of the program with the same database and data folder.
        await using var command = CreateSiteServices([.. DatabaseArguments, "--Site:PublicUrl", PublicUrl]);
        var link = (await command.GetRequiredService<PasswordResetLinkGenerator>().GenerateAsync(email))!;
        await owner.SubmitAsync("/Account/ResetPassword", new { Password = NewPassword, ConfirmPassword = NewPassword }, from: new Uri(link.Url).PathAndQuery);

        Assert.That((await owner.LogInAsync(email, NewPassword)).Location, Is.EqualTo("/Account/AfterLogin"));
    }

    private static async Task EnterWrongPasswordAsync(Browser browser, string email, int times)
    {
        for (var i = 0; i < times; i++)
        {
            Assert.That((await browser.LogInAsync(email, "wrong password here")).Text, Does.Contain(LoginFailedMessage));
        }
    }
}
