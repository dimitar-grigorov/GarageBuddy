using GarageBuddy.Infrastructure.Backup;

namespace GarageBuddy.Web.Commands;

/// <summary>"backup" makes a backup now.</summary>
internal sealed class BackupCommand(BackupService backupService, BackupFolder backupFolder, TimeProvider clock)
{
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var hasGarage = await backupService.PrepareAsync(cancellationToken);
        if (!hasGarage.Succeeded)
        {
            return Fail(hasGarage.Errors[0].Message);
        }

        if (!hasGarage.Value)
        {
            return Fail("There is no garage yet, so there is nothing to keep.");
        }

        var file = backupFolder.GetManualPath(clock.GetUtcNow());
        var created = await backupService.CreateAsync(file, cancellationToken);
        if (!created.Succeeded)
        {
            return Fail(created.Errors[0].Message);
        }

        Console.WriteLine($"The backup is {file}");
        return 0;
    }

    private static int Fail(string problem)
    {
        Console.Error.WriteLine(problem);
        return 1;
    }
}
