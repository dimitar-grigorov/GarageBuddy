using GarageBuddy.Infrastructure.Files;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Infrastructure.Backup;

/// <summary>Tells the pages how the backups are going.</summary>
public sealed class BackupMonitor(DataFolder dataFolder, IOptions<BackupSettings> settings, TimeProvider clock)
{
    // A computer that was off for days creates its backup in the first minutes. That is no reason for a warning.
    private static readonly TimeSpan StartupGracePeriod = TimeSpan.FromHours(1);

    // The service writes at least every ten minutes, unless it is dead or the disk is full.
    private static readonly TimeSpan ServiceTimeout = TimeSpan.FromHours(1);

    private readonly DateTimeOffset _firstAskedAt = clock.GetUtcNow();

    /// <summary>Null only for those who make their backups in another way.</summary>
    public BackupStatus? GetStatus()
    {
        var now = clock.GetUtcNow();
        if (BackupStatus.Read(dataFolder.BackupStatusFile) is not { } status)
        {
            return settings.Value.Reminder ? new BackupStatus(null, null, 0, null, now) : null;
        }

        return status.Problem is null && now - status.Written > ServiceTimeout
            ? status with { Problem = "The backup service is silent. Its log says why: docker compose logs backup." }
            : status;
    }

    /// <summary>What every page has to show, or null when there is nothing to worry about.</summary>
    public BackupStatus? GetWarning()
    {
        var now = clock.GetUtcNow();
        if (!settings.Value.Reminder || now - _firstAskedAt <= StartupGracePeriod)
        {
            return null;
        }

        return GetStatus() is { } status && status.IsLate(now) ? status : null;
    }
}
