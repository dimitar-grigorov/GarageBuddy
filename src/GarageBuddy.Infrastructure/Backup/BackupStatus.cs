using System.Text.Json;

namespace GarageBuddy.Infrastructure.Backup;

/// <summary>How the backups are going. The backup service writes it to a file for the site, which does not see the backups themselves.</summary>
public sealed record BackupStatus(DateTimeOffset? Last, DateTimeOffset? Oldest, int Count, string? Problem, DateTimeOffset Written)
{
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(2);

    public static BackupStatus FromFolder(BackupFolder folder, string? problem, DateTimeOffset now)
    {
        // A file from the future was made while the clock was wrong and says nothing about today.
        var times = folder.Times.Where(time => time <= now.AddHours(1)).OrderDescending().ToList();
        return times.Count == 0 ? new(null, null, 0, problem, now) : new(times[0], times[^1], times.Count, problem, now);
    }

    /// <summary>It looks at the last good backup and not at a message, so it is right also when the service is dead.</summary>
    public bool IsLate(DateTimeOffset now) => Last is null || now - Last > MaxAge;

    /// <summary>Null when the service has never written anything.</summary>
    public static BackupStatus? Read(string file)
    {
        try
        {
            return JsonSerializer.Deserialize<BackupStatus>(File.ReadAllText(file));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public void Write(string file)
    {
        // The folder belongs to the site and the service may write everywhere, so it must not follow a link that was left there.
        var temporary = file + ".new";
        File.Delete(temporary);
        using (var writer = new StreamWriter(temporary, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write }))
        {
            writer.Write(JsonSerializer.Serialize(this));
        }

        File.Move(temporary, file, overwrite: true);
    }
}
