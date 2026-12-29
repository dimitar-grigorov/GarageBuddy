using GarageBuddy.Infrastructure.Backup;

namespace GarageBuddy.Web.Commands;

/// <summary>"backup" makes a backup now.</summary>
internal sealed class BackupCommand(BackupService backup, BackupFolder folder, TimeProvider clock)
{
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var hasGarage = await backup.PrepareAsync(cancellationToken);
        if (!hasGarage.Succeeded)
        {
            return Fail(hasGarage.Errors[0].Message);
        }

        if (!hasGarage.Value)
        {
            return Fail("There is no garage yet, so there is nothing to keep.");
        }

        var file = folder.GetManualPath(clock.GetUtcNow());
        var created = await backup.CreateAsync(file, cancellationToken);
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
