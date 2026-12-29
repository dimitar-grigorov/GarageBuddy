using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Testcontainers.MsSql;
using Testcontainers.PostgreSql;

[assembly: Parallelizable(ParallelScope.Fixtures)]
[assembly: LevelOfParallelism(6)]

namespace GarageBuddy.IntegrationTests;

/// <summary>Both databases and a mail server that delivers nothing: from the variables below or, without them, in Docker.
/// It is not in Support, because NUnit runs a SetUpFixture once for its namespace and those below it.</summary>
[SetUpFixture]
public sealed class TestServers
{
    private const string PostgreSqlVariable = "GARAGEBUDDY_TEST_POSTGRESQL";
    private const string SqlServerVariable = "GARAGEBUDDY_TEST_SQLSERVER";
    private const string MailVariable = "GARAGEBUDDY_TEST_MAIL";

    private static readonly List<IAsyncDisposable> Containers = [];

    public static string PostgreSql { get; private set; } = null!;

    public static string SqlServer { get; private set; } = null!;

    /// <summary>The host, the port for sending and the port for reading, for example 127.0.0.1:1025:8025.</summary>
    public static string Mail { get; private set; } = null!;

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        var addresses = await Task.WhenAll(
            UseOrStartAsync(PostgreSqlVariable, () => new PostgreSqlBuilder("postgres:18-trixie").Build(), c => c.GetConnectionString()),
            UseOrStartAsync(SqlServerVariable, () => new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build(), c => c.GetConnectionString()),
            UseOrStartAsync(
                MailVariable,
                () => new ContainerBuilder("axllent/mailpit:v1.35").WithPortBinding(1025, true).WithPortBinding(8025, true)
                    .WithEnvironment("MP_SMTP_AUTH_ACCEPT_ANY", "true").WithEnvironment("MP_SMTP_AUTH_ALLOW_INSECURE", "true")
                    .WithWaitStrategy(Wait.ForUnixContainer().UntilContainerIsHealthy()).Build(),
                c => $"{c.Hostname}:{c.GetMappedPublicPort(1025)}:{c.GetMappedPublicPort(8025)}"));
        (PostgreSql, SqlServer, Mail) = (addresses[0], addresses[1], addresses[2]);
    }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        foreach (var container in Containers)
        {
            await container.DisposeAsync();
        }
    }

    private static async Task<string> UseOrStartAsync<T>(string variable, Func<T> createContainer, Func<T, string> getAddress)
        where T : IContainer
    {
        if (Environment.GetEnvironmentVariable(variable) is { Length: > 0 } address)
        {
            return address;
        }

        var container = createContainer();
        lock (Containers)
        {
            Containers.Add(container);
        }

        await container.StartAsync();
        return getAddress(container);
    }
}
