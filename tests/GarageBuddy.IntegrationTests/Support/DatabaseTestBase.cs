using GarageBuddy.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Time.Testing;
using Npgsql;

namespace GarageBuddy.IntegrationTests.Support;

/// <summary>Every test class has a database of its own, removed at the end, and a clock that moves only when a test says so.</summary>
public abstract class DatabaseTestBase(DatabaseProvider provider)
{
    protected const string Password = "lipa kamion reka 7";
    protected const string NewPassword = "zelena kotva 19 mart";

    protected FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 3, 2, 8, 30, 0, TimeSpan.Zero));

    protected DatabaseProvider Provider => provider;

    /// <summary>The name is not used by any other test. The database itself is not created yet.</summary>
    protected DatabaseSettings Database { get; private set; } = null!;

    [OneTimeSetUp]
    public void ChooseDatabase()
    {
        var name = $"garagebuddy_test_{Guid.NewGuid():N}"[..DatabaseSettings.MaxNameLength];

        // The client of SQL Server asks for a missing database twice, and would wait ten seconds in between.
        Database = new DatabaseSettings
        {
            Provider = provider,
            ConnectionString = provider == DatabaseProvider.PostgreSql
                ? new NpgsqlConnectionStringBuilder(TestServers.PostgreSql) { Database = name, MaxPoolSize = 10 }.ConnectionString
                : new SqlConnectionStringBuilder(TestServers.SqlServer) { InitialCatalog = name, MaxPoolSize = 10, ConnectRetryInterval = 1 }.ConnectionString,
        };
    }

    [OneTimeTearDown]
    public async Task DropDatabaseAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.EnsureDeletedAsync();
    }

    /// <summary>A look at the database past the application.</summary>
    protected GarageDbContext CreateDbContext() => GarageDbContextFactory.Create(Provider, Database.ToConnectionString());

    /// <summary>As a version before this one has left it: only with the first migration.</summary>
    protected async Task<GarageDbContext> CreateOlderDatabaseAsync()
    {
        var db = CreateDbContext();
        var migrations = db.Database.GetMigrations().ToList();
        Assume.That(migrations, Has.Count.GreaterThan(1), "after the migrations are joined there is no older version to start from");
        await db.Database.MigrateAsync(migrations[0]);
        return db;
    }
}
