using System.Net.Sockets;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace GarageBuddy.Infrastructure;

public enum DatabaseState
{
    /// <summary>The server answers, but the database is not there yet. It will be created.</summary>
    Missing,
    Empty,
    GarageBuddy,

    /// <summary>It holds tables of another program, which must not be touched.</summary>
    Foreign,
}

/// <summary>Tries a connection before it is accepted, and explains in plain words what is wrong with it.</summary>
public static class DatabaseCheck
{
    private const int OldestPostgreSql = 18;

    public static async Task<Result<DatabaseState>> RunAsync(DatabaseSettings settings, CancellationToken cancellation = default)
    {
        try
        {
            await using var db = DatabaseOptions.CreateContext(settings.Provider, OnlyOnce(settings));
            try
            {
                // Not the ready-made question whether the database exists: it repeats a wrong password for a whole minute.
                await db.Database.OpenConnectionAsync(cancellation);
            }
            catch (Exception exception) when (IsMissing(exception))
            {
                return DatabaseState.Missing;
            }

            if (db.Database.GetDbConnection() is NpgsqlConnection { PostgreSqlVersion.Major: < OldestPostgreSql } old)
            {
                return new Error("database_too_old", $"This is PostgreSQL {old.PostgreSqlVersion.Major}. Version {OldestPostgreSql} or newer is needed.");
            }

            var ours = db.Database.GetMigrations().ToHashSet();
            if ((await db.Database.GetAppliedMigrationsAsync(cancellation)).Any(ours.Contains))
            {
                return DatabaseState.GarageBuddy;
            }

            var tables = await db.Database.SqlQueryRaw<int>(settings.Provider == DatabaseProvider.PostgreSql
                ? """SELECT count(*)::int AS "Value" FROM pg_tables WHERE schemaname NOT IN ('pg_catalog', 'information_schema')"""
                : "SELECT count(*) AS [Value] FROM sys.tables WHERE is_ms_shipped = 0").SingleAsync(cancellation);
            return tables == 0 ? DatabaseState.Empty : DatabaseState.Foreign;
        }
        catch (Exception exception) when (Describe(exception) is { } problem)
        {
            return new Error("database_unavailable", problem);
        }
    }

    /// <summary>Null for an exception that has nothing to do with the connection.</summary>
    public static string? Describe(Exception exception) => exception switch
    {
        PostgresException { SqlState: PostgresErrorCodes.InvalidPassword or PostgresErrorCodes.InvalidAuthorizationSpecification } =>
            "The server refused the user name or the password.",
        PostgresException { SqlState: PostgresErrorCodes.InsufficientPrivilege } => "This user is not allowed to create the database or its tables.",
        PostgresException { SqlState: PostgresErrorCodes.CannotConnectNow } => "The server is still starting. Try again in a few seconds.",
        PostgresException problem => $"The server answered: {problem.MessageText}",
        SqlException { Number: 18456 } => "The server refused the user name or the password.",
        SqlException { Number: 262 or 1801 or 4060 } => "This user is not allowed to open or create the database.",
        SqlException { Number: -2146893019 or -2146893022 } =>
            "The server uses a certificate that nobody has signed. Mark that you trust it only if the server is yours.",
        SqlException { Number: > 0, Class: < 20 } problem => $"The server answered: {problem.Message}",
        SqlException or NpgsqlException or SocketException or TimeoutException =>
            "The server does not answer. Check the address and the port, and whether it accepts connections from this machine.",
        ArgumentException => "The connection details are not complete.",
        InvalidOperationException { InnerException: { } inner } => Describe(inner),
        _ => null,
    };

    private static bool IsMissing(Exception exception) =>
        exception is PostgresException { SqlState: PostgresErrorCodes.InvalidCatalogName } or SqlException { Number: 4060 }
        || (exception is InvalidOperationException { InnerException: { } inner } && IsMissing(inner));

    // The answer of this very moment: no repeating by the client and no remembered failure from the connection pool.
    private static string OnlyOnce(DatabaseSettings settings) => settings.Provider == DatabaseProvider.SqlServer
        ? new SqlConnectionStringBuilder(settings.ToConnectionString()) { Pooling = false, ConnectRetryCount = 0 }.ConnectionString
        : new NpgsqlConnectionStringBuilder(settings.ToConnectionString()) { Pooling = false }.ConnectionString;
}
