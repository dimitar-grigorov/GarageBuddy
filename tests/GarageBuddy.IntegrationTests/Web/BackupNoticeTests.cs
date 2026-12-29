using GarageBuddy.Infrastructure.Backup;
using GarageBuddy.Infrastructure.Files;
using GarageBuddy.IntegrationTests.Support;

namespace GarageBuddy.IntegrationTests.Web;

/// <summary>What the pages say when there are no backups. The backups themselves are tried in tests/docker/test-backup.sh, where pg_dump is.</summary>
public sealed class BackupNoticeTests() : PageTestBase(DatabaseProvider.PostgreSql)
{
    [Test]
    public async Task Notice_NoBackupOrAnOldOne_IsShownToWhoManagesTheGarage()
    {
        using var administrator = await LogInAsAdministratorAsync();
        using var mechanic = await LogInAsync(await CreateUserAsync(Roles.Mechanic));

        var firstPage = await HasNoticeAsync(administrator);
        Clock.Advance(TimeSpan.FromHours(2));
        var neverMade = await HasNoticeAsync(administrator);

        // After this the backup service is dead and says nothing. The age of the last backup is enough.
        var now = Clock.GetUtcNow();
        new BackupStatus(Last: now, Oldest: now, Count: 1, Problem: null, Written: now).Write(App.Services.GetRequiredService<DataFolder>().BackupStatusFile);
        Clock.Advance(TimeSpan.FromHours(30));
        var afterOneDay = await HasNoticeAsync(administrator);
        Clock.Advance(TimeSpan.FromHours(19));
        var afterTwoDays = await HasNoticeAsync(administrator);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(firstPage, Is.False, "the backup of the day may still be under way");
            Assert.That(neverMade, Is.True);
            Assert.That(afterOneDay, Is.False, "the computer may have been off for a day");
            Assert.That(afterTwoDays, Is.True);
            Assert.That(await HasNoticeAsync(mechanic), Is.False);
        }
    }

    private static async Task<bool> HasNoticeAsync(Browser browser)
    {
        var page = await browser.GetAsync("/Admin/Customer");
        Assert.That(page.Document.QuerySelector("table"), Is.Not.Null, "the page itself has opened");
        return page.Text.Contains("Show this to the person who looks after the program");
    }
}
