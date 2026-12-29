using GarageBuddy.Infrastructure.Backup;
using GarageBuddy.Infrastructure.Files;

namespace GarageBuddy.Web.Commands;

/// <summary>"restore" shows the backups, "restore name" brings the garage back from one of them.</summary>
internal sealed class RestoreCommand(BackupService backupService, BackupFolder backupFolder, DataFolder dataFolder, TimeProvider clock)
{
    public async Task<int> RunAsync(string? name, CancellationToken cancellationToken)
    {
        // The backups made before an upgrade are in the data folder.
        List<FileInfo> files = [.. backupFolder.GetFiles(), .. new BackupFolder(dataFolder.FullName).GetFiles()];
        if (name is null)
        {
            ShowFiles(files);
            return 0;
        }

        if (files.Find(file => file.Name == name) is not { } chosen)
        {
            Console.Error.WriteLine($"There is no backup {name}.");
            ShowFiles(files);
            return 1;
        }

        return await RestoreAsync(chosen, cancellationToken);
    }

    private static void ShowFiles(List<FileInfo> files)
    {
        Console.WriteLine(files.Count == 0 ? "There are no backups yet." : "Choose one and write its name after \"restore\":");
        foreach (var file in files)
        {
            Console.WriteLine($"  {file.Name}  {file.LastWriteTimeUtc:yyyy-MM-dd HH:mm} UTC, {(file.Length / 1024) + 1} KB");
        }
    }

    private async Task<int> RestoreAsync(FileInfo file, CancellationToken cancellationToken)
    {
        // Without a copy in a file the current database is not dropped, it only gets another name.
        var dropCurrent = await SaveCurrentAsync(cancellationToken);
        var restored = await backupService.RestoreAsync(file.FullName, dropCurrent, cancellationToken);
        if (!restored.Succeeded)
        {
            Console.Error.WriteLine($"{restored.Errors[0].Message.TrimEnd('.')}. Nothing was changed.");
            return 1;
        }

        var previous = dropCurrent ? string.Empty : $" The one from before the restore is in the database {backupService.PreviousDatabaseName}.";
        Console.WriteLine($"The garage is back as it was in {file.Name}.{previous} If the site shows its setup, restart it.");

        // From now on the backups are made here and not where the restored one comes from.
        var owned = backupFolder.EnsureOwnedBy(dataFolder.InstallationId, takeOver: true);
        if (!owned.Succeeded)
        {
            Console.Error.WriteLine(owned.Errors[0].Message);
            return 1;
        }

        return 0;
    }

    // The way back when the wrong backup was chosen. The garage may be what is broken, so a failure here does not stop the restore.
    private async Task<bool> SaveCurrentAsync(CancellationToken cancellationToken)
    {
        var hasData = await backupService.HasDataAsync(cancellationToken);
        if (hasData.Succeeded && !hasData.Value)
        {
            return true;
        }

        var file = backupFolder.GetManualPath(clock.GetUtcNow());
        var saved = hasData.Succeeded ? await backupService.CreateAsync(file, cancellationToken) : hasData;
        if (!saved.Succeeded)
        {
            Console.Error.WriteLine($"The garage as it is now could not be kept in a file. {saved.Errors[0].Message}");
            return false;
        }

        Console.WriteLine($"The garage as it is now was kept in {Path.GetFileName(file)}");
        return true;
    }
}
