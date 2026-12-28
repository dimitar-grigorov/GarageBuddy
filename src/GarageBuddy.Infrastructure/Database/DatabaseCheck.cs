using System.Net.Sockets;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace GarageBuddy.Infrastructure;

public enum DatabaseState
{
    /// <summary>The server answers, but the database is not there yet. It will be created.</summary>
    Missing,
    Empty,
    GarageBuddy,

    /// <summary>A later version of the program has already changed it. This one does not know its tables.</summary>
    Newer,

    /// <summary>It holds tables of another program, which must not be touched.</summary>
    Foreign,
}

/// <summary>Tries a connection before it is accepted, and explains in plain words what is wrong with it.</summary>
public static class DatabaseCheck
{
    private const int OldestPostgreSql = 18;

    public static async Task<Result<DatabaseState>> RunAsync(DatabaseSettings settings, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = GarageDatabase.CreateContext(settings.Provider, GetProbeConnectionString(settings));
            try
            {
                // The ready-made check for a missing database repeats a wrong password for a whole minute.
                await db.Database.OpenConnectionAsync(cancellationToken);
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
            var applied = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();
            if (applied.Exists(ours.Contains))
            {
                return applied.TrueForAll(ours.Contains) ? DatabaseState.GarageBuddy : DatabaseState.Newer;
            }

            return await db.GetService<IRelationalDatabaseCreator>().HasTablesAsync(cancellationToken) ? DatabaseState.Foreign : DatabaseState.Empty;
        }
        catch (Exception exception) when (Describe(exception) is { } problem)
        {
            return new Error("database_unavailable", problem);
        }
    }

    /// <summary>Why a garage cannot be opened in a database that answers. Null when it can.</summary>
    public static string? GetUnusableReason(DatabaseState state) => state switch
    {
        DatabaseState.Foreign => "The database holds tables of another program or of a very old GarageBuddy. Choose an empty one, or a new name and it will be created.",
        DatabaseState.Newer => "A newer version of GarageBuddy has already used this database. Start that version, or restore the backup made before it.",
        _ => null,
    };

    /// <summary>Null for an exception that has nothing to do with the connection.</summary>
    public static string? Describe(Exception exception) => exception switch
    {
        PostgresException { SqlState: PostgresErrorCodes.InvalidPassword or PostgresErrorCodes.InvalidAuthorizationSpecification } =>
            "The server refused the user name or the password.",
        PostgresException { SqlState: PostgresErrorCodes.InsufficientPrivilege } => "This user is not allowed to create the database or its tables.",
        PostgresException { SqlState: PostgresErrorCodes.CannotConnectNow } => "The server is still starting. Try again in a few seconds.",
        PostgresException problem => $"The server answered: {problem.MessageText}",
        SqlException { Number: 18456 } => "The server refused the user name or the password.",

        // 262: it may not create one. 4060: it may not open this one. 1801: it is there, but this user does not see it.
        SqlException { Number: 262 or 1801 or 4060 } => "This user is not allowed to open or create the database.",

        // The codes of Windows for an unknown issuer and for a certificate made for another name.
        SqlException { Number: -2146893019 or -2146893022 } =>
            "The certificate of the server is self-signed or made for another name. Mark that you trust it only if the server is yours.",
        SqlException { Number: > 0, Class: < 20 } problem => $"The server answered: {problem.Message}",

        // The exception inside this one says only "Success" on Linux.
        SqlException problem => DescribeNoConnection(problem.Message),
        NpgsqlException or SocketException or TimeoutException => DescribeNoConnection(exception.GetBaseException().Message),

        // Without the reason, because the "unknown name" in it can be a part of a password with ; inside.
        ArgumentException or FormatException or OverflowException =>
            "The connection details cannot be read. Something is missing or mistyped, or a password with ; in it is not in quotes.",
        InvalidOperationException { InnerException: { } inner } => Describe(inner),
        _ => null,
    };

    private static string DescribeNoConnection(string reason) =>
        $"There is no connection to the server. Check the address, the port and whether it accepts connections from this machine. The reason: {reason}";

    private static bool IsMissing(Exception exception)
    {
        return exception is PostgresException { SqlState: PostgresErrorCodes.InvalidCatalogName } or SqlException { Number: 4060 }
            || (exception is InvalidOperationException { InnerException: { } inner } && IsMissing(inner));
    }

    // The answer of this very moment: no repeating by the client and no remembered failure from the connection pool.
    internal static string GetProbeConnectionString(DatabaseSettings settings)
    {
        return settings.Provider == DatabaseProvider.SqlServer
            ? new SqlConnectionStringBuilder(settings.ToConnectionString()) { Pooling = false, ConnectRetryCount = 0 }.ConnectionString
            : new NpgsqlConnectionStringBuilder(settings.ToConnectionString()) { Pooling = false }.ConnectionString;
    }
}
