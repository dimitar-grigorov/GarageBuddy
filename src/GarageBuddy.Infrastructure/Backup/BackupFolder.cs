using System.Globalization;

namespace GarageBuddy.Infrastructure.Backup;

/// <summary>The folder with the backups: whose they are, how they are called and which of them are kept.</summary>
public sealed class BackupFolder(string path)
{
    private const int DaysKept = 30;
    private const int MonthsKept = 12;

    private readonly string _ownerFile = Path.Combine(path, "belongs-to");

    /// <summary>The finished ones, the newest first. Never a link, because one in the data of the site could lead anywhere.</summary>
    public IReadOnlyList<FileInfo> All => !Directory.Exists(path)
        ? []
        : [.. new DirectoryInfo(path).EnumerateFiles("*.dump").Where(file => file.LinkTarget is null).OrderByDescending(file => file.LastWriteTimeUtc)];

    /// <summary>When each of them was made. Only for those that the program has made, without a stray or an empty file.</summary>
    public IEnumerable<DateTimeOffset> Times => All.Where(file => file.Length > 0).Select(GetTime).OfType<DateTimeOffset>();

    /// <summary>The first installation takes the folder. A second one would find the backup of the day already there and never make its own.
    /// It is not known by its garage, because after a move the old computer and the new one have the same.</summary>
    /// <param name="installation">Whose the folder should be.</param>
    /// <param name="takeOver">After a restore: from now on the backups are made here and not where the restored one comes from.</param>
    public Result Claim(string installation, bool takeOver = false)
    {
        try
        {
            var current = File.Exists(_ownerFile) ? File.ReadAllText(_ownerFile).Trim() : string.Empty;
            if (current == installation)
            {
                return Result.Success;
            }

            if (current.Length > 0 && !takeOver)
            {
                return new Error("backup_folder_taken", "This folder holds the backups of another garage or another computer. Restore one of them, or give this garage a folder of its own.");
            }

            Directory.CreateDirectory(path);
            File.WriteAllText(_ownerFile, installation);
            return Result.Success;
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            // Docker still holds the deleted one.
            return new Error("backup_folder", "The folder for the backups is gone. Run docker compose restart backup.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new Error("backup_folder", exception.Message);
        }
    }

    public string GetDailyPath(DateTimeOffset now) => GetPath(now, "yyyy-MM-dd'.dump'");

    /// <summary>The program never removes these by itself.</summary>
    public string GetManualPath(DateTimeOffset now) => GetPath(now, "yyyy-MM-dd-HHmmss'-by-hand.dump'");

    /// <summary>Is there one from after today. It was made while the clock was wrong.</summary>
    public bool HasLaterThan(DateTimeOffset now) => All.Any(file => GetDay(file.Name) > ToDay(now));

    /// <summary>One that cannot be removed does not keep the others.</summary>
    public Result RemoveOld(DateTimeOffset now)
    {
        var result = Result.Success;
        foreach (var name in GetExpired(All.Select(file => file.Name), ToDay(now)))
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
    /// so a long pause costs nothing. Those from after today are left alone, otherwise they would push out every new one.</summary>
    internal static IReadOnlyList<string> GetExpired(IEnumerable<string> names, DateOnly today)
    {
        var days = names.Select(name => (Name: name, Day: GetDay(name))).Where(backup => backup.Day <= today).OrderByDescending(backup => backup.Day).ToList();
        var months = days.GroupBy(backup => (backup.Day!.Value.Year, backup.Day.Value.Month)).Take(MonthsKept).Select(month => month.Last());
        return [.. days.Skip(DaysKept).Except(months).Select(backup => backup.Name)];
    }

    private static DateOnly ToDay(DateTimeOffset now) => DateOnly.FromDateTime(now.UtcDateTime);

    private static DateOnly? GetDay(string name) =>
        DateOnly.TryParseExact(name, "'garage-'yyyy-MM-dd'.dump'", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;

    // From the name, because a file copied to another computer has the time of the copy. The one of the day has only the day in it.
    private static DateTimeOffset? GetTime(FileInfo file)
    {
        if (DateTimeOffset.TryParseExact(file.Name, "'garage-'yyyy-MM-dd-HHmmss'-by-hand.dump'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time))
        {
            return time;
        }

        var written = new DateTimeOffset(file.LastWriteTimeUtc);
        return GetDay(file.Name) is not { } day ? null : day == ToDay(written) ? written : new DateTimeOffset(day, TimeOnly.MinValue, TimeSpan.Zero);
    }

    private string GetPath(DateTimeOffset now, string format) =>
        Path.Combine(path, now.UtcDateTime.ToString("'garage-'" + format, CultureInfo.InvariantCulture));
}
