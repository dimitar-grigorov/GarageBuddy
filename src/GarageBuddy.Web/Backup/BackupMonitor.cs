using GarageBuddy.Infrastructure.Backup;
using GarageBuddy.Web.Hosting;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Backup;

/// <summary>Tells the pages how the backups are going.</summary>
public sealed class BackupMonitor(DataFolder data, IOptions<BackupSettings> settings, TimeProvider clock)
{
    // A computer that was off for days makes its backup in the first minutes. That is no reason to worry anybody.
    private static readonly TimeSpan StartupGracePeriod = TimeSpan.FromHours(1);

    // The service writes at least every ten minutes, unless it is dead or the disk is full.
    private static readonly TimeSpan ServiceTimeout = TimeSpan.FromHours(1);

    private readonly DateTimeOffset _startedAt = clock.GetUtcNow();

    /// <summary>Null only for those who make their backups in another way.</summary>
    public BackupStatus? Status
    {
        get
        {
            var now = clock.GetUtcNow();
            if (BackupStatus.Read(data.BackupStatus) is not { } status)
            {
                return settings.Value.Reminder ? new BackupStatus(null, null, 0, null, now) : null;
            }

            return status.Problem is null && now - status.Written > ServiceTimeout
                ? status with { Problem = "The backup service is silent. Its log says why: docker compose logs backup." }
                : status;
        }
    }

    /// <summary>What has to be shown on every page, or null when there is nothing to worry about.</summary>
    public BackupStatus? Warning
    {
        get
        {
            var now = clock.GetUtcNow();
            return settings.Value.Reminder && now - _startedAt > StartupGracePeriod && Status is { } status && status.IsLate(now) ? status : null;
        }
    }
}
