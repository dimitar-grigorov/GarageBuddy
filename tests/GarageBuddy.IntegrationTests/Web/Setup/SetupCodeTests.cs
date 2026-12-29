using System.Net;
using GarageBuddy.IntegrationTests.Support;
using Microsoft.AspNetCore.TestHost;

namespace GarageBuddy.IntegrationTests.Web.Setup;

/// <summary>Without the code from the log nobody gets further than the first page. The database is not reached here.</summary>
public sealed class SetupCodeTests() : WebAppTestBase(DatabaseProvider.PostgreSql)
{
    private const string WrongCodeMessage = "This is not the code.";

    [Test]
    public async Task SetupSteps_OpenedWithoutTheCode_LeadBackToTheFirstPage()
    {
        await using var app = await StartSetupAppAsync(DatabaseArguments);
        using var stranger = new Browser(app.GetTestServer());

        // The token of the first page is not a secret, everyone who opens the site has it.
        var token = (await stranger.GetAsync("/Setup")).Document.QuerySelector("[name=__RequestVerificationToken]")!.GetAttribute("value");

        using (Assert.EnterMultipleScope())
        {
            foreach (var step in new[] { "/Setup/ChooseDatabase", "/Setup/CreateGarage" })
            {
                Assert.That((await stranger.GetAsync(step)).Location, Is.EqualTo("/Setup"), step);
                Assert.That((await stranger.PostAsync(step, [new("__RequestVerificationToken", token)])).Location, Is.EqualTo("/Setup"), step);
            }
        }
    }

    [Test]
    public async Task EnterCode_CodeInTheSettingsIsEasyToGuess_IsNotAccepted()
    {
        await using var app = await StartSetupAppAsync("--Setup:Code", "1234");
        using var browser = new Browser(app.GetTestServer());

        Assert.That((await browser.EnterSetupCodeAsync("1234")).Text, Does.Contain(WrongCodeMessage));
    }

    // Behind a known proxy every visitor has ten tries. From anywhere else pretending to be another visitor gives no new ones.
    [TestCase("10.0.0.0/8", HttpStatusCode.Redirect)]
    [TestCase("192.0.2.1", HttpStatusCode.TooManyRequests)]
    public async Task EnterCode_TenWrongCodes_StopThatVisitor(string trustedProxy, HttpStatusCode statusForAnotherVisitor)
    {
        await using var app = await StartSetupAppAsync("--Site:TrustedProxies:0", trustedProxy);
        using var proxy = new Browser(app.GetTestServer());

        proxy.SetForwardedFor("203.0.113.1");
        for (var i = 0; i < 10; i++)
        {
            Assert.That((await proxy.EnterSetupCodeAsync("WRONG")).Text, Does.Contain(WrongCodeMessage));
        }

        Assert.That((await proxy.EnterSetupCodeAsync(SetupCode)).Status, Is.EqualTo(HttpStatusCode.TooManyRequests), "even the right one is too late");
        proxy.SetForwardedFor("203.0.113.2");
        Assert.That((await proxy.EnterSetupCodeAsync(SetupCode)).Status, Is.EqualTo(statusForAnotherVisitor));
    }
}
