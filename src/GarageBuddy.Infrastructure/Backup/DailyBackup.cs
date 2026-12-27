using Microsoft.Extensions.Logging;

namespace GarageBuddy.Infrastructure;

/// <summary>Makes one backup for each day. It has no fixed hour, so a computer that is off at night and a change of the clock do not matter.</summary>
public sealed partial class DailyBackup(
    GarageBackup backup, BackupFolder folder, string installation, string statusFile, TimeProvider clock, ILogger logger)
{
    private static readonly TimeSpan BetweenLooks = TimeSpan.FromMinutes(1);

    // Longer, because every try writes a whole copy.
    private static readonly TimeSpan AfterFailure = TimeSpan.FromMinutes(10);

    private TimeSpan pause;
    private string? made;

    public async Task RunAsync(CancellationToken cancellation)
    {
        string? before = null;
        while (true)
        {
            pause = BetweenLooks;
            string? problem = null;
            try
            {
                var result = await MakeTodayAsync(cancellation);
                problem = result.Succeeded ? null : result.Errors[0].Message;
                BackupStatus.Of(folder, problem, clock.GetUtcNow()).Write(statusFile);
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
            await Task.Delay(pause, cancellation);
        }
    }

    private async Task<Result> MakeTodayAsync(CancellationToken cancellation)
    {
        // Before the setup there is nothing to keep.
        var garage = await backup.HasGarageAsync(cancellation);
        if (garage is not { Succeeded: true, Value: true })
        {
            return garage;
        }

        if (folder.Claim(installation) is { Succeeded: false } taken)
        {
            return taken;
        }

        // When some are from after today, the clock was wrong for a while, and the one of today may be from that time too.
        var now = clock.GetUtcNow();
        var today = folder.OfDay(now);
        if (new FileInfo(today) is not { Exists: true, Length: > 0 } || (today != made && folder.HasLaterThan(now)))
        {
            var result = await backup.MakeAsync(today, cancellation);
            if (!result.Succeeded)
            {
                pause = AfterFailure;
                return result;
            }

            made = today;
            LogMade(logger, today);
        }

        return folder.RemoveOld(now);
    }

    [LoggerMessage(LogLevel.Information, "The backup {File} is ready. It was restored in a second database to try it out.")]
    private static partial void LogMade(ILogger logger, string file);

    [LoggerMessage(LogLevel.Error, "Something is wrong with the backups. The next try is in a few minutes. {Reason}")]
    private static partial void LogFailed(ILogger logger, string reason);
}
