using System.Diagnostics;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web;

internal enum StartState
{
    Ready,
    NeedsSetup,
    Failed,
}

/// <summary>Everything before the garage opens: waits for the database, brings it up to date, and looks whether there is an administrator.</summary>
internal static partial class StartupPreparation
{
    public static readonly TimeSpan UsualPatience = TimeSpan.FromSeconds(60);

    public static async Task<StartState> RunAsync(IServiceProvider services, TimeSpan patience)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("GarageBuddy.Start");
        var settings = services.GetRequiredService<IOptions<DatabaseSettings>>().Value;
        if (!settings.IsConfigured)
        {
            return StartState.NeedsSetup;
        }

        // Never on to the setup, where a stranger could take over the garage.
        var database = await WaitForDatabaseAsync(settings, patience, logger);
        if ((database.Succeeded ? DatabaseCheck.WhyNot(database.Value) : database.Errors[0].Message) is { } reason)
        {
            LogUnusable(logger, reason);
            return StartState.Failed;
        }

        try
        {
            return await PrepareAsync(services, settings, database.Value, logger);
        }
        catch (Exception exception) when (DatabaseCheck.Describe(exception) is { } problem)
        {
            LogFailed(logger, exception, problem);
            return StartState.Failed;
        }
    }

    private static async Task<StartState> PrepareAsync(
        IServiceProvider services, DatabaseSettings settings, DatabaseState state, ILogger logger)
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
    private static async Task<Result<DatabaseState>> WaitForDatabaseAsync(DatabaseSettings settings, TimeSpan patience, ILogger logger)
    {
        var started = Stopwatch.GetTimestamp();
        while (true)
        {
            var result = await DatabaseCheck.RunAsync(settings);
            if (result.Succeeded || Stopwatch.GetElapsedTime(started) > patience)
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

    [LoggerMessage(LogLevel.Information, "Bringing the database up to date.")]
    private static partial void LogMigrating(ILogger logger);

    [LoggerMessage(LogLevel.Critical, "The garage was not set up. {Reason}")]
    private static partial void LogSetupRefused(ILogger logger, string reason);
}
