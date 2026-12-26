using System.Diagnostics;

using Microsoft.Extensions.Options;

namespace GarageBuddy.Web;

internal enum StartState
{
    Ready,
    NeedsSetup,
    Failed,
}

/// <summary>Finds out whether the garage can open: is there a database, is it up to date, is there an administrator.</summary>
internal static partial class StartCheck
{
    public static readonly TimeSpan UsualPatience = TimeSpan.FromSeconds(60);

    /// <param name="services">The services of the garage.</param>
    /// <param name="patience">How long to wait for a database that does not answer.</param>
    /// <param name="cancellation">Stops the waiting.</param>
    public static async Task<StartState> RunAsync(IServiceProvider services, TimeSpan patience, CancellationToken cancellation = default)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("GarageBuddy.Start");
        var settings = services.GetRequiredService<IOptions<DatabaseSettings>>().Value;
        if (!settings.IsConfigured)
        {
            return StartState.NeedsSetup;
        }

        var database = await WaitForDatabaseAsync(settings, patience, logger, cancellation);
        if (!database.Succeeded)
        {
            // Never the setup here: a database that is only down would let a stranger set up the garage again.
            LogUnavailable(logger, database.Errors[0].Message);
            return StartState.Failed;
        }

        if (database.Value == DatabaseState.Foreign)
        {
            LogForeign(logger);
            return StartState.Failed;
        }

        await using var scope = services.CreateAsyncScope();
        var installer = scope.ServiceProvider.GetRequiredService<GarageInstaller>();
        if (database.Value != DatabaseState.GarageBuddy || await installer.HasPendingMigrationsAsync(cancellation))
        {
            if (!settings.MigrateOnStart)
            {
                LogMigrationsPending(logger);
                return StartState.Failed;
            }

            LogMigrating(logger);
            await installer.MigrateAsync(cancellation);
        }

        if (await installer.IsInstalledAsync(cancellation))
        {
            return StartState.Ready;
        }

        var input = services.GetRequiredService<IOptions<SetupSettings>>().Value.ToInput();
        if (input is null)
        {
            return StartState.NeedsSetup;
        }

        var installed = await installer.InstallAsync(input, cancellation);
        foreach (var error in installed.Errors)
        {
            LogSetupRefused(logger, error.Message);
        }

        return installed.Succeeded ? StartState.Ready : StartState.Failed;
    }

    // A database container often starts at the same time as the application and needs a while.
    private static async Task<Result<DatabaseState>> WaitForDatabaseAsync(
        DatabaseSettings settings, TimeSpan patience, ILogger logger, CancellationToken cancellation)
    {
        var started = Stopwatch.GetTimestamp();
        while (true)
        {
            var result = await DatabaseCheck.RunAsync(settings, cancellation);
            if (result.Succeeded || Stopwatch.GetElapsedTime(started) > patience)
            {
                return result;
            }

            LogWaiting(logger, result.Errors[0].Message);
            await Task.Delay(TimeSpan.FromSeconds(3), cancellation);
        }
    }

    [LoggerMessage(LogLevel.Information, "Waiting for the database. {Reason}")]
    private static partial void LogWaiting(ILogger logger, string reason);

    [LoggerMessage(LogLevel.Critical, "The database cannot be used. {Reason}")]
    private static partial void LogUnavailable(ILogger logger, string reason);

    [LoggerMessage(LogLevel.Critical, "The database holds tables of another program or of a very old GarageBuddy. Choose an empty one.")]
    private static partial void LogForeign(ILogger logger);

    [LoggerMessage(LogLevel.Critical, "This version needs changes in the database. Make a backup and run the command \"migrate\".")]
    private static partial void LogMigrationsPending(ILogger logger);

    [LoggerMessage(LogLevel.Information, "Bringing the database up to date.")]
    private static partial void LogMigrating(ILogger logger);

    [LoggerMessage(LogLevel.Critical, "The garage was not set up. {Reason}")]
    private static partial void LogSetupRefused(ILogger logger, string reason);
}
