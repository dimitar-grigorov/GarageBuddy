using GarageBuddy.Infrastructure.Backup;
using GarageBuddy.Infrastructure.Files;

namespace GarageBuddy.Web.Commands;

/// <summary>"backup check" is for the health check of Docker: 0 when the backup service last reported no problem.</summary>
internal sealed class BackupCheckCommand(DataFolder dataFolder)
{
    public int Run()
    {
        var status = BackupStatus.Read(dataFolder.BackupStatusFile);
        return status is { Problem: null } ? 0 : 1;
    }
}
