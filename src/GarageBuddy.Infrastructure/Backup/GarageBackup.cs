using System.ComponentModel;
using GarageBuddy.Access;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Infrastructure;

/// <summary>Makes a backup of the garage and brings the garage back from one.</summary>
public sealed class GarageBackup(IOptions<DatabaseSettings> database, ILoggerFactory loggers)
{
    private static readonly Error OnlyPostgreSql =
        new("backup_server", "GarageBuddy makes backups only of PostgreSQL. Use the tools of your database server.");

    /// <summary>The garage from before a restore stays in this database when it could not be kept in a file. The program never removes it.</summary>
    public string Aside => SecondDatabase.AsideOf(database.Value.ToConnectionString());

    /// <summary>The file gets its name only after it was restored in a second database to try it out.</summary>
    public Task<Result> MakeAsync(string file, CancellationToken cancellation = default)
    {
        return WithSecondAsync(
            async second =>
            {
                var unfinished = Path.Combine(Path.GetDirectoryName(file)!, "unfinished");
                try
                {
                    CreatePrivate(unfinished);
                    var result = await PostgreSqlTools.DumpAsync(database.Value.ToConnectionString(), unfinished, cancellation);
                    if (result.Succeeded)
                    {
                        result = await second.RestoreAsync(unfinished, cancellation);
                    }

                    if (result.Succeeded)
                    {
                        File.Move(unfinished, file, overwrite: true);
                    }

                    return result;
                }
                finally
                {
                    File.Delete(unfinished);
                }
            },
            cancellation);
    }

    /// <summary>The garage works with its database until the restored one is ready to take its place.</summary>
    /// <param name="file">The backup.</param>
    /// <param name="isKept">The garage as it is now is in a file, so its database is no longer needed.</param>
    /// <param name="cancellation">Stops it.</param>
    public Task<Result> RestoreAsync(string file, bool isKept, CancellationToken cancellation = default)
    {
        return WithSecondAsync(
            async second =>
            {
                if (!isKept && await second.ExistsAsync(Aside, cancellation))
                {
                    return new Error("backup_aside", $"The database {Aside} already holds a garage that could not be kept in a file. Correct what stops the backups, or remove that database if nobody needs it.");
                }

                if (await second.RestoreAsync(file, cancellation) is { Succeeded: false } failed)
                {
                    return failed;
                }

                var restored = new DatabaseSettings { Provider = DatabaseProvider.PostgreSql, ConnectionString = second.Connection };
                if (await DatabaseCheck.RunAsync(restored, cancellation) is not { Succeeded: true, Value: DatabaseState.GarageBuddy })
                {
                    return new Error("backup_newer", "This backup is from a newer version of GarageBuddy or from another program. Install the version that made it first.");
                }

                // A backup of an older version gets what this one has added.
                var isReady = await GarageInstaller.UseAsync(restored, loggers, async installer =>
                {
                    await installer.MigrateAsync(cancellation);
                    return await installer.IsInstalledAsync(cancellation);
                });
                if (!isReady)
                {
                    return new Error("backup_empty", "There is no administrator in this backup, so nobody could log in.");
                }

                return await second.TakePlaceAsync(isKept, cancellation);
            },
            cancellation);
    }

    /// <summary>Is there anything to keep. It asks only for a table that every version has, because the database may wait for an upgrade.</summary>
    public async Task<Result<bool>> HasGarageAsync(CancellationToken cancellation = default)
    {
        if (database.Value.Provider != DatabaseProvider.PostgreSql)
        {
            return OnlyPostgreSql;
        }

        var state = await DatabaseCheck.RunAsync(database.Value, cancellation);
        if (!state.Succeeded)
        {
            return Result<bool>.Failure(state.Errors);
        }

        // Never "nothing to keep", because a restore drops a database with nothing in it.
        if (state.Value == DatabaseState.Foreign)
        {
            return new Error("backup_database", DatabaseCheck.WhyNot(state.Value)!);
        }

        try
        {
            await using var db = GarageDatabase.CreateContext(database.Value.Provider, DatabaseCheck.OnlyOnce(database.Value));
            return state.Value is DatabaseState.GarageBuddy or DatabaseState.Newer && await db.Set<User>().AnyAsync(cancellation);
        }
        catch (Exception exception) when (DatabaseCheck.Describe(exception) is { } problem)
        {
            return new Error("backup_database", problem);
        }
    }

    private async Task<Result> WithSecondAsync(Func<SecondDatabase, Task<Result>> work, CancellationToken cancellation)
    {
        if (database.Value.Provider != DatabaseProvider.PostgreSql)
        {
            return OnlyPostgreSql;
        }

        try
        {
            await using var second = new SecondDatabase(database.Value.ToConnectionString());
            return await second.TryLockAsync(cancellation)
                ? await work(second)
                : new Error("backup_busy", "Another backup or restore is under way. Try again in a minute.");
        }
        catch (Win32Exception)
        {
            return new Error("backup_tool", "pg_dump and pg_restore were not found. They come with PostgreSQL, and their folder has to be in the PATH of the program.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new Error("backup_impossible", exception.Message);
        }
        catch (Exception exception) when (DatabaseCheck.Describe(exception) is { } problem)
        {
            return new Error("backup_database", problem);
        }
    }

    // Everything about the customers is inside. Only in a folder that is closed for others the file may be open, so that its owner can copy it.
    private static void CreatePrivate(string file)
    {
        var folder = Directory.CreateDirectory(Path.GetDirectoryName(file)!).FullName;
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            var isClosed = (File.GetUnixFileMode(folder) & (UnixFileMode.OtherRead | UnixFileMode.OtherExecute)) == 0;
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | (isClosed ? UnixFileMode.GroupRead | UnixFileMode.OtherRead : 0);
        }

        new FileStream(file, options).Dispose();
    }
}
