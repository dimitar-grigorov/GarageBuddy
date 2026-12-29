using GarageBuddy.Infrastructure.Files;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GarageBuddy.Infrastructure.Backup;

/// <summary>Creates one backup for each day. It has no fixed hour, so it does not matter when the computer is off at night.</summary>
public sealed partial class DailyBackupWorker(
    BackupService backupService, BackupFolder backupFolder, DataFolder dataFolder, TimeProvider clock, ILogger<DailyBackupWorker> logger) : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        string? previousProblem = null;
        while (true)
        {
            var delay = CheckInterval;
            string? problem = null;
            try
            {
                (var result, delay) = await BackUpTodayAsync(stoppingToken);
                problem = result.Succeeded ? null : result.Errors[0].Message;
                BackupStatus.FromFolder(backupFolder, problem, clock.GetUtcNow()).Write(dataFolder.BackupStatusFile);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // On a full disk even the status cannot be written. The site notices that the file is old.
                problem ??= exception.Message;
            }

            if (problem is not null && problem != previousProblem)
            {
                LogFailed(problem);
            }

            previousProblem = problem;
            await Task.Delay(delay, stoppingToken);
        }
    }

    /// <summary>The delay is until the next check.</summary>
    private async Task<(Result Result, TimeSpan Delay)> BackUpTodayAsync(CancellationToken cancellationToken)
    {
        var hasGarage = await backupService.PrepareAsync(cancellationToken);
        if (!hasGarage.Succeeded || !hasGarage.Value)
        {
            return (hasGarage, CheckInterval);
        }

        var file = new FileInfo(backupFolder.GetDailyPath(clock.GetUtcNow()));
        if (!file.Exists || file.Length == 0)
        {
            var created = await backupService.CreateAsync(file.FullName, cancellationToken);
            if (!created.Succeeded)
            {
                return (created, RetryDelay);
            }

            LogCreated(file.FullName);
        }

        return (backupFolder.DeleteExpired(), CheckInterval);
    }

    [LoggerMessage(LogLevel.Information, "The backup {File} is ready. It was restored in a second database to try it out.")]
    private partial void LogCreated(string file);

    [LoggerMessage(LogLevel.Error, "Something is wrong with the backups. The next try is in a few minutes. {Reason}")]
    private partial void LogFailed(string reason);
}
