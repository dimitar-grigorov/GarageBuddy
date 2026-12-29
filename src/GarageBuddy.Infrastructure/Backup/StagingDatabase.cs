using System.Text;
using GarageBuddy.Infrastructure.Data.Connection;
using Npgsql;

namespace GarageBuddy.Infrastructure.Backup;

/// <summary>A second database beside the current one. A backup is restored in it, to verify it or to take the place of the current one.</summary>
internal sealed class StagingDatabase : IAsyncDisposable
{
    private readonly NpgsqlConnection _server;
    private readonly string _currentName;
    private readonly string _stagingName;
    private readonly string _previousName;
    private bool _isLocked;

    public StagingDatabase(string connectionString)
    {
        _currentName = new NpgsqlConnectionStringBuilder(connectionString).Database!;

        // PostgreSQL cuts a longer name by itself, and a second name that is cut could mean the current database.
        if (Encoding.UTF8.GetByteCount(_currentName) > DatabaseSettings.MaxNameLength)
        {
            throw new NotSupportedException($"Backups need a database with a name of at most {DatabaseSettings.MaxNameLength} letters.");
        }

        // A name that nobody would choose for a database of their own, because whatever has it is dropped.
        _stagingName = _currentName + "_backup_check";
        _previousName = GetPreviousName(connectionString);
        ConnectionString = WithDatabase(connectionString, _stagingName);
        _server = new NpgsqlConnection(WithDatabase(connectionString, "postgres"));
    }

    public string ConnectionString { get; }

    public static string GetPreviousName(string connectionString) =>
        new NpgsqlConnectionStringBuilder(connectionString).Database + "_before_restore";

    /// <summary>False when another backup or restore of this database is under way.</summary>
    public async Task<bool> TryLockAsync(CancellationToken cancellationToken)
    {
        await _server.OpenAsync(cancellationToken);

        // The lock belongs to this connection. PostgreSQL frees it when the connection ends, even if the program was killed.
        _isLocked = await QueryAsync("SELECT pg_try_advisory_lock(hashtext(@name))", _currentName, cancellationToken);
        return _isLocked;
    }

    public async Task<Result> RestoreAsync(string file, CancellationToken cancellationToken)
    {
        try
        {
            await DropAsync(cancellationToken);
            await ExecuteAsync($"CREATE DATABASE {Quote(_stagingName)} TEMPLATE template0", cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.InsufficientPrivilege)
        {
            var user = new NpgsqlConnectionStringBuilder(ConnectionString).Username;
            return new Error("backup_rights", $"Every backup is tried out in a second database, but the user {user} may not create one. Allow it once with: docker compose exec database psql -U postgres -c \"ALTER ROLE {user} CREATEDB\" (on a server of your own only what is in the quotes).");
        }

        return await PostgreSqlTools.RestoreAsync(ConnectionString, file, cancellationToken);
    }

    public Task<bool> ExistsAsync(string database, CancellationToken cancellationToken) =>
        QueryAsync("SELECT count(*) > 0 FROM pg_database WHERE datname = @name", database, cancellationToken);

    /// <summary>Gives this database the name of the current one, all at once or not at all. The current one is dropped or stays under the previous name.</summary>
    public async Task<Result> ReplaceCurrentAsync(bool dropCurrent, CancellationToken cancellationToken)
    {
        // A name can be changed only when nobody is connected. The site connects again by itself.
        await QueryAsync("SELECT count(pg_terminate_backend(pid)) >= 0 FROM pg_stat_activity WHERE datname = @name AND usename = current_user", _currentName, cancellationToken);

        await using var transaction = await _server.BeginTransactionAsync(cancellationToken);
        try
        {
            // DROP DATABASE does not work in a transaction. Under the staging name the current one is dropped at the end, after all this has succeeded.
            var temporaryName = _currentName + "_moving";
            await RenameAsync(_currentName, temporaryName, cancellationToken);
            await RenameAsync(_stagingName, _currentName, cancellationToken);
            await RenameAsync(temporaryName, dropCurrent ? _stagingName : _previousName, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Result.Success;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ObjectInUse)
        {
            return new Error("backup_in_use", "Somebody else is connected to the database, perhaps with a program for databases. Close it and try again.");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_isLocked && _server.State == System.Data.ConnectionState.Open)
        {
            try
            {
                await DropAsync(CancellationToken.None);
            }
            catch (NpgsqlException)
            {
                // The work is done. The next run drops this database first.
            }
        }

        await _server.DisposeAsync();
    }

    // Without a pool, because a connection that waits in it would keep the database from being dropped.
    private static string WithDatabase(string connectionString, string database) =>
        new NpgsqlConnectionStringBuilder(connectionString) { Database = database, Pooling = false, CommandTimeout = 300 }.ConnectionString;

    private static string Quote(string name) => new NpgsqlCommandBuilder().QuoteIdentifier(name);

    private Task DropAsync(CancellationToken cancellationToken) =>
        ExecuteAsync($"DROP DATABASE IF EXISTS {Quote(_stagingName)} WITH (FORCE)", cancellationToken);

    private async Task RenameAsync(string from, string to, CancellationToken cancellationToken)
    {
        if (await ExistsAsync(from, cancellationToken))
        {
            await ExecuteAsync($"ALTER DATABASE {Quote(from)} RENAME TO {Quote(to)}", cancellationToken);
        }
    }

    private async Task<bool> QueryAsync(string sql, string name, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, _server) { Parameters = { new("name", name) } };
        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }

    private async Task ExecuteAsync(string sql, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, _server);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
