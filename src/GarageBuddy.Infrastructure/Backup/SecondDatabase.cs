using System.Text;
using Npgsql;

namespace GarageBuddy.Infrastructure;

/// <summary>A database beside the real one. A backup is restored there, only to try it out or to take the place of the real one.</summary>
internal sealed class SecondDatabase : IAsyncDisposable
{
    private readonly NpgsqlConnection server;
    private readonly string real;
    private readonly string trial;
    private readonly string aside;
    private bool isLocked;

    public SecondDatabase(string connection)
    {
        real = new NpgsqlConnectionStringBuilder(connection).Database!;

        // PostgreSQL cuts a longer name by itself, and a second name that is cut could mean the real database.
        if (Encoding.UTF8.GetByteCount(real) > DatabaseSettings.MaxNameLength)
        {
            throw new NotSupportedException($"Backups need a database with a name of at most {DatabaseSettings.MaxNameLength} letters.");
        }

        // Nobody would choose the first name for a database of their own, because whatever has it is dropped.
        (trial, aside) = (real + "_backup_check", AsideOf(connection));
        Connection = To(trial);
        server = new NpgsqlConnection(To("postgres"));

        // Without a pool, because a connection that waits in it would keep the database from being removed.
        string To(string database) =>
            new NpgsqlConnectionStringBuilder(connection) { Database = database, Pooling = false, CommandTimeout = 300 }.ConnectionString;
    }

    public string Connection { get; }

    public static string AsideOf(string connection) => new NpgsqlConnectionStringBuilder(connection).Database + "_before_restore";

    /// <summary>False when another backup or restore of this garage is under way.</summary>
    public async Task<bool> TryLockAsync(CancellationToken cancellation)
    {
        await server.OpenAsync(cancellation);

        // The lock belongs to this connection. PostgreSQL frees it when the connection ends, even if the program was killed.
        return isLocked = await AskAsync("SELECT pg_try_advisory_lock(hashtext(@name))", real, cancellation);
    }

    public async Task<Result> RestoreAsync(string file, CancellationToken cancellation)
    {
        try
        {
            await DropTrialAsync(cancellation);
            await RunAsync($"CREATE DATABASE {Quoted(trial)} TEMPLATE template0", cancellation);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.InsufficientPrivilege)
        {
            var user = new NpgsqlConnectionStringBuilder(Connection).Username;
            return new Error("backup_rights", $"Every backup is tried out in a second database, but the user {user} may not create one. Allow it once with: docker compose exec database psql -U postgres -c \"ALTER ROLE {user} CREATEDB\" (on a server of your own only what is in the quotes).");
        }

        return await PostgreSqlTools.RestoreAsync(Connection, file, cancellation);
    }

    public Task<bool> ExistsAsync(string database, CancellationToken cancellation) =>
        AskAsync("SELECT count(*) > 0 FROM pg_database WHERE datname = @name", database, cancellation);

    /// <summary>This database gets the name of the real one, all at once or not at all.</summary>
    /// <param name="dropsReal">The real one is dropped afterwards. Otherwise it is put aside.</param>
    /// <param name="cancellation">Stops it.</param>
    public async Task<Result> TakePlaceAsync(bool dropsReal, CancellationToken cancellation)
    {
        // A name can be changed only when nobody is inside. The site connects again by itself.
        await AskAsync("SELECT count(pg_terminate_backend(pid)) >= 0 FROM pg_stat_activity WHERE datname = @name AND usename = current_user", real, cancellation);

        await using var atOnce = await server.BeginTransactionAsync(cancellation);
        try
        {
            // Under the name of the trial it is dropped like one, but only after all this has succeeded.
            var moving = real + "_moving";
            await RenameAsync(real, moving, cancellation);
            await RenameAsync(trial, real, cancellation);
            await RenameAsync(moving, dropsReal ? trial : aside, cancellation);
            await atOnce.CommitAsync(cancellation);
            return Result.Success;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ObjectInUse)
        {
            return new Error("backup_in_use", "Somebody else is connected to the database, perhaps with a program for databases. Close it and try again.");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (isLocked && server.State == System.Data.ConnectionState.Open)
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

        await server.DisposeAsync();
    }

    private static string Quoted(string name) => new NpgsqlCommandBuilder().QuoteIdentifier(name);

    private Task DropTrialAsync(CancellationToken cancellation) => RunAsync($"DROP DATABASE IF EXISTS {Quoted(trial)} WITH (FORCE)", cancellation);

    private async Task RenameAsync(string from, string to, CancellationToken cancellation)
    {
        if (await ExistsAsync(from, cancellation))
        {
            await RunAsync($"ALTER DATABASE {Quoted(from)} RENAME TO {Quoted(to)}", cancellation);
        }
    }

    private async Task<bool> AskAsync(string sql, string name, CancellationToken cancellation)
    {
        await using var command = new NpgsqlCommand(sql, server) { Parameters = { new("name", name) } };
        return await command.ExecuteScalarAsync(cancellation) is true;
    }

    private async Task RunAsync(string sql, CancellationToken cancellation)
    {
        await using var command = new NpgsqlCommand(sql, server);
        await command.ExecuteNonQueryAsync(cancellation);
    }
}
