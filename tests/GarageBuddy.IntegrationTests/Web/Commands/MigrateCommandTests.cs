using GarageBuddy.Infrastructure.Setup;
using GarageBuddy.IntegrationTests.Support;
using GarageBuddy.Web.Commands;

namespace GarageBuddy.IntegrationTests.Web.Commands;

public sealed class MigrateCommandTests(DatabaseProvider provider) : EmptyServerTestBase(provider)
{
    [Test]
    public async Task Migrate_MigrateOnStartIsOff_IsTheOnlyWayToPrepareTheDatabase()
    {
        string[] arguments = [.. DatabaseArguments, "--Database:MigrateOnStart", "false"];

        var startBefore = await InitializeDatabaseAsync(arguments);
        var exitCode = await CommandLine.RunAsync(["migrate", "--DataFolder", DataFolder, .. arguments]);
        var startAfter = await InitializeDatabaseAsync(arguments);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(startBefore, Is.EqualTo(StartupResult.Failed));
            Assert.That(exitCode, Is.Zero);
            Assert.That(startAfter, Is.EqualTo(StartupResult.NeedsSetup));
        }
    }

    [Test]
    public async Task Migrate_OlderDatabase_BringsItUpToDateWithoutABackup()
    {
        await using var db = await CreateOlderDatabaseAsync();

        var exitCode = await CommandLine.RunAsync(["migrate", "--DataFolder", DataFolder, .. DatabaseArguments]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(exitCode, Is.Zero, "whoever asks for it has a backup of their own");
            Assert.That(await db.Database.GetPendingMigrationsAsync(), Is.Empty);
        }
    }
}
