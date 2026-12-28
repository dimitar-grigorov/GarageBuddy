using GarageBuddy.Infrastructure;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Infrastructure.Installation;
using GarageBuddy.Vehicles.Catalogue;
using GarageBuddy.Vehicles.Customers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Tests.Support;

/// <summary>Tests that work with the modules directly. Every one of them runs twice, once on each database.</summary>
[TestFixture(DatabaseProvider.PostgreSql)]
[TestFixture(DatabaseProvider.SqlServer)]
public abstract class GarageTestBase(DatabaseProvider provider)
{
    private readonly List<AsyncServiceScope> _requests = [];
    private ServiceProvider _services = null!;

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
        _services = collection.BuildServiceProvider(validateScopes: true);

        await Service<GarageInstaller>().MigrateAsync();
        await Service<AdministratorSetup>().CreateRolesAsync();
    }

    [TearDown]
    public async Task EndRequestsAsync()
    {
        foreach (var request in _requests)
        {
            await request.DisposeAsync();
        }

        _requests.Clear();
    }

    [OneTimeTearDown]
    public async Task DropDatabaseAsync()
    {
        await EndRequestsAsync();
        if (_services is not null)
        {
            await _services.DisposeAsync();
        }

        if (Database is not null)
        {
            await TestServers.DropAsync(Database);
        }
    }

    /// <summary>A new one every time, as if each call were another request, so that nothing is answered from memory.</summary>
    protected T Service<T>()
        where T : notnull
    {
        var request = _services.CreateAsyncScope();
        _requests.Add(request);
        return request.ServiceProvider.GetRequiredService<T>();
    }

    /// <summary>Nothing that was entered is lost. The version is not entered, it is counted.</summary>
    protected static void AssertSame<T>(T? saved, T entered)
        where T : RecordInput
    {
        var empty = typeof(T).GetProperties().Where(p => p.GetValue(entered) is null).Select(p => p.Name);
        Assert.That(empty, Is.Empty, "an empty field cannot show that it was saved, so fill it in Samples");
        Assert.That(saved, Is.EqualTo(entered).UsingPropertiesComparer<T>(c => c.Excluding(i => i.Version)));
    }

    protected async Task<Guid> CreateCustomerAsync(string name = "Иван Петров") =>
        (await Service<CustomerService>().CreateAsync(new CustomerInput { Name = name })).Value;

    protected async Task<Guid> CreateBrandAsync(string? name = null) =>
        (await Service<BrandService>().CreateAsync(new BrandInput { Name = name ?? Unique("Brand") })).Value;

    protected async Task<Guid> CreateModelAsync(Guid brandId, string? name = null) =>
        (await Service<BrandModelService>().CreateAsync(new BrandModelInput { BrandId = brandId, Name = name ?? Unique("Model") })).Value;

    protected static string Unique(string start) => $"{start} {Guid.NewGuid():N}"[..30];

    private sealed class Someone : ICurrentUser
    {
        public Guid? Id => UserId;
    }
}
