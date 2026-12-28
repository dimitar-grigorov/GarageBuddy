using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using GarageBuddy.Infrastructure.Database;
using Microsoft.Data.SqlClient;
using Npgsql;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

[assembly: Parallelizable(ParallelScope.Fixtures)]
[assembly: LevelOfParallelism(6)]

namespace GarageBuddy.Tests;

/// <summary>Both databases and a mail server that delivers nothing: from the variables below or, without them, in Docker.</summary>
[SetUpFixture]
public sealed class TestServers
{
    private const string PostgreSqlVariable = "GARAGEBUDDY_TEST_POSTGRESQL";
    private const string SqlServerVariable = "GARAGEBUDDY_TEST_SQLSERVER";
    private const string MailVariable = "GARAGEBUDDY_TEST_MAIL";

    private static readonly List<IAsyncDisposable> Containers = [];
    private static string _postgreSql = null!;
    private static string _sqlServer = null!;

    /// <summary>The host, the port for sending and the port for reading, for example 127.0.0.1:1025:8025.</summary>
    public static string Mail { get; private set; } = null!;

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        var addresses = await Task.WhenAll(
            AddressAsync(PostgreSqlVariable, () => new PostgreSqlBuilder("postgres:18").Build(), c => c.GetConnectionString()),
            AddressAsync(SqlServerVariable, () => new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build(), c => c.GetConnectionString()),
            AddressAsync(
                MailVariable,
                () => new ContainerBuilder("axllent/mailpit:v1.35").WithPortBinding(1025, true).WithPortBinding(8025, true)
                    .WithEnvironment("MP_SMTP_AUTH_ACCEPT_ANY", "true").WithEnvironment("MP_SMTP_AUTH_ALLOW_INSECURE", "true")
                    .WithWaitStrategy(Wait.ForUnixContainer().UntilContainerIsHealthy()).Build(),
                c => $"{c.Hostname}:{c.GetMappedPublicPort(1025)}:{c.GetMappedPublicPort(8025)}"));
        (_postgreSql, _sqlServer, Mail) = (addresses[0], addresses[1], addresses[2]);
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
        var name = $"garagebuddy_test_{Guid.NewGuid():N}"[..DatabaseSettings.MaxNameLength];

        // The client of SQL Server asks for a missing database twice, and would wait ten seconds in between.
        return new DatabaseSettings
        {
            Provider = provider,
            ConnectionString = provider == DatabaseProvider.PostgreSql
                ? new NpgsqlConnectionStringBuilder(_postgreSql) { Database = name, MaxPoolSize = 10 }.ConnectionString
                : new SqlConnectionStringBuilder(_sqlServer) { InitialCatalog = name, MaxPoolSize = 10, ConnectRetryInterval = 1 }.ConnectionString,
        };
    }

    public static async Task DropAsync(DatabaseSettings database)
    {
        await using var db = GarageDatabase.CreateContext(database.Provider, database.ToConnectionString());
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
