using System.Globalization;

namespace GarageBuddy.Infrastructure.Backup;

/// <summary>The folder with the backups: whose they are, how they are called and which of them are kept.</summary>
public sealed class BackupFolder(string path)
{
    private const int DaysKept = 30;
    private const int MonthsKept = 12;

    private readonly string _ownerFile = Path.Combine(path, "belongs-to");

    /// <summary>The finished ones, the newest first. Never a link, because one in the data folder of the site could lead anywhere.</summary>
    public IReadOnlyList<FileInfo> GetFiles()
    {
        var folder = new DirectoryInfo(path);
        return folder.Exists
            ? [.. folder.EnumerateFiles("*.dump").Where(file => file.LinkTarget is null).OrderByDescending(file => file.LastWriteTimeUtc)]
            : [];
    }

    /// <summary>When each backup was created, without the files that are empty or have another name.</summary>
    public IEnumerable<DateTimeOffset> GetCreationTimes() =>
        GetFiles().Where(file => file.Length > 0).Select(GetCreationTime).OfType<DateTimeOffset>();

    /// <summary>The first installation takes the folder. A second one would find the backup of the day already there and never create its own.</summary>
    /// <param name="installationId">Whose the folder should be. Not the garage, because after a move the old computer and the new one have the same.</param>
    /// <param name="takeOver">After a restore: from now on the backups are created here and not where the restored one comes from.</param>
    public Result EnsureOwnedBy(string installationId, bool takeOver = false)
    {
        try
        {
            var owner = File.Exists(_ownerFile) ? File.ReadAllText(_ownerFile).Trim() : string.Empty;
            if (owner == installationId)
            {
                return Result.Success;
            }

            if (owner.Length > 0 && !takeOver)
            {
                return new Error("backup_folder_taken", "This folder holds the backups of another garage or another computer. Restore one of them, or give this garage a folder of its own.");
            }

            Directory.CreateDirectory(path);
            File.WriteAllText(_ownerFile, installationId);
            return Result.Success;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new Error("backup_folder", exception.Message);
        }
    }

    public string GetDailyPath(DateTimeOffset now) => GetPath(now, "yyyy-MM-dd'.dump'");

    /// <summary>The program never removes these by itself.</summary>
    public string GetManualPath(DateTimeOffset now) => GetPath(now, "yyyy-MM-dd-HHmmss'-by-hand.dump'");

    /// <summary>Goes on when one file cannot be deleted, and reports it at the end.</summary>
    public Result DeleteExpired()
    {
        var result = Result.Success;
        foreach (var name in GetExpired(GetFiles().Select(file => file.Name)))
        {
            try
            {
                File.Delete(Path.Combine(path, name));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                result = new Error("backup_old", $"The old backup {name} cannot be removed. {exception.Message}");
            }
        }

        return result;
    }

    /// <summary>All but the newest thirty days and the first day of each of the newest twelve months. It counts files and not their age,
    /// so a long pause costs nothing.</summary>
    internal static IReadOnlyList<string> GetExpired(IEnumerable<string> names)
    {
        var days = names.Select(name => (Name: name, Day: GetDay(name))).Where(backup => backup.Day is not null).OrderByDescending(backup => backup.Day).ToList();
        var months = days.GroupBy(backup => (backup.Day!.Value.Year, backup.Day.Value.Month)).Take(MonthsKept).Select(month => month.Last());
        return [.. days.Skip(DaysKept).Except(months).Select(backup => backup.Name)];
    }

    private static DateOnly? GetDay(string name) =>
        DateOnly.TryParseExact(name, "'garage-'yyyy-MM-dd'.dump'", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;

    // From the name, because a file that was copied has the time of the copy. The name of a daily backup has only the day in it.
    private static DateTimeOffset? GetCreationTime(FileInfo file)
    {
        if (DateTimeOffset.TryParseExact(file.Name, "'garage-'yyyy-MM-dd-HHmmss'-by-hand.dump'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time))
        {
            return time;
        }

        if (GetDay(file.Name) is not { } day)
        {
            return null;
        }

        var written = file.LastWriteTimeUtc;
        return day == DateOnly.FromDateTime(written) ? written : new DateTimeOffset(day, TimeOnly.MinValue, TimeSpan.Zero);
    }

    private string GetPath(DateTimeOffset now, string format) =>
        Path.Combine(path, now.UtcDateTime.ToString("'garage-'" + format, CultureInfo.InvariantCulture));
}
