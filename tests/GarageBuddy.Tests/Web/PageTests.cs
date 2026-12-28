using System.Net;
using System.Text.Json;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Tests.Support;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace GarageBuddy.Tests.Web;

/// <summary>The pages do what a person expects. On both databases, because every page asks something else of them.</summary>
[TestFixture(DatabaseProvider.PostgreSql)]
[TestFixture(DatabaseProvider.SqlServer)]
public sealed class PageTests(DatabaseProvider provider) : SiteTestBase(provider)
{
    [Test]
    public async Task Every_page_opens()
    {
        using var boss = await BossAsync();

        // The forms for an existing record are in the next test. These two only lead somewhere else after the login.
        foreach (var page in Pages().Where(p => !p.IsForm && p.Action != "Edit").Where(p => p.Path is not ("/Account/Login" or "/Account/Start")))
        {
            Assert.That((await page.OpenAsync(boss)).Status, Is.EqualTo(HttpStatusCode.OK), page.Path);
        }
    }

    [Test]
    public async Task A_form_that_is_opened_and_saved_changes_nothing()
    {
        using var boss = await BossAsync();
        await using var scope = Site.Services.CreateAsyncScope();
        await Samples.SaveAsync(scope.ServiceProvider);
        var garage = Samples.Garage;
        garage.Version = 1;
        await scope.ServiceProvider.GetRequiredService<GarageService>().UpdateAsync(garage);

        // Entity Framework remembers everything it has saved, so this is one record of each kind.
        var records = scope.ServiceProvider.GetRequiredService<DbContext>().ChangeTracker.Entries<Entity>().ToList();
        var forms = Pages().Where(p => p.IsForm && p.Action == "Edit" && p.Controller != "User").Select(p => p.Controller);
        Assert.That(forms, Is.SubsetOf(records.Select(r => r.Entity.GetType().Name)), "a new kind of record has to be added to Samples");

        foreach (var record in records)
        {
            var path = record.Entity is Garage ? "/Admin/Garage" : $"/Admin/{record.Entity.GetType().Name}/Edit/{record.Entity.Id}";
            var before = Fields(record);

            var saved = await boss.SubmitAsync(path, new { });
            await record.ReloadAsync();

            Assert.That(saved.Status, Is.EqualTo(HttpStatusCode.Redirect), path);
            Assert.That(Fields(record), Is.EqualTo(before), path);
        }

        static List<string> Fields(EntityEntry record) => [.. record.Properties.Select(p => $"{p.Metadata.Name}: {p.CurrentValue}")];
    }

    [Test]
    public async Task A_customer_is_entered_listed_and_changed()
    {
        using var boss = await BossAsync();
        const string Name = "Иван <script>alert(1)</script> & \"синове\"";

        var created = await boss.SubmitAsync("/Admin/Customer/Create", new { Name, Phone = "0888 123 456" });
        var list = await boss.GetAsync(created.Location!);
        var edit = list.Document.QuerySelectorAll("tr").Single(row => row.TextContent.Contains(Name)).QuerySelector("a")!.GetAttribute("href")!;
        var changed = await boss.SubmitAsync(edit, new { Phone = "0899 000 000" });
        var after = await boss.GetAsync(changed.Location!);
        var stale = await boss.SubmitAsync(edit, new { Phone = "0877 000 000", Version = 1 });

        Assert.That(MessageOn(list), Is.EqualTo("The customer was created."));
        Assert.That(list.Html, Does.Not.Contain("<script>alert"));
        Assert.That(MessageOn(after), Is.EqualTo("The customer was changed."));
        Assert.That(after.Text, Does.Contain("0899 000 000"));
        Assert.That(stale.Text, Does.Contain("Someone else changed this record in the meantime."));

        static string? MessageOn(Page page) => page.Document.QuerySelector("#notification")?.GetAttribute("data-text");
    }

    [Test]
    public async Task A_long_table_gets_its_rows_with_the_names_that_its_script_reads()
    {
        using var boss = await BossAsync();
        await boss.SubmitAsync("/Admin/Brand/Create", new { Name = "Wartburg" });
        await boss.SubmitAsync("/Admin/Brand/Create", new { Name = "Trabant" });

        var answer = await boss.GetAsync("/Admin/Brand/List?draw=7&skip=0&take=10&search=wart");

        // These names are in tables.js too. When they differ, the table stays empty.
        var table = JsonElement.Parse(answer.Html);
        var row = table.GetProperty("data").EnumerateArray().Single();
        Assert.That(table.GetProperty("draw").GetInt32(), Is.EqualTo(7));
        Assert.That(table.GetProperty("recordsFiltered").GetInt32(), Is.EqualTo(1));
        Assert.That(row.GetProperty("name").GetString(), Is.EqualTo("Wartburg"));
        Assert.That(row.GetProperty("isActive").GetBoolean(), Is.True);
        Assert.That(row.TryGetProperty("id", out _) && row.TryGetProperty("createdAt", out _), Is.True);
    }

    [Test]
    public async Task A_refused_form_comes_back_as_it_was_filled_in()
    {
        using var boss = await BossAsync();
        await boss.SubmitAsync("/Admin/Customer/Create", new { Name = "Собственик" });

        var page = await boss.SubmitAsync("/Admin/Vehicle/Create", new { Description = "няма клиент" });

        Assert.That(page.Status, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(page.Document.QuerySelector("[data-valmsg-for=CustomerId]")!.TextContent, Is.Not.Empty, "the message is next to the field");
        Assert.That(page.Text, Does.Contain("няма клиент").And.Contain("Собственик"));
    }

    [Test]
    public async Task A_record_that_is_missing_is_reported_nicely()
    {
        using var boss = await BossAsync();

        var page = await boss.GetAsync($"/Admin/Customer/Edit/{Guid.NewGuid()}");

        Assert.That(page.Status, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(page.Text, Does.Contain("There is no such page or record."));
    }
}
