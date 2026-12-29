using GarageBuddy.Infrastructure.Backup;
using Microsoft.EntityFrameworkCore;

namespace GarageBuddy.UnitTests.Infrastructure.Backup;

public sealed class BackupFolderTests
{
    [Test]
    public void GetExpired_BackupsOfTwoYears_KeepsThirtyDaysAndTheFirstDayOfTwelveMonths()
    {
        var today = new DateOnly(2027, 3, 10);
        var days = Enumerable.Range(0, 800).Select(day => today.AddDays(-day)).ToList();
        string[] otherFiles = ["garage-2024-01-01-090000-by-hand.dump", "garage-day-27.dump", "notes.txt"];
        string[] files = [.. days.Select(GetFileName), .. otherFiles];

        var kept = files.Except(BackupFolder.GetExpired(files));

        var firstDays = Enumerable.Range(0, 12).Select(month => new DateOnly(2027, 3, 1).AddMonths(-month));
        Assert.That(kept, Is.EquivalentTo(days.Take(30).Union(firstDays).Select(GetFileName).Concat(otherFiles)));
    }

    private static string GetFileName(DateOnly day) => $"garage-{day:yyyy-MM-dd}.dump";
}
