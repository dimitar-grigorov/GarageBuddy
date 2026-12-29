using System.Text.Json;
using GarageBuddy.Infrastructure.Files;

namespace GarageBuddy.Infrastructure.Backup;

/// <summary>How the backups are going. The backup service writes it to a file for the site, which does not see the backups themselves.</summary>
public sealed record BackupStatus(DateTimeOffset? Last, DateTimeOffset? Oldest, int Count, string? Problem, DateTimeOffset Written)
{
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(2);

    public static BackupStatus FromFolder(BackupFolder folder, string? problem, DateTimeOffset now)
    {
        var times = folder.GetCreationTimes().OrderDescending().ToList();
        return times.Count == 0 ? new(null, null, 0, problem, now) : new(times[0], times[^1], times.Count, problem, now);
    }

    /// <summary>By the last good backup and not by the problem, so it is right also when the service is dead.</summary>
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

    /// <summary>The folder belongs to the site and the service may write everywhere, so no link in it may be followed.</summary>
    public void Write(string file) => SafeFile.Write(file, JsonSerializer.Serialize(this));
}
