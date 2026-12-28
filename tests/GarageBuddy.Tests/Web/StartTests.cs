using System.Net;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Tests.Support;
using GarageBuddy.Vehicles.Catalogue;
using GarageBuddy.Vehicles.Customers;
using GarageBuddy.Web.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using DriveType = GarageBuddy.Vehicles.Catalogue.DriveType;

namespace GarageBuddy.Tests.Web;

/// <summary>What the program decides on start. The setup must never open by mistake: whoever reaches it owns the garage.</summary>
[TestFixture(DatabaseProvider.PostgreSql)]
[TestFixture(DatabaseProvider.SqlServer)]
public sealed class StartTests(DatabaseProvider provider) : WebTestBase(provider)
{
    [TearDown]
    public Task ForgetDatabaseAsync() => TestServers.DropAsync(Database);

    [Test]
    public async Task Without_a_database_the_setup_is_needed_and_the_commands_fail()
    {
        Assert.That(await StartAsync(), Is.EqualTo(StartState.NeedsSetup));
        Assert.That(await Launcher.MigrateAsync(["--DataFolder", DataFolder]), Is.EqualTo(1), "a script must not go on as if it were done");
        Assert.That(await Launcher.ResetPasswordAsync(["--DataFolder", DataFolder], Email), Is.EqualTo(1));
        Assert.That(await Launcher.ResetPasswordAsync(["--DataFolder", DataFolder, .. ThisDatabase()], Email), Is.EqualTo(1), "it is in the settings, but not on the server");
    }

    [Test]
    public async Task With_a_new_or_an_empty_database_the_setup_is_needed()
    {
        Assert.That(await StartAsync(ThisDatabase()), Is.EqualTo(StartState.NeedsSetup));

        await TestServers.DropAsync(Database);
        await using var db = await CreateDatabaseAsync();
        Assert.That(await StartAsync(ThisDatabase()), Is.EqualTo(StartState.NeedsSetup));
    }

    [Test]
    public async Task With_everything_given_in_advance_an_empty_server_becomes_a_garage()
    {
        string[] everything = [.. ThisDatabase(), .. Administrator(), "--Setup:LoadCatalogue", "true", "--Setup:LoadDemoCustomers", "true"];
        await using var db = OpenDatabase();

        Assert.That(await StartAsync(everything), Is.EqualTo(StartState.Ready));

        // As if the program had stopped just before the last step, which is the administrator.
        await db.Set<User>().ExecuteDeleteAsync();
        Assert.That(await StartAsync(everything), Is.EqualTo(StartState.Ready), "it goes on and does nothing twice");
        Assert.That(await StartAsync(ThisDatabase()), Is.EqualTo(StartState.Ready), "the next time nothing has to be given");
        Assert.That(await Launcher.ResetPasswordAsync(["--DataFolder", DataFolder, .. ThisDatabase()], Email), Is.Zero);
        Assert.That(await Launcher.ResetPasswordAsync(["--DataFolder", DataFolder, .. ThisDatabase()], "nobody@example.com"), Is.EqualTo(1));

        Assert.That(await db.Set<Garage>().Select(g => g.Name).SingleAsync(), Is.EqualTo("Тестов сервиз"));
        Assert.That(await db.Set<User>().Select(u => u.Email).SingleAsync(), Is.EqualTo(Email));
        Assert.That(await db.Set<BrandModel>().Select(m => m.BrandId).Distinct().CountAsync(), Is.GreaterThan(100), "brands with models");
        Assert.That(await db.Set<FuelType>().AnyAsync() && await db.Set<GearboxType>().AnyAsync() && await db.Set<DriveType>().AnyAsync(), Is.True);
        Assert.That(await db.Set<Customer>().CountAsync(), Is.EqualTo(10));
    }

    [Test]
    public async Task With_a_weak_password_given_in_advance_nothing_opens_and_nothing_is_written()
    {
        await using var db = OpenDatabase();

        Assert.That(await StartAsync([.. ThisDatabase(), "--Setup:AdminEmail", Email, "--Setup:AdminPassword", "admin"]), Is.EqualTo(StartState.Failed));
        Assert.That(await db.Set<Garage>().AnyAsync(), Is.False);

        Assert.That(await StartAsync([.. ThisDatabase(), .. Administrator()]), Is.EqualTo(StartState.Ready));
        Assert.That(await db.Set<Brand>().AnyAsync() || await db.Set<Customer>().AnyAsync(), Is.False, "only what was asked for");
    }

    [Test]
    public async Task A_database_that_does_not_answer_or_is_mistyped_never_opens_the_setup()
    {
        var closed = Provider == DatabaseProvider.PostgreSql
            ? "Host=127.0.0.1;Port=1;Timeout=2;Username=nobody"
            : "Server=127.0.0.1,1;Connect Timeout=2;User Id=nobody;Password=none";

        foreach (var connection in new[] { closed, closed + ";Mistyped=1" })
        {
            Assert.That(await StartAsync("--Database:Provider", Provider.ToString(), "--Database:ConnectionString", connection), Is.EqualTo(StartState.Failed), connection);
        }
    }

    [Test]
    public async Task The_database_of_another_program_is_left_alone()
    {
        await using var db = await CreateDatabaseAsync();
        await db.Database.ExecuteSqlRawAsync("CREATE TABLE somebody_elses (id int)");

        Assert.That(await StartAsync([.. ThisDatabase(), .. Administrator()]), Is.EqualTo(StartState.Failed));
        Assert.That(await db.Database.GetAppliedMigrationsAsync(), Is.Empty);
    }

    [Test]
    public async Task A_database_changed_by_a_newer_version_is_left_alone()
    {
        await StartAsync([.. ThisDatabase(), .. Administrator()]);
        await using var db = OpenDatabase();
        await db.Database.ExecuteSqlRawAsync("""INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion") VALUES ('29991231235959_FromTheFuture', '99.0')""");

        Assert.That(await StartAsync(ThisDatabase()), Is.EqualTo(StartState.Failed));
    }

    [Test]
    public async Task Whoever_migrates_by_hand_is_told_to_do_it()
    {
        string[] byHand = [.. ThisDatabase(), "--Database:MigrateOnStart", "false"];

        Assert.That(await StartAsync(byHand), Is.EqualTo(StartState.Failed));
        Assert.That((await DatabaseCheck.RunAsync(Database)).Value, Is.EqualTo(DatabaseState.Missing), "nothing was touched");
        Assert.That(await Launcher.MigrateAsync(["--DataFolder", DataFolder, .. byHand]), Is.Zero);
        Assert.That(await StartAsync(byHand), Is.EqualTo(StartState.NeedsSetup));
    }

    [Test]
    public async Task An_upgrade_of_the_database_waits_for_a_backup()
    {
        await using var db = await OlderDatabaseAsync();

        var state = await StartAsync(ThisDatabase());

        // The right pg_dump may be missing where the tests run. Then nothing may change.
        var hasBackup = Directory.EnumerateFiles(DataFolder, "before-upgrade-*.dump").Any();
        Assert.That(state, Is.EqualTo(hasBackup ? StartState.NeedsSetup : StartState.Failed));
        Assert.That((await db.Database.GetPendingMigrationsAsync()).Any(), Is.Not.EqualTo(hasBackup));

        Assert.That(await Launcher.MigrateAsync(["--DataFolder", DataFolder, .. ThisDatabase()]), Is.Zero, "whoever asks for it has a backup of their own");
        Assert.That(await db.Database.GetPendingMigrationsAsync(), Is.Empty);
    }

    [Test]
    public async Task Who_writes_the_program_is_not_stopped_by_every_new_migration()
    {
        await using var db = await OlderDatabaseAsync();

        Assert.That(await StartAsync([.. ThisDatabase(), "--environment", "Development"]), Is.EqualTo(StartState.NeedsSetup));
        Assert.That(await db.Database.GetPendingMigrationsAsync(), Is.Empty);
    }

    [Test]
    public async Task A_database_lost_later_gives_a_readable_answer()
    {
        await using var site = await OpenGarageAsync([.. ThisDatabase(), .. Administrator()]);
        using var boss = new Browser(site.GetTestServer());
        await boss.LogInAsync(Email, Password);
        var before = await boss.GetAsync("/health/ready");
        await TestServers.DropAsync(Database);

        var page = await boss.GetAsync("/Admin/Customer");

        Assert.That(page.Status, Is.EqualTo(HttpStatusCode.InternalServerError));
        Assert.That(page.Text, Does.Contain("It is written in the log of the program."));
        Assert.That(page.Header("Content-Security-Policy"), Is.Not.Null);
        Assert.That(before.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await boss.GetAsync("/health/ready")).Status, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        Assert.That((await boss.GetAsync("/health/live")).Status, Is.EqualTo(HttpStatusCode.OK), "a new start would not help, so nobody has to restart it");
    }

    private async Task<StartState> StartAsync(params string[] args)
    {
        await using var app = BuildGarage(args);
        return await StartupPreparation.RunAsync(app.Services, timeout: TimeSpan.Zero);
    }

    private GarageDbContext OpenDatabase() => GarageDatabase.CreateContext(Provider, Database.ToConnectionString());

    private async Task<GarageDbContext> OlderDatabaseAsync()
    {
        var db = OpenDatabase();
        var all = db.Database.GetMigrations().ToList();
        Assume.That(all, Has.Count.GreaterThan(1), "after they are put together there is no older version to start from");
        await db.Database.MigrateAsync(all[0]);
        return db;
    }

    private async Task<GarageDbContext> CreateDatabaseAsync()
    {
        var db = OpenDatabase();
        await db.GetService<IRelationalDatabaseCreator>().CreateAsync();
        return db;
    }
}
