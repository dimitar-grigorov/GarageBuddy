using Microsoft.Extensions.Logging.Abstractions;

namespace GarageBuddy.Tests.Modules;

[TestFixture(DatabaseProvider.PostgreSql)]
[TestFixture(DatabaseProvider.SqlServer)]
public sealed class InstallationTests(DatabaseProvider provider)
{
    private DatabaseSettings database = null!;

    [SetUp]
    public void ChooseName() => database = TestServers.NewDatabase(provider);

    [TearDown]
    public Task DropAsync() => TestServers.DropAsync(database);

    [Test]
    public async Task An_empty_server_becomes_a_garage_ready_to_work()
    {
        var input = Input();
        input.LoadDemoCustomers = true;

        var result = await InstallAsync(input);
        var again = await InstallAsync(input);

        await using var db = DatabaseOptions.CreateContext(provider, database.ToConnectionString());
        Assert.That(result.Succeeded, Is.True);
        Assert.That(again.Succeeded, Is.False, "nobody can take over a garage by repeating the setup");
        Assert.That(await db.Set<Garage>().Select(g => g.Name).SingleAsync(), Is.EqualTo("Сервиз Иванов"));
        Assert.That(await db.Set<Brand>().CountAsync(), Is.GreaterThan(100));
        Assert.That(await db.Set<BrandModel>().CountAsync(), Is.GreaterThan(2000));
        Assert.That(await db.Set<FuelType>().CountAsync(), Is.GreaterThan(3));
        Assert.That(await db.Set<Customer>().CountAsync(), Is.EqualTo(10));
        Assert.That(await db.Set<User>().CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task A_refused_password_leaves_the_setup_open()
    {
        var input = Input();
        input.Password = "password1234";

        var refused = await InstallAsync(input);
        var installed = await GarageInstaller.UseAsync(database, NullLoggerFactory.Instance, i => i.IsInstalledAsync());
        var accepted = await InstallAsync(Input());

        Assert.That(refused.Errors.Single().Field, Is.EqualTo(nameof(InstallationInput.Password)));
        Assert.That(installed, Is.False);
        Assert.That(accepted.Succeeded, Is.True);
    }

    [Test]
    public async Task Without_the_ready_lists_nothing_extra_is_added()
    {
        var input = Input();
        input.LoadCatalogue = false;

        await InstallAsync(input);

        await using var db = DatabaseOptions.CreateContext(provider, database.ToConnectionString());
        Assert.That(await db.Set<Brand>().AnyAsync(), Is.False);
        Assert.That(await db.Set<Customer>().AnyAsync(), Is.False);
    }

    private Task<Result> InstallAsync(InstallationInput input) =>
        GarageInstaller.UseAsync(database, NullLoggerFactory.Instance, async installer =>
        {
            await installer.MigrateAsync();
            return await installer.InstallAsync(input);
        });

    private static InstallationInput Input() =>
        new() { GarageName = "Сервиз Иванов", Email = "ivan@example.com", Password = "lipa kamion reka 7" };
}
