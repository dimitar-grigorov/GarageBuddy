using GarageBuddy.Application;
using GarageBuddy.Infrastructure;
using GarageBuddy.Infrastructure.Data;
using GarageBuddy.Infrastructure.Data.Seeding;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace GarageBuddy.IntegrationTests.Support;

/// <summary>Tests that call the services directly, without the web application. Every one of them runs twice, once on each database.</summary>
[TestFixture(DatabaseProvider.PostgreSql)]
[TestFixture(DatabaseProvider.SqlServer)]
public abstract class ServiceTestBase(DatabaseProvider provider) : DatabaseTestBase(provider)
{
    private readonly List<AsyncServiceScope> _scopes = [];
    private ServiceProvider _services = null!;

    protected static Guid CurrentUserId { get; } = Guid.CreateVersion7();

    [OneTimeSetUp]
    public async Task CreateDatabaseAsync()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.AddApplicationServices();
        builder.AddInfrastructureServices();
        builder.Services.AddSingleton<TimeProvider>(Clock);
        builder.Services.AddSingleton(Options.Create(Database));
        builder.Services.Replace(ServiceDescriptor.Scoped<ICurrentUser>(_ => new FakeCurrentUser(CurrentUserId)));
        _services = builder.Services.BuildServiceProvider(validateScopes: true);

        await GetService<GarageDbContext>().Database.MigrateAsync();
        await GetService<RolesSeeder>().SeedAsync();
    }

    [TearDown]
    public async Task DisposeScopesAsync()
    {
        foreach (var scope in _scopes)
        {
            await scope.DisposeAsync();
        }

        _scopes.Clear();
    }

    [OneTimeTearDown]
    public async Task DisposeServicesAsync()
    {
        await DisposeScopesAsync();
        if (_services is not null)
        {
            await _services.DisposeAsync();
        }
    }

    /// <summary>A new one every time, as if each call were another request, so that nothing is answered from memory.</summary>
    protected T GetService<T>()
        where T : notnull
    {
        var scope = _services.CreateAsyncScope();
        _scopes.Add(scope);
        return scope.ServiceProvider.GetRequiredService<T>();
    }

    /// <summary>Nothing that was entered is lost. The version is not entered, it is counted.</summary>
    protected static void AssertAllFieldsSaved<T>(T? saved, T entered)
    {
        var fields = typeof(T).GetProperties().Where(p => p.Name != "Version").ToList();
        var empty = fields.Where(p => p.GetValue(entered) is null).Select(p => p.Name);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(empty, Is.Empty, "an empty field cannot show that it was saved, so fill it in Samples");
            Assert.That(fields.Select(p => p.GetValue(saved)), Is.EqualTo(fields.Select(p => p.GetValue(entered))));
        }
    }

    protected async Task<Guid> CreateCustomerAsync(string name = "Иван Петров") =>
        (await GetService<CustomerService>().CreateAsync(new CustomerInput { Name = name })).Value;

    protected async Task<Guid> CreateBrandAsync(string? name = null) =>
        (await GetService<BrandService>().CreateAsync(new BrandInput { Name = name ?? CreateUniqueName("Brand") })).Value;

    protected async Task<Guid> CreateModelAsync(Guid brandId, string? name = null) =>
        (await GetService<BrandModelService>().CreateAsync(new BrandModelInput { BrandId = brandId, Name = name ?? CreateUniqueName("Model") })).Value;

    protected async Task<Guid> CreateUserAsync(string email, params string[] roles) =>
        (await GetService<UserService>().CreateAsync(new UserInput { Email = email, Password = Password, Roles = [.. roles] })).Value;

    /// <summary>Opens the user, changes something and saves, like the page does.</summary>
    protected async Task<Result> EditUserAsync(Guid id, Action<UserInput> change)
    {
        var input = (await GetService<UserService>().GetForEditAsync(id))!;
        change(input);
        return await GetService<UserService>().UpdateAsync(id, input);
    }

    protected static string CreateUniqueName(string prefix) => $"{prefix} {Guid.NewGuid():N}"[..30];
}
