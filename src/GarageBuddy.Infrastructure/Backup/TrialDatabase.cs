using System.Text;
using GarageBuddy.Infrastructure.Database;
using Npgsql;

namespace GarageBuddy.Infrastructure.Backup;

/// <summary>A database beside the real one. A backup is restored there, only to try it out or to take the place of the real one.</summary>
internal sealed class TrialDatabase : IAsyncDisposable
{
    private readonly NpgsqlConnection _server;
    private readonly string _originalName;
    private readonly string _trialName;
    private readonly string _asideName;
    private bool _isLocked;

    public TrialDatabase(string connection)
    {
        _originalName = new NpgsqlConnectionStringBuilder(connection).Database!;

        // PostgreSQL cuts a longer name by itself, and a second name that is cut could mean the real database.
        if (Encoding.UTF8.GetByteCount(_originalName) > DatabaseSettings.MaxNameLength)
        {
            throw new NotSupportedException($"Backups need a database with a name of at most {DatabaseSettings.MaxNameLength} letters.");
        }

        // Nobody would choose the first name for a database of their own, because whatever has it is dropped.
        (_trialName, _asideName) = (_originalName + "_backup_check", GetAsideName(connection));
        ConnectionString = To(_trialName);
        _server = new NpgsqlConnection(To("postgres"));

        // Without a pool, because a connection that waits in it would keep the database from being removed.
        string To(string database) =>
            new NpgsqlConnectionStringBuilder(connection) { Database = database, Pooling = false, CommandTimeout = 300 }.ConnectionString;
    }

    public string ConnectionString { get; }

    public static string GetAsideName(string connection) => new NpgsqlConnectionStringBuilder(connection).Database + "_before_restore";

    /// <summary>False when another backup or restore of this garage is under way.</summary>
    public async Task<bool> TryLockAsync(CancellationToken cancellationToken)
    {
        await _server.OpenAsync(cancellationToken);

        // The lock belongs to this connection. PostgreSQL frees it when the connection ends, even if the program was killed.
        return _isLocked = await QueryAsync("SELECT pg_try_advisory_lock(hashtext(@name))", _originalName, cancellationToken);
    }

    public async Task<Result> RestoreAsync(string file, CancellationToken cancellationToken)
    {
        try
        {
            await DropTrialAsync(cancellationToken);
            await RunAsync($"CREATE DATABASE {Quote(_trialName)} TEMPLATE template0", cancellationToken);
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

    /// <summary>This database gets the name of the real one, all at once or not at all.</summary>
    /// <param name="dropOriginal">The real one is dropped afterwards. Otherwise it is put aside.</param>
    /// <param name="cancellationToken">Stops it.</param>
    public async Task<Result> ReplaceOriginalAsync(bool dropOriginal, CancellationToken cancellationToken)
    {
        // A name can be changed only when nobody is inside. The site connects again by itself.
        await QueryAsync("SELECT count(pg_terminate_backend(pid)) >= 0 FROM pg_stat_activity WHERE datname = @name AND usename = current_user", _originalName, cancellationToken);

        await using var atOnce = await _server.BeginTransactionAsync(cancellationToken);
        try
        {
            // Under the name of the trial it is dropped like one, but only after all this has succeeded.
            var moving = _originalName + "_moving";
            await RenameAsync(_originalName, moving, cancellationToken);
            await RenameAsync(_trialName, _originalName, cancellationToken);
            await RenameAsync(moving, dropOriginal ? _trialName : _asideName, cancellationToken);
            await atOnce.CommitAsync(cancellationToken);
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
                await DropTrialAsync(CancellationToken.None);
            }
            catch (NpgsqlException)
            {
                // The work is done, and the next one begins with the same.
            }
        }

        await _server.DisposeAsync();
    }

    private static string Quote(string name) => new NpgsqlCommandBuilder().QuoteIdentifier(name);

    private Task DropTrialAsync(CancellationToken cancellationToken) => RunAsync($"DROP DATABASE IF EXISTS {Quote(_trialName)} WITH (FORCE)", cancellationToken);

    private async Task RenameAsync(string from, string to, CancellationToken cancellationToken)
    {
        if (await ExistsAsync(from, cancellationToken))
        {
            await RunAsync($"ALTER DATABASE {Quote(from)} RENAME TO {Quote(to)}", cancellationToken);
        }
    }

    private async Task<bool> QueryAsync(string sql, string name, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, _server) { Parameters = { new("name", name) } };
        return await command.ExecuteScalarAsync(cancellationToken) is true;
    }

    private async Task RunAsync(string sql, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, _server);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
