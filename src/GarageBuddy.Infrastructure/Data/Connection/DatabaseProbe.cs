using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace GarageBuddy.Infrastructure.Data.Connection;

/// <summary>Connects to a database and says what is in it, before anything uses it.</summary>
public static class DatabaseProbe
{
    /// <summary>The server does not answer or refuses the connection. The start asks again for a minute, because a container needs a while.</summary>
    public const string UnavailableCode = "database_unavailable";

    private const int OldestPostgreSql = 18;

    public static async Task<Result<DatabaseState>> ProbeAsync(DatabaseSettings settings, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = GarageDbContextFactory.Create(settings.Provider, GetProbeConnectionString(settings));
            try
            {
                // Not CanConnectAsync or ExistsAsync of Entity Framework, which retry a refused login for a minute.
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

            var known = db.Database.GetMigrations().ToHashSet();
            var applied = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();
            if (applied.Exists(known.Contains))
            {
                return applied.TrueForAll(known.Contains) ? DatabaseState.Compatible : DatabaseState.Newer;
            }

            var hasTables = await db.GetService<IRelationalDatabaseCreator>().HasTablesAsync(cancellationToken);
            return hasTables ? DatabaseState.Foreign : DatabaseState.Empty;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedColumn)
        {
            // Another program on Entity Framework has a table with the same name for its migrations, but with other columns.
            return DatabaseState.Foreign;
        }
        catch (InvalidConnectionStringException exception)
        {
            return new Error("database_settings", exception.Message);
        }
        catch (Exception exception) when (DatabaseErrors.Describe(exception) is { } problem)
        {
            return new Error(UnavailableCode, problem);
        }
    }

    /// <summary>Why the program cannot use a database that answers. Null when it can.</summary>
    public static string? GetUnusableReason(DatabaseState state)
    {
        return state switch
        {
            DatabaseState.Foreign => "The database holds tables of another program or of a very old GarageBuddy. Choose an empty one, or a new name and it will be created.",
            DatabaseState.Newer => "A newer version of GarageBuddy has already used this database. Start that version, or restore the backup made before it.",
            _ => null,
        };
    }

    // The answer of this very moment: the client does not retry and the connection pool does not remember a failure.
    internal static string GetProbeConnectionString(DatabaseSettings settings)
    {
        var connectionString = settings.ToConnectionString();
        return settings.Provider == DatabaseProvider.SqlServer
            ? new SqlConnectionStringBuilder(connectionString) { Pooling = false, ConnectRetryCount = 0 }.ConnectionString
            : new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false }.ConnectionString;
    }

    private static bool IsMissing(Exception exception)
    {
        return exception is PostgresException { SqlState: PostgresErrorCodes.InvalidCatalogName } or SqlException { Number: 4060 }
            || (exception is InvalidOperationException { InnerException: { } inner } && IsMissing(inner));
    }
}
