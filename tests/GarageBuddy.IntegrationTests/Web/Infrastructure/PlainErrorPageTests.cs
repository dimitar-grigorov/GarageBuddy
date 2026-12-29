using System.Net;
using GarageBuddy.IntegrationTests.Support;

namespace GarageBuddy.IntegrationTests.Web.Infrastructure;

public sealed class PlainErrorPageTests() : PageTestBase(DatabaseProvider.PostgreSql)
{
    [Test]
    public async Task Page_DatabaseIsGone_IsThePlainErrorPageWithTheSecurityHeaders()
    {
        using var administrator = await LogInAsAdministratorAsync();
        await DropDatabaseAsync();

        var page = await administrator.GetAsync("/Admin/Customer");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.Status, Is.EqualTo(HttpStatusCode.InternalServerError));
            Assert.That(page.Text, Does.Contain("The details are in the program's log."));
            Assert.That(page.GetHeader("Content-Security-Policy"), Is.Not.Null);
        }
    }
}
