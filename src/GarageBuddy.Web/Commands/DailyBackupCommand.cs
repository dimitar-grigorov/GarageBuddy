using GarageBuddy.Infrastructure.Backup;
using GarageBuddy.Web.Infrastructure;

namespace GarageBuddy.Web.Commands;

/// <summary>"backup every-day" is the backup service of Docker. It works until it is stopped.</summary>
internal static class DailyBackupCommand
{
    public static async Task<int> RunAsync(string[] args)
    {
        var builder = CommandHost.CreateBuilder(args);
        builder.Services.AddHostedService<DailyBackupWorker>();
        using var host = builder.Build();
        await host.Services.ValidateSettingsAsync();
        await host.RunAsync();
        return 0;
    }
}
