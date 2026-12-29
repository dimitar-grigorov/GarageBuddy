using System.Diagnostics;
using GarageBuddy.Infrastructure.Backup;
using GarageBuddy.Infrastructure.Data;
using GarageBuddy.Infrastructure.Data.Connection;
using GarageBuddy.Infrastructure.Data.Seeding;
using GarageBuddy.Infrastructure.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Infrastructure.Setup;

/// <summary>Makes the database ready before the site opens: waits for it, backs it up, migrates it, adds new roles and sets it up from the settings.</summary>
public sealed partial class DatabaseInitializer(
    IOptions<DatabaseSettings> databaseSettings,
    IOptions<SetupSettings> setupSettings,
    BackupService backupService,
    DataFolder dataFolder,
    IServiceScopeFactory scopes,
    IHostEnvironment environment,
    ILogger<DatabaseInitializer> logger)
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(3);

    /// <summary>For every start of the site. It migrates only when MigrateOnStart allows it and a backup was made.</summary>
    /// <param name="timeout">How long to wait for a server that does not answer, by default one minute.</param>
    public Task<StartupResult> InitializeAsync(TimeSpan? timeout = null) => RunAsync(isAskedByHand: false, timeout ?? DefaultTimeout);

    /// <summary>For whoever asks for the migration by hand. It does not look at MigrateOnStart and leaves the backup to the caller.</summary>
    public Task<StartupResult> MigrateAsync() => RunAsync(isAskedByHand: true, DefaultTimeout);

    private async Task<StartupResult> RunAsync(bool isAskedByHand, TimeSpan timeout)
    {
        if (!databaseSettings.Value.IsConfigured)
        {
            return StartupResult.NeedsSetup;
        }

        // An unusable database must never lead to the setup, or a stranger could take over the installation.
        var state = await WaitForDatabaseAsync(timeout);
        var problem = state.Succeeded ? DatabaseProbe.GetUnusableReason(state.Value) : state.Errors[0].Message;
        if (problem is not null)
        {
            LogUnusable(problem);
            return StartupResult.Failed;
        }

        try
        {
            // Not in the constructor: a connection string that cannot be read has to be reported above first.
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<GarageDbContext>();
            var garageSetupService = scope.ServiceProvider.GetRequiredService<GarageSetupService>();

            var isUpToDate = state.Value == DatabaseState.Compatible && !(await db.Database.GetPendingMigrationsAsync()).Any();
            if (!isUpToDate)
            {
                if (!isAskedByHand && !await TryPrepareMigrationAsync(db, state.Value))
                {
                    return StartupResult.Failed;
                }

                LogMigrating();
                await db.MigrateAsync();
            }

            // At every start, because a new version may bring a new role.
            await scope.ServiceProvider.GetRequiredService<RolesSeeder>().SeedAsync();
            return await SetUpAsync(garageSetupService);
        }
        catch (Exception exception) when (DatabaseErrors.Describe(exception) is { } reason)
        {
            LogFailed(exception, reason);
            return StartupResult.Failed;
        }
    }

    // A database container often starts at the same time as the program and needs a while.
    private async Task<Result<DatabaseState>> WaitForDatabaseAsync(TimeSpan timeout)
    {
        var started = Stopwatch.GetTimestamp();
        while (true)
        {
            var result = await DatabaseProbe.ProbeAsync(databaseSettings.Value);
            if (result.Succeeded || result.Errors[0].Code != DatabaseProbe.UnavailableCode || Stopwatch.GetElapsedTime(started) > timeout)
            {
                return result;
            }

            LogWaiting(result.Errors[0].Message);
            await Task.Delay(RetryDelay);
        }
    }

    private async Task<bool> TryPrepareMigrationAsync(GarageDbContext db, DatabaseState state)
    {
        if (!databaseSettings.Value.MigrateOnStart)
        {
            LogMigrationsPending();
            return false;
        }

        // Going back to the previous version is possible only from a backup. Not needed during development.
        var needsBackup = state == DatabaseState.Compatible && !environment.IsDevelopment();
        return !needsBackup || await BackUpAsync(db);
    }

    private async Task<bool> BackUpAsync(GarageDbContext db)
    {
        // Named after the state it holds, so that repeated failed starts do not overwrite the good one.
        var lastMigration = (await db.Database.GetAppliedMigrationsAsync()).Last();
        var result = await backupService.CreateAsync(Path.Combine(dataFolder.FullName, $"before-upgrade-{lastMigration}.dump"));
        if (!result.Succeeded)
        {
            LogBackupFailed(result.Errors[0].Message);
        }

        return result.Succeeded;
    }

    private async Task<StartupResult> SetUpAsync(GarageSetupService garageSetupService)
    {
        if (await garageSetupService.IsCompletedAsync())
        {
            return StartupResult.Ready;
        }

        if (setupSettings.Value.ToInput() is not { } input)
        {
            return StartupResult.NeedsSetup;
        }

        var result = await garageSetupService.RunAsync(input);
        foreach (var error in result.Errors)
        {
            LogSetupRefused(error.Message);
        }

        return result.Succeeded ? StartupResult.Ready : StartupResult.Failed;
    }

    [LoggerMessage(LogLevel.Information, "Waiting for the database. {Reason}")]
    private partial void LogWaiting(string reason);

    [LoggerMessage(LogLevel.Critical, "The database cannot be used. {Reason}")]
    private partial void LogUnusable(string reason);

    [LoggerMessage(LogLevel.Critical, "The database was not prepared. {Reason}")]
    private partial void LogFailed(Exception exception, string reason);

    [LoggerMessage(LogLevel.Critical, "This version needs changes in the database. Make a backup and run the command \"migrate\".")]
    private partial void LogMigrationsPending();

    [LoggerMessage(LogLevel.Critical, "This version needs changes in the database, and the backup before them has failed, so nothing was changed. {Reason} If you have a backup of your own, run the command \"migrate\".")]
    private partial void LogBackupFailed(string reason);

    [LoggerMessage(LogLevel.Information, "Bringing the database up to date.")]
    private partial void LogMigrating();

    [LoggerMessage(LogLevel.Critical, "The garage was not set up. {Reason}")]
    private partial void LogSetupRefused(string reason);
}
