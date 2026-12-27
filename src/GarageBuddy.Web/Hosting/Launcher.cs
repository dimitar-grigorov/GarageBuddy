using Microsoft.Extensions.Options;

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
            switch (await StartCheck.RunAsync(app.Services, StartCheck.UsualPatience))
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
        return HasDatabase(app) && await StartCheck.RunAsync(app.Services, StartCheck.UsualPatience) != StartState.Failed ? 0 : 1;
    }

    /// <summary>For a garage without a mail server: whoever can run commands on the server gets the link that the mail would bring.</summary>
    public static async Task<int> ResetPasswordAsync(string[] args, string email)
    {
        await using var app = GarageApp.Build(args);
        if (!HasDatabase(app))
        {
            return 1;
        }

        try
        {
            if (await app.Services.GetRequiredService<PasswordResetMail>().CreateLinkAsync(email) is { } link)
            {
                Console.WriteLine($"Open this within two hours and choose a new password:\n{link.Url}");
                return 0;
            }

            Console.WriteLine($"There is no active account {email}.");
        }
        catch (Exception exception) when (DatabaseCheck.Describe(exception) is { } problem)
        {
            Console.WriteLine(problem);
        }

        return 1;
    }

    private static bool HasDatabase(WebApplication app)
    {
        var configured = app.Services.GetRequiredService<IOptions<DatabaseSettings>>().Value.IsConfigured;
        if (!configured)
        {
            Console.WriteLine("There is no database in the settings. Start the program and set up the garage first.");
        }

        return configured;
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
