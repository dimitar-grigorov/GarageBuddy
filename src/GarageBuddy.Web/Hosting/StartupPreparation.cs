using System.Diagnostics;
using GarageBuddy.Infrastructure.Backup;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Infrastructure.Installation;
using GarageBuddy.Web.Setup;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Hosting;

/// <summary>Everything before the garage opens: waits for the database, brings it up to date, and looks whether there is an administrator.</summary>
internal static partial class StartupPreparation
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(60);

    /// <param name="services">The services of the garage.</param>
    /// <param name="timeout">How long to wait for a database that does not answer.</param>
    /// <param name="hasOwnBackup">A person has asked for the upgrade of the database and has a backup.</param>
    public static async Task<StartState> RunAsync(IServiceProvider services, TimeSpan timeout, bool hasOwnBackup = false)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("GarageBuddy.Start");
        var settings = services.GetRequiredService<IOptions<DatabaseSettings>>().Value;
        if (!settings.IsConfigured)
        {
            return StartState.NeedsSetup;
        }

        // Never on to the setup, where a stranger could take over the garage.
        var database = await WaitForDatabaseAsync(settings, timeout, logger);
        if ((database.Succeeded ? DatabaseCheck.GetUnusableReason(database.Value) : database.Errors[0].Message) is { } reason)
        {
            LogUnusable(logger, reason);
            return StartState.Failed;
        }

        try
        {
            return await PrepareAsync(services, settings, database.Value, hasOwnBackup, logger);
        }
        catch (Exception exception) when (DatabaseCheck.Describe(exception) is { } problem)
        {
            LogFailed(logger, exception, problem);
            return StartState.Failed;
        }
    }

    private static async Task<StartState> PrepareAsync(
        IServiceProvider services, DatabaseSettings settings, DatabaseState state, bool hasOwnBackup, ILogger logger)
    {
        await using var scope = services.CreateAsyncScope();
        var installer = scope.ServiceProvider.GetRequiredService<GarageInstaller>();
        if (state != DatabaseState.GarageBuddy || await installer.HasPendingMigrationsAsync())
        {
            if (!settings.MigrateOnStart)
            {
                LogMigrationsPending(logger);
                return StartState.Failed;
            }

            // The way back to the previous version is only through a backup. Who writes the program does without it.
            if (state == DatabaseState.GarageBuddy && !hasOwnBackup && !services.GetRequiredService<IHostEnvironment>().IsDevelopment())
            {
                // Named after the state it holds, so repeated failed starts do not write over the good one.
                var file = Path.Combine(services.GetRequiredService<DataFolder>().FullName, $"before-upgrade-{await installer.GetLastMigrationAsync()}.dump");
                var backup = await services.GetRequiredService<GarageBackup>().MakeAsync(file);
                if (!backup.Succeeded)
                {
                    LogNoBackup(logger, backup.Errors[0].Message);
                    return StartState.Failed;
                }
            }

            LogMigrating(logger);
            await installer.MigrateAsync();
        }

        if (await installer.IsInstalledAsync())
        {
            return StartState.Ready;
        }

        if (services.GetRequiredService<IOptions<SetupSettings>>().Value.ToInput() is not { } input)
        {
            return StartState.NeedsSetup;
        }

        var installed = await installer.InstallAsync(input);
        foreach (var error in installed.Errors)
        {
            LogSetupRefused(logger, error.Message);
        }

        return installed.Succeeded ? StartState.Ready : StartState.Failed;
    }

    // A database container often starts at the same time as the application and needs a while.
    private static async Task<Result<DatabaseState>> WaitForDatabaseAsync(DatabaseSettings settings, TimeSpan timeout, ILogger logger)
    {
        var started = Stopwatch.GetTimestamp();
        while (true)
        {
            var result = await DatabaseCheck.RunAsync(settings);
            if (result.Succeeded || Stopwatch.GetElapsedTime(started) > timeout)
            {
                return result;
            }

            LogWaiting(logger, result.Errors[0].Message);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }

    [LoggerMessage(LogLevel.Information, "Waiting for the database. {Reason}")]
    private static partial void LogWaiting(ILogger logger, string reason);

    [LoggerMessage(LogLevel.Critical, "The database cannot be used. {Reason}")]
    private static partial void LogUnusable(ILogger logger, string reason);

    [LoggerMessage(LogLevel.Critical, "The database was not prepared. {Reason}")]
    private static partial void LogFailed(ILogger logger, Exception exception, string reason);

    [LoggerMessage(LogLevel.Critical, "This version needs changes in the database. Make a backup and run the command \"migrate\".")]
    private static partial void LogMigrationsPending(ILogger logger);

    [LoggerMessage(LogLevel.Critical, "This version needs changes in the database, and the backup before them has failed, so nothing was changed. {Reason} If you have a backup of your own, run the command \"migrate\".")]
    private static partial void LogNoBackup(ILogger logger, string reason);

    [LoggerMessage(LogLevel.Information, "Bringing the database up to date.")]
    private static partial void LogMigrating(ILogger logger);

    [LoggerMessage(LogLevel.Critical, "The garage was not set up. {Reason}")]
    private static partial void LogSetupRefused(ILogger logger, string reason);
}
