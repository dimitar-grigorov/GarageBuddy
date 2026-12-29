using GarageBuddy.Infrastructure.Setup;
using GarageBuddy.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace GarageBuddy.IntegrationTests.Infrastructure.Setup;

/// <summary>What the program decides on start. The setup must never open by mistake: whoever reaches it owns the garage.</summary>
public sealed class DatabaseInitializerTests(DatabaseProvider provider) : EmptyServerTestBase(provider)
{
    [Test]
    public async Task InitializeAsync_NoDatabaseInTheSettings_NeedsSetup() =>
        Assert.That(await InitializeDatabaseAsync(), Is.EqualTo(StartupResult.NeedsSetup));

    [TestCase(false)]
    [TestCase(true)]
    public async Task InitializeAsync_DatabaseIsMissingOrEmpty_MakesTheTablesAndNeedsSetup(bool isThere)
    {
        await using var db = CreateDbContext();
        if (isThere)
        {
            await db.GetService<IRelationalDatabaseCreator>().CreateAsync();
        }

        Assert.That(await InitializeDatabaseAsync(DatabaseArguments), Is.EqualTo(StartupResult.NeedsSetup));
        Assert.That(await db.Database.GetPendingMigrationsAsync(), Is.Empty);
    }

    [Test]
    public async Task InitializeAsync_SetupGivenInAdvance_MakesAGarageAndDoesNothingTwice()
    {
        string[] arguments = [.. DatabaseArguments, .. SetupArguments, "--Setup:LoadCatalogue", "true", "--Setup:LoadDemoCustomers", "true"];
        await using var db = CreateDbContext();
        await InitializeDatabaseAsync(arguments);

        // As if the program had stopped just before the last step, which is the administrator.
        await db.Users.ExecuteDeleteAsync();
        var continued = await InitializeDatabaseAsync(arguments);
        var startedAgain = await InitializeDatabaseAsync(DatabaseArguments);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(continued, Is.EqualTo(StartupResult.Ready), "it goes on from there");
            Assert.That(startedAgain, Is.EqualTo(StartupResult.Ready), "the next time nothing has to be given");
            Assert.That(await db.Garages.Select(g => g.Name).SingleAsync(), Is.EqualTo("Тестов сервиз"));
            Assert.That(await db.Users.Select(u => u.Email).SingleAsync(), Is.EqualTo(AdminEmail));
            Assert.That(await db.BrandModels.Select(m => m.BrandId).Distinct().CountAsync(), Is.GreaterThan(100), "brands with models");
            Assert.That(await db.Customers.CountAsync(), Is.EqualTo(10));
        }
    }

    // So a role that is added in a new version reaches the garages that already work.
    [Test]
    public async Task InitializeAsync_RoleIsMissing_AddsIt()
    {
        await InitializeDatabaseAsync([.. DatabaseArguments, .. SetupArguments]);
        await using var db = CreateDbContext();
        await db.Roles.Where(r => r.Name == Roles.Mechanic).ExecuteDeleteAsync();

        var result = await InitializeDatabaseAsync(DatabaseArguments);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo(StartupResult.Ready));
            Assert.That(await db.Roles.Select(r => r.Name).ToListAsync(), Is.EquivalentTo(Roles.All));
        }
    }

    [Test]
    public async Task InitializeAsync_ServerDoesNotAnswerOrRefusesThePassword_Fails()
    {
        var noServer = Provider == DatabaseProvider.PostgreSql
            ? "Host=127.0.0.1;Port=1;Timeout=2;Username=nobody"
            : "Server=127.0.0.1,1;Connect Timeout=2;User Id=nobody;Password=none";

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await InitializeDatabaseAsync([.. DatabaseArguments, "--Database:ConnectionString", noServer]), Is.EqualTo(StartupResult.Failed));
            Assert.That(await InitializeDatabaseAsync([.. DatabaseArguments, "--Database:ConnectionString", $"{Database.ConnectionString};Password=wrong"]), Is.EqualTo(StartupResult.Failed));
        }
    }

    [Test]
    public async Task InitializeAsync_DatabaseOfAnotherProgram_FailsAndLeavesItAlone()
    {
        await using var db = CreateDbContext();
        await db.GetService<IRelationalDatabaseCreator>().CreateAsync();
        await db.Database.ExecuteSqlRawAsync("CREATE TABLE somebody_elses (id int)");

        var result = await InitializeDatabaseAsync([.. DatabaseArguments, .. SetupArguments]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo(StartupResult.Failed));
            Assert.That(await db.Database.GetAppliedMigrationsAsync(), Is.Empty);
        }
    }

    [Test]
    public async Task InitializeAsync_DatabaseOfANewerVersion_Fails()
    {
        await InitializeDatabaseAsync(DatabaseArguments);
        await using var db = CreateDbContext();
        await db.Database.ExecuteSqlRawAsync("""INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion") VALUES ('29991231235959_FromTheFuture', '99.0')""");

        Assert.That(await InitializeDatabaseAsync(DatabaseArguments), Is.EqualTo(StartupResult.Failed));
    }

    // That the backup before an upgrade is made is tried in tests/docker/test-backup.sh, where pg_dump is.
    [Test]
    public async Task InitializeAsync_OlderDatabaseWithoutABackup_FailsAndLeavesItAlone()
    {
        await using var db = await CreateOlderDatabaseAsync();

        // The program never makes backups of SQL Server. For PostgreSQL this folder is in the way of the file.
        Directory.CreateDirectory(Path.Combine(DataFolder, "unfinished"));
        var result = await InitializeDatabaseAsync(DatabaseArguments);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo(StartupResult.Failed));
            Assert.That(await db.Database.GetPendingMigrationsAsync(), Is.Not.Empty);
        }
    }
}
