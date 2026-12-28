using GarageBuddy.Infrastructure.Backup;
using GarageBuddy.Web.Hosting;

namespace GarageBuddy.Web.Backup;

/// <summary>Makes one backup for each day. It has no fixed hour, so a computer that is off at night and a change of the clock do not matter.</summary>
public sealed partial class DailyBackup(
    GarageBackup backup, BackupFolder folder, DataFolder data, TimeProvider clock, ILogger<DailyBackup> logger) : BackgroundService
{
    private static readonly TimeSpan BetweenLooks = TimeSpan.FromMinutes(1);

    // Longer, because every try writes a whole copy.
    private static readonly TimeSpan AfterFailure = TimeSpan.FromMinutes(10);

    private TimeSpan _pause;
    private string? _lastMade;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        string? before = null;
        while (true)
        {
            _pause = BetweenLooks;
            string? problem = null;
            try
            {
                var result = await MakeTodayAsync(stoppingToken);
                problem = result.Succeeded ? null : result.Errors[0].Message;
                BackupStatus.FromFolder(folder, problem, clock.GetUtcNow()).Write(data.BackupStatus);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // With a full disk not even this can be written. The site sees that the file has become old.
                problem ??= exception.Message;
            }

            if (problem is not null && problem != before)
            {
                LogFailed(logger, problem);
            }

            before = problem;
            await Task.Delay(_pause, stoppingToken);
        }
    }

    private async Task<Result> MakeTodayAsync(CancellationToken cancellationToken)
    {
        // Before the setup there is nothing to keep.
        var garage = await backup.HasGarageAsync(cancellationToken);
        if (garage is not { Succeeded: true, Value: true })
        {
            return garage;
        }

        if (folder.Claim(data.GarageId) is { Succeeded: false } taken)
        {
            return taken;
        }

        // When some are from after today, the clock was wrong for a while, and the one of today may be from that time too.
        var now = clock.GetUtcNow();
        var today = folder.GetDailyPath(now);
        if (new FileInfo(today) is not { Exists: true, Length: > 0 } || (today != _lastMade && folder.HasLaterThan(now)))
        {
            var result = await backup.MakeAsync(today, cancellationToken);
            if (!result.Succeeded)
            {
                _pause = AfterFailure;
                return result;
            }

            _lastMade = today;
            LogMade(logger, today);
        }

        return folder.RemoveOld(now);
    }

    [LoggerMessage(LogLevel.Information, "The backup {File} is ready. It was restored in a second database to try it out.")]
    private static partial void LogMade(ILogger logger, string file);

    [LoggerMessage(LogLevel.Error, "Something is wrong with the backups. The next try is in a few minutes. {Reason}")]
    private static partial void LogFailed(ILogger logger, string reason);
}
