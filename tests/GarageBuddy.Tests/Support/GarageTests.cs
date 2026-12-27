using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Tests;

/// <summary>Tests that work with the modules directly, once on each database.</summary>
[TestFixture(DatabaseProvider.PostgreSql)]
[TestFixture(DatabaseProvider.SqlServer)]
public abstract class GarageTests(DatabaseProvider provider)
{
    private ServiceProvider services = null!;

    protected static Guid UserId { get; } = Guid.CreateVersion7();

    protected ManualClock Clock { get; } = new();

    protected DatabaseSettings Database { get; private set; } = null!;

    protected DatabaseProvider Provider => provider;

    [OneTimeSetUp]
    public async Task CreateDatabaseAsync()
    {
        Database = TestServers.NewDatabase(provider);

        var collection = new ServiceCollection();
        collection.AddLogging();
        collection.AddSingleton<TimeProvider>(Clock);
        collection.AddGarageBuddy(new ConfigurationBuilder().Build());
        collection.AddSingleton(Options.Create(Database));
        collection.Replace(ServiceDescriptor.Scoped<ICurrentUser>(_ => new Someone()));
        services = collection.BuildServiceProvider(validateScopes: true);

        await UseAsync((GarageInstaller installer) => installer.MigrateAsync());
        await UseAsync((AdministratorSetup setup) => setup.CreateRolesAsync());
    }

    [OneTimeTearDown]
    public async Task DropDatabaseAsync()
    {
        if (services is not null)
        {
            await services.DisposeAsync();
        }

        if (Database is not null)
        {
            await TestServers.DropAsync(Database);
        }
    }

    /// <summary>Every call gets its own scope, like a request, so that nothing is answered from memory.</summary>
    protected async Task<TResult> UseAsync<TService, TResult>(Func<TService, Task<TResult>> work)
        where TService : notnull
    {
        await using var scope = services.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<TService>());
    }

    protected Task UseAsync<TService>(Func<TService, Task> work)
        where TService : notnull => UseAsync(async (TService service) =>
        {
            await work(service);
            return true;
        });

    protected Task<Guid> NewCustomerAsync(string name = "Иван Петров") =>
        UseAsync(async (CustomerService customers) => (await customers.CreateAsync(new CustomerInput { Name = name })).Value);

    protected Task<Guid> NewBrandAsync(string? name = null) =>
        UseAsync(async (BrandService brands) => (await brands.CreateAsync(new BrandInput { Name = name ?? Unique("Brand") })).Value);

    protected Task<Guid> NewModelAsync(Guid brandId, string? name = null) =>
        UseAsync(async (BrandModelService models) =>
            (await models.CreateAsync(new BrandModelInput { BrandId = brandId, Name = name ?? Unique("Model") })).Value);

    protected static string Unique(string start) => $"{start} {Guid.NewGuid():N}"[..30];

    private sealed class Someone : ICurrentUser
    {
        public Guid? Id => UserId;
    }
}
