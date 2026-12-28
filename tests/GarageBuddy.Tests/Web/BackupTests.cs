using GarageBuddy.Infrastructure.Backup;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Tests.Support;
using GarageBuddy.Web.Hosting;
using Microsoft.AspNetCore.TestHost;

namespace GarageBuddy.Tests.Web;

/// <summary>What is kept, how the tools connect and what the pages say. The backup itself is tried in tests/backup.sh, where pg_dump is.</summary>
public sealed class BackupTests() : SiteTestBase(DatabaseProvider.PostgreSql)
{
    [Test]
    public void The_last_thirty_days_and_the_first_day_of_the_last_twelve_months_are_kept()
    {
        var today = new DateOnly(2027, 3, 10);
        var days = Enumerable.Range(0, 800).Select(day => today.AddDays(-day)).ToList();
        string[] others = ["garage-2024-01-01-090000-by-hand.dump", "garage-day-27.dump", "notes.txt"];

        var kept = days.Select(Name).Concat(others).Except(BackupFolder.GetExpired(days.Select(Name).Concat(others), today));

        var firstDays = Enumerable.Range(0, 12).Select(month => new DateOnly(2027, 3, 1).AddMonths(-month));
        Assert.That(kept, Is.EquivalentTo(days.Take(30).Union(firstDays).Select(Name).Concat(others)));
    }

    [Test]
    public void A_clock_that_was_wrong_for_a_while_costs_nothing()
    {
        var today = new DateOnly(2027, 3, 31);
        var days = Enumerable.Range(0, 40).Select(day => Name(today.AddDays(-day))).ToList();
        var later = Enumerable.Range(1, 40).Select(day => Name(today.AddDays(day)));

        Assert.That(BackupFolder.GetExpired([.. days, .. later], today), Is.EquivalentTo(BackupFolder.GetExpired(days, today)));
    }

    [Test]
    public void A_backup_from_the_future_does_not_hide_that_there_are_no_new_ones()
    {
        var folder = Directory.CreateDirectory(Path.Combine(DataFolder, "backups")).FullName;
        foreach (var made in new[] { Clock.UtcNow.AddYears(70), Clock.UtcNow.AddDays(-3) })
        {
            var file = Path.Combine(folder, Name(DateOnly.FromDateTime(made.UtcDateTime)));
            File.WriteAllText(file, "backup");
            File.SetLastWriteTimeUtc(file, made.UtcDateTime);
        }

        var status = BackupStatus.FromFolder(new BackupFolder(folder), problem: null, Clock.UtcNow);

        Assert.That(status.Last, Is.EqualTo(Clock.UtcNow.AddDays(-3)));
        Assert.That(status.IsLate(Clock.UtcNow), Is.True);
    }

    [Test]
    public void The_tools_connect_the_way_the_program_does()
    {
        var tools = PostgreSqlTools.GetEnvironment("Host=db.example.com;Port=6432;Database=garage;Username=ivan;Password=тайна;SSL Mode=VerifyFull;Options=-c geqo=off");

        Assert.That(
            new[] { "PGHOST", "PGPORT", "PGDATABASE", "PGUSER", "PGPASSWORD", "PGSSLMODE", "PGSSLROOTCERT", "PGOPTIONS" }.Select(name => tools[name]),
            Is.EqualTo(["db.example.com", "6432", "garage", "ivan", "тайна", "verify-full", "system", "-c geqo=off"]));
        Assert.That(() => PostgreSqlTools.GetEnvironment("Host=one,two;Database=garage"), Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public async Task Who_manages_the_garage_is_told_when_there_are_no_fresh_backups()
    {
        // The hour of calm begins with the program and not with the first opened page.
        Clock.Move(TimeSpan.FromMinutes(45));
        using var boss = await BossAsync();
        using var mechanic = await LoggedInAsync(await CreateUserAsync(Roles.Mechanic));

        Assert.That(await NoticeAsync(boss), Is.False, "the backup of the day may still be under way");

        Clock.Move(TimeSpan.FromMinutes(30));
        Assert.That(await NoticeAsync(boss), Is.True, "there has never been one");
        Assert.That((await boss.GetAsync("/Admin/Garage")).Text, Does.Contain("There is no backup yet"));
        Assert.That(await NoticeAsync(mechanic), Is.False);

        var status = Site.Services.GetRequiredService<DataFolder>().BackupStatus;
        new BackupStatus(Clock.UtcNow, Clock.UtcNow, 1, "The disk is full.", Clock.UtcNow).Write(status);
        Assert.That((await boss.GetAsync("/Admin/Garage")).Text, Does.Contain("Last backup").And.Contain("The disk is full."));

        new BackupStatus(Clock.UtcNow, Clock.UtcNow, 1, null, Clock.UtcNow).Write(status);
        Clock.Move(TimeSpan.FromHours(30));
        Assert.That(await NoticeAsync(boss), Is.False, "the computer may have been off for a day");
        Assert.That((await boss.GetAsync("/Admin/Garage")).Text, Does.Contain("The backup service is silent"));

        // The service is dead and says nothing. The age of the last backup is enough.
        Clock.Move(TimeSpan.FromHours(19));
        Assert.That(await NoticeAsync(boss), Is.True);

        // Whoever makes the backups in another way turns it off.
        await using var quiet = await OpenGarageAsync([.. ThisDatabase(), "--Backup:Reminder", "false"]);
        using var there = new Browser(quiet.GetTestServer());
        await there.LogInAsync(Email, Password);
        Clock.Move(TimeSpan.FromHours(2));
        Assert.That(await NoticeAsync(there), Is.False);
    }

    private static string Name(DateOnly day) => $"garage-{day:yyyy-MM-dd}.dump";

    private static async Task<bool> NoticeAsync(Browser browser)
    {
        var page = await browser.GetAsync("/Admin/Customer");
        Assert.That(page.Document.QuerySelector("table"), Is.Not.Null, "the page itself has opened");
        return page.Text.Contains("Show this to the person who looks after the program");
    }
}
