namespace GarageBuddy.Web;

/// <summary>
/// Decides what to start. A garage that is not set up yet gets a separate small application with the setup pages only,
/// so that the setup cannot be reached at all afterwards.
/// </summary>
internal static class Launcher
{
    public static async Task<int> RunAsync(string[] args)
    {
        while (true)
        {
            await using var app = GarageApp.Build(args);
            switch (await StartCheck.RunAsync(app.Services, StartCheck.UsualPatience, app.Lifetime.ApplicationStopping))
            {
                case StartState.Ready:
                    await app.RunAsync();
                    return 0;

                case StartState.NeedsSetup:
                    if (!await SetupAsync(args))
                    {
                        return 0;
                    }

                    break;

                default:
                    return 1;
            }
        }
    }

    /// <summary>Only brings the database up to date. For those who want to do it themselves before a new version starts.</summary>
    public static async Task<int> MigrateAsync(string[] args)
    {
        await using var app = GarageApp.Build([.. args, $"--{DatabaseSettings.Section}:{nameof(DatabaseSettings.MigrateOnStart)}=true"]);
        return await StartCheck.RunAsync(app.Services, StartCheck.UsualPatience) == StartState.Failed ? 1 : 0;
    }

    /// <summary>False when the program was stopped before the end of the setup.</summary>
    private static async Task<bool> SetupAsync(string[] args)
    {
        await using var app = SetupApp.Build(args);

        // Taken in advance: when the application ends, its services are gone.
        var session = app.Services.GetRequiredService<SetupSession>();
        await app.RunAsync();
        return session.IsCompleted;
    }
}
