using System.Net;
using System.Text.Json;
using GarageBuddy.Domain.Garages;
using GarageBuddy.Infrastructure.Data;
using GarageBuddy.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace GarageBuddy.IntegrationTests.Web;

/// <summary>The pages do what a person expects. On both databases, because every page asks something else of them.</summary>
[TestFixture(DatabaseProvider.PostgreSql)]
[TestFixture(DatabaseProvider.SqlServer)]
public sealed class PageTests(DatabaseProvider provider) : PageTestBase(provider)
{
    private IServiceScope _scope = null!;
    private Browser _administrator = null!;

    /// <summary>One record of each kind that has a form, and the page where it is edited.</summary>
    private Dictionary<string, EntityEntry> _records = null!;

    [OneTimeSetUp]
    public async Task SaveSamplesAndLogInAsync()
    {
        _scope = App.Services.CreateScope();
        await Samples.SaveAsync(_scope.ServiceProvider);
        var garage = Samples.Garage;
        garage.Version = 1;
        await _scope.ServiceProvider.GetRequiredService<GarageService>().UpdateAsync(garage);

        // Entity Framework remembers everything it has saved.
        _records = _scope.ServiceProvider.GetRequiredService<GarageDbContext>().ChangeTracker.Entries<Entity>().ToDictionary(
            record => record.Entity is Garage ? "/Admin/Garage/Edit" : $"/Admin/{record.Entity.GetType().Name}/Edit/{record.Entity.Id}",
            record => (EntityEntry)record);
        _administrator = await LogInAsAdministratorAsync();
    }

    [OneTimeTearDown]
    public void LogOut()
    {
        _administrator?.Dispose();
        _scope?.Dispose();
    }

    [Test]
    public async Task EveryPage_OpenedByTheAdministrator_ReturnsOk()
    {
        // The forms for an existing record are in the next test. These two only lead somewhere else after the login.
        foreach (var page in GetPageRoutes().Where(p => !p.IsForm && p.Action != "Edit").Where(p => p.Path is not ("/Account/Login" or "/Account/AfterLogin")))
        {
            Assert.That((await page.OpenAsync(_administrator)).Status, Is.EqualTo(HttpStatusCode.OK), page.Path);
        }
    }

    [Test]
    public async Task EveryEditForm_SavedAsItWasOpened_ChangesNothing()
    {
        var forms = GetPageRoutes().Where(p => p.IsForm && p.Action == "Edit" && p.Controller != "User").Select(p => p.Controller);
        Assert.That(forms, Is.SubsetOf(_records.Values.Select(r => r.Entity.GetType().Name)), "a new kind of record has to be added to Samples");

        foreach (var (path, record) in _records)
        {
            var before = GetFields(record);

            var saved = await _administrator.SubmitAsync(path, new { });
            await record.ReloadAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(saved.Status, Is.EqualTo(HttpStatusCode.Redirect), path);
                Assert.That(GetFields(record), Is.EqualTo(before), path);
            }
        }

        static List<string> GetFields(EntityEntry record) => [.. record.Properties.Select(p => $"{p.Metadata.Name}: {p.CurrentValue}")];
    }

    [Test]
    public async Task EveryEditForm_ChangedBySomeoneElseMeanwhile_IsRefused()
    {
        foreach (var path in _records.Keys)
        {
            // A form with an older version than the saved one.
            var refused = await _administrator.SubmitAsync(path, new { Version = 0 });

            Assert.That(refused.Text, Does.Contain("Someone else changed this record in the meantime."), path);
        }
    }

    [Test]
    public async Task Customer_CreatedAndEdited_IsShownInTheListAsText()
    {
        const string Name = "Иван <script>alert(1)</script> & \"синове\"";

        var created = await _administrator.SubmitAsync("/Admin/Customer/Create", new { Name });
        var row = (await _administrator.GetAsync(created.Location!)).Document.QuerySelectorAll("tr").Single(r => r.TextContent.Contains(Name));
        var edited = await _administrator.SubmitAsync(row.QuerySelector("a")!.GetAttribute("href")!, new { Phone = "0877 123 456" });
        var list = await _administrator.GetAsync(edited.Location!);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(list.Text, Does.Contain(Name).And.Contain("0877 123 456"));
            Assert.That(list.Html, Does.Not.Contain("<script>alert"));
        }
    }

    // The same names are in tables.js. When they differ, the table stays empty.
    [Test]
    public async Task BrandList_RowsForTheTable_HaveTheNamesThatTheScriptReads()
    {
        var response = await _administrator.GetAsync("/Admin/Brand/List?draw=7&skip=0&take=10&search=koda");

        var table = JsonElement.Parse(response.Html);
        var row = table.GetProperty("data").EnumerateArray().Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(table.EnumerateObject().Select(p => p.Name), Is.SupersetOf(["draw", "recordsFiltered", "data"]));
            Assert.That(row.EnumerateObject().Select(p => p.Name), Is.SupersetOf(["id", "name", "createdAt", "isActive"]));
        }
    }

    [Test]
    public async Task VehicleForm_CustomerIsMissing_ComesBackAsItWasFilledIn()
    {
        var page = await _administrator.SubmitAsync("/Admin/Vehicle/Create", new { Description = "няма клиент" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.Document.QuerySelector("[data-valmsg-for=CustomerId]")!.TextContent, Is.Not.Empty, "the message is next to the field");
            Assert.That(page.Text, Does.Contain("няма клиент"));
        }
    }
}
