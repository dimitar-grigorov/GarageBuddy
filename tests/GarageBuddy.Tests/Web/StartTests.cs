using GarageBuddy.Web;

using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace GarageBuddy.Tests.Web;

/// <summary>What the program decides when it starts. The setup must never open by mistake: whoever reaches it owns the garage.</summary>
public sealed class StartTests(DatabaseProvider provider) : WebTests(provider)
{
    [TearDown]
    public Task ForgetDatabaseAsync() => TestServers.DropAsync(Database);

    [Test]
    public async Task Without_a_database_the_setup_is_needed() => Assert.That(await StartAsync(), Is.EqualTo(StartState.NeedsSetup));

    [Test]
    public async Task With_an_empty_database_the_setup_is_needed() => Assert.That(await StartAsync(ThisDatabase()), Is.EqualTo(StartState.NeedsSetup));

    [Test]
    public async Task With_an_administrator_given_in_advance_the_garage_is_ready_and_stays_so()
    {
        Assert.That(await StartAsync([.. ThisDatabase(), .. Administrator()]), Is.EqualTo(StartState.Ready));
        Assert.That(await StartAsync(ThisDatabase()), Is.EqualTo(StartState.Ready));
    }

    [Test]
    public async Task With_a_weak_password_given_in_advance_nothing_opens() =>
        Assert.That(await StartAsync([.. ThisDatabase(), "--Setup:AdminEmail", Email, "--Setup:AdminPassword", "admin"]), Is.EqualTo(StartState.Failed));

    [Test]
    public async Task A_database_that_does_not_answer_never_opens_the_setup() =>
        Assert.That(await StartAsync("--Database:Provider", Provider.ToString(), "--Database:ConnectionString", Provider == DatabaseProvider.PostgreSql
            ? "Host=127.0.0.1;Port=1;Timeout=2;Username=nobody"
            : "Server=127.0.0.1,1;Connect Timeout=2;User Id=nobody;Password=none"), Is.EqualTo(StartState.Failed));

    [Test]
    public async Task The_database_of_another_program_is_left_alone()
    {
        await using var db = DatabaseOptions.CreateContext(Provider, Database.ToConnectionString());
        await db.GetService<IRelationalDatabaseCreator>().CreateAsync();
        await db.Database.ExecuteSqlRawAsync("CREATE TABLE somebody_elses (id int)");

        Assert.That(await StartAsync([.. ThisDatabase(), .. Administrator()]), Is.EqualTo(StartState.Failed));
        Assert.That(await db.Database.GetAppliedMigrationsAsync(), Is.Empty);
    }

    [Test]
    public async Task Whoever_migrates_by_hand_is_told_to_do_it()
    {
        var state = await StartAsync([.. ThisDatabase(), .. Administrator(), "--Database:MigrateOnStart", "false"]);

        Assert.That(state, Is.EqualTo(StartState.Failed));
        Assert.That((await DatabaseCheck.RunAsync(Database)).Value, Is.EqualTo(DatabaseState.Missing));
    }

    [Test]
    public async Task Without_a_database_the_commands_say_so_and_fail()
    {
        Assert.That(await Launcher.MigrateAsync(["--DataFolder", DataFolder]), Is.EqualTo(1), "a script must not go on as if it were done");
        Assert.That(await Launcher.ResetPasswordAsync(["--DataFolder", DataFolder], Email), Is.EqualTo(1));
        Assert.That(await Launcher.ResetPasswordAsync(["--DataFolder", DataFolder, .. ThisDatabase()], Email), Is.EqualTo(1));
    }

    [Test]
    public async Task A_database_lost_later_gives_a_readable_answer()
    {
        await using var site = BuildGarage(change: null, [.. ThisDatabase(), .. Administrator()]);
        Assert.That(await StartCheck.RunAsync(site.Services, TimeSpan.Zero), Is.EqualTo(StartState.Ready));
        await site.StartAsync();
        using var boss = new Browser(site.GetTestServer());
        await boss.LogInAsync(Email, Password);
        await TestServers.DropAsync(Database);

        var page = await boss.GetAsync("/Admin/Customer");

        Assert.That((int)page.Status, Is.EqualTo(500));
        Assert.That(page.Html, Does.Contain("It is written in the log of the program."));
        Assert.That(page.Header("Content-Security-Policy"), Is.Not.Null);
    }

    private async Task<StartState> StartAsync(params string[] args)
    {
        await using var app = BuildGarage(change: null, args);
        return await StartCheck.RunAsync(app.Services, patience: TimeSpan.Zero);
    }
}
