using DotNet.Testcontainers.Containers;

using Microsoft.Data.SqlClient;

using Npgsql;

using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

[assembly: Parallelizable(ParallelScope.Fixtures)]
[assembly: LevelOfParallelism(6)]

namespace GarageBuddy.Tests;

/// <summary>
/// The two real database servers. Their addresses come from the variables below. Without them a container is started,
/// which needs only Docker.
/// </summary>
[SetUpFixture]
public sealed class TestServers
{
    private const string PostgreSqlVariable = "GARAGEBUDDY_TEST_POSTGRESQL";
    private const string SqlServerVariable = "GARAGEBUDDY_TEST_SQLSERVER";

    private static readonly List<IAsyncDisposable> Containers = [];
    private static string postgreSql = null!;
    private static string sqlServer = null!;

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        var addresses = await Task.WhenAll(
            AddressAsync(PostgreSqlVariable, () => new PostgreSqlBuilder("postgres:18").Build(), c => c.GetConnectionString()),
            AddressAsync(SqlServerVariable, () => new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build(), c => c.GetConnectionString()));
        (postgreSql, sqlServer) = (addresses[0], addresses[1]);
    }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        foreach (var container in Containers)
        {
            await container.DisposeAsync();
        }
    }

    /// <summary>A name that no other test uses. The database itself is not created yet.</summary>
    public static DatabaseSettings NewDatabase(DatabaseProvider provider)
    {
        var name = $"garagebuddy_test_{Guid.NewGuid():N}";
        return new DatabaseSettings
        {
            Provider = provider,
            ConnectionString = provider == DatabaseProvider.PostgreSql
                ? new NpgsqlConnectionStringBuilder(postgreSql) { Database = name, MaxPoolSize = 10 }.ConnectionString
                : new SqlConnectionStringBuilder(sqlServer) { InitialCatalog = name, MaxPoolSize = 10 }.ConnectionString,
        };
    }

    public static async Task DropAsync(DatabaseSettings database)
    {
        await using var db = DatabaseOptions.CreateContext(database.Provider, database.ToConnectionString());
        await db.Database.EnsureDeletedAsync();
    }

    private static async Task<string> AddressAsync<T>(string variable, Func<T> create, Func<T, string> address)
        where T : IContainer
    {
        if (Environment.GetEnvironmentVariable(variable) is { Length: > 0 } given)
        {
            return given;
        }

        var container = create();
        lock (Containers)
        {
            Containers.Add(container);
        }

        await container.StartAsync();
        return address(container);
    }
}
