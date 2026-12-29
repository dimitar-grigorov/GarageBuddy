using System.ComponentModel;
using GarageBuddy.Infrastructure.Data;
using GarageBuddy.Infrastructure.Data.Connection;
using GarageBuddy.Infrastructure.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Infrastructure.Backup;

/// <summary>Creates a backup of the database and restores the database from one.</summary>
public sealed class BackupService(IOptions<DatabaseSettings> database, BackupFolder backupFolder, DataFolder dataFolder)
{
    /// <summary>Where a restore leaves the database from before it, when that could not be kept in a file. The program never removes it.</summary>
    public string PreviousDatabaseName => StagingDatabase.GetPreviousName(database.Value.ToConnectionString());

    private Error? SettingsProblem => database.Value switch
    {
        { IsConfigured: false } => new("backup_settings", DatabaseSettings.NotConfiguredMessage),
        { Provider: not DatabaseProvider.PostgreSql } => new("backup_server", "GarageBuddy makes backups only of PostgreSQL. Use the tools of your database server."),
        _ => null,
    };

    /// <summary>The file gets its final name only after a successful test restore in a second database.</summary>
    public Task<Result> CreateAsync(string file, CancellationToken cancellationToken = default) =>
        UseStagingDatabaseAsync(staging => DumpAndVerifyAsync(staging, file, cancellationToken), cancellationToken);

    /// <summary>The site keeps working with its current database until the restored one takes its place.</summary>
    /// <param name="file">The backup.</param>
    /// <param name="dropCurrent">Only when the current database is saved in a file or holds nothing. Otherwise it stays under <see cref="PreviousDatabaseName"/>.</param>
    /// <param name="cancellationToken">Stops the restore and leaves the current database as it is.</param>
    public Task<Result> RestoreAsync(string file, bool dropCurrent, CancellationToken cancellationToken = default) =>
        UseStagingDatabaseAsync(staging => RestoreAndReplaceAsync(staging, file, dropCurrent, cancellationToken), cancellationToken);

    /// <summary>Before a new backup: makes sure that there is a garage and that the folder is for its backups. False before the setup, when there is nothing to back up.</summary>
    public async Task<Result<bool>> PrepareAsync(CancellationToken cancellationToken = default)
    {
        var hasData = await HasDataAsync(cancellationToken);
        if (!hasData.Succeeded || !hasData.Value)
        {
            return hasData;
        }

        var owned = backupFolder.EnsureOwnedBy(dataFolder.InstallationId);
        return owned.Succeeded ? true : owned.Errors[0];
    }

    /// <summary>False before the setup, when there is nothing to back up.</summary>
    public async Task<Result<bool>> HasDataAsync(CancellationToken cancellationToken = default)
    {
        if (SettingsProblem is { } settingsProblem)
        {
            return settingsProblem;
        }

        var state = await DatabaseProbe.ProbeAsync(database.Value, cancellationToken);
        if (!state.Succeeded)
        {
            return state.Errors[0];
        }

        if (state.Value == DatabaseState.Foreign)
        {
            // Never false, because a restore drops a database that has no data.
            return new Error("backup_database", DatabaseProbe.GetUnusableReason(state.Value)!);
        }

        if (state.Value is DatabaseState.Missing or DatabaseState.Empty)
        {
            return false;
        }

        try
        {
            // Every version has this table. The others may still wait for a migration.
            await using var db = GarageDbContextFactory.Create(database.Value.Provider, DatabaseProbe.GetProbeConnectionString(database.Value));
            return await db.Users.AnyAsync(cancellationToken);
        }
        catch (Exception exception) when (DatabaseErrors.Describe(exception) is { } problem)
        {
            return new Error("backup_database", problem);
        }
    }

    private async Task<Result> UseStagingDatabaseAsync(Func<StagingDatabase, Task<Result>> work, CancellationToken cancellationToken)
    {
        if (SettingsProblem is { } settingsProblem)
        {
            return settingsProblem;
        }

        try
        {
            await using var staging = new StagingDatabase(database.Value.ToConnectionString());
            return await staging.TryLockAsync(cancellationToken)
                ? await work(staging)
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
        catch (Exception exception) when (DatabaseErrors.Describe(exception) is { } problem)
        {
            return new Error("backup_database", problem);
        }
    }

    private async Task<Result> DumpAndVerifyAsync(StagingDatabase staging, string file, CancellationToken cancellationToken)
    {
        var directory = Directory.CreateDirectory(Path.GetDirectoryName(file)!).FullName;
        var unfinished = Path.Combine(directory, "unfinished");
        try
        {
            // Created here, because pg_dump keeps the permissions of a file that is already there.
            File.Delete(unfinished);
            await SafeFile.Create(unfinished, GetFileMode(directory)).DisposeAsync();

            var dumped = await PostgreSqlTools.DumpAsync(database.Value.ToConnectionString(), unfinished, cancellationToken);
            if (!dumped.Succeeded)
            {
                return dumped;
            }

            var restored = await staging.RestoreAsync(unfinished, cancellationToken);
            if (!restored.Succeeded)
            {
                return restored;
            }

            File.Move(unfinished, file, overwrite: true);
            return Result.Success;
        }
        finally
        {
            File.Delete(unfinished);
        }
    }

    private async Task<Result> RestoreAndReplaceAsync(StagingDatabase staging, string file, bool dropCurrent, CancellationToken cancellationToken)
    {
        if (!dropCurrent && await staging.ExistsAsync(PreviousDatabaseName, cancellationToken))
        {
            return new Error("backup_aside", $"The database {PreviousDatabaseName} already holds a garage that could not be kept in a file. Correct what stops the backups, or remove that database if nobody needs it.");
        }

        var restored = await staging.RestoreAsync(file, cancellationToken);
        if (!restored.Succeeded)
        {
            return restored;
        }

        var settings = new DatabaseSettings { Provider = DatabaseProvider.PostgreSql, ConnectionString = staging.ConnectionString };
        var state = await DatabaseProbe.ProbeAsync(settings, cancellationToken);
        if (!state.Succeeded || state.Value != DatabaseState.Compatible)
        {
            return new Error("backup_newer", "This backup is from a newer version of GarageBuddy or from another program. Install the version that made it first.");
        }

        await using (var db = GarageDbContextFactory.Create(settings.Provider, settings.ToConnectionString()))
        {
            await db.MigrateAsync(cancellationToken);
            if (!await db.HasAdministratorAsync(cancellationToken))
            {
                return new Error("backup_empty", "There is no administrator in this backup, so nobody could log in.");
            }
        }

        return await staging.ReplaceCurrentAsync(dropCurrent, cancellationToken);
    }

    // All data of the customers is inside. Others may read the file only in a folder that is closed for them, so that its owner can copy it.
    private static UnixFileMode? GetFileMode(string directory)
    {
        if (OperatingSystem.IsWindows())
        {
            return null;
        }

        var isFolderClosed = (File.GetUnixFileMode(directory) & (UnixFileMode.OtherRead | UnixFileMode.OtherExecute)) == 0;
        return isFolderClosed ? SafeFile.OwnerOnly | UnixFileMode.GroupRead | UnixFileMode.OtherRead : SafeFile.OwnerOnly;
    }
}
