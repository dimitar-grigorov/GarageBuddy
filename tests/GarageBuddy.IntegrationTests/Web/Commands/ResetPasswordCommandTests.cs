using GarageBuddy.IntegrationTests.Support;
using GarageBuddy.Web.Commands;

namespace GarageBuddy.IntegrationTests.Web.Commands;

/// <summary>That the link itself works is seen in LoginTests.</summary>
public sealed class ResetPasswordCommandTests(DatabaseProvider provider) : EmptyServerTestBase(provider)
{
    [Test]
    public async Task ResetPassword_KnownAndUnknownAccount_SucceedsOnlyForTheKnownOne()
    {
        await InitializeDatabaseAsync([.. DatabaseArguments, .. SetupArguments]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await ResetPasswordAsync(AdminEmail), Is.Zero);
            Assert.That(await ResetPasswordAsync("nobody@example.com"), Is.EqualTo(1));
        }
    }

    private Task<int> ResetPasswordAsync(string email) => CommandLine.RunAsync(["reset-password", email, "--DataFolder", DataFolder, .. DatabaseArguments]);
}
