using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Web.Mail;
using GarageBuddy.Web.Setup;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Hosting;

/// <summary>Starts the garage or, while it is not set up, a separate small application with the setup pages only.</summary>
internal static class Launcher
{
    public static async Task<int> RunAsync(string[] args)
    {
        while (true)
        {
            await using var app = await BuildAsync(args);
            switch (await StartupPreparation.RunAsync(app.Services, StartupPreparation.DefaultTimeout))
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

    /// <summary>Only brings the database up to date. Whoever calls it has a backup of their own.</summary>
    public static async Task<int> MigrateAsync(string[] args)
    {
        await using var app = await BuildAsync([.. args, $"--{DatabaseSettings.Section}:{nameof(DatabaseSettings.MigrateOnStart)}=true"]);
        return HasDatabase(app) && await StartupPreparation.RunAsync(app.Services, StartupPreparation.DefaultTimeout, hasOwnBackup: true) != StartState.Failed ? 0 : 1;
    }

    /// <summary>Shows the link that a mail would bring, for a garage without a mail server.</summary>
    public static async Task<int> ResetPasswordAsync(string[] args, string email)
    {
        await using var app = await BuildAsync(args);
        if (!HasDatabase(app))
        {
            return 1;
        }

        try
        {
            var mail = app.Services.GetRequiredService<PasswordResetMail>();
            if (await mail.CreateLinkAsync(email) is { } link)
            {
                Console.WriteLine($"Open this within {AccessLimits.ResetLinkHours} hours and choose a new password:");
                Console.WriteLine(mail.HasAddress ? link.Url : $"ADDRESS{link.Url}");
                if (!mail.HasAddress)
                {
                    Console.WriteLine("Instead of ADDRESS write the one you open the garage with, such as http://localhost:8080. The setting Site__PublicUrl does it by itself.");
                }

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

    /// <summary>For a mistyped command. Those that only Docker uses are not here.</summary>
    public static int ShowCommands(string problem)
    {
        Console.Error.WriteLine($"""
            {problem} The commands are:
              backup                   makes a backup now
              backup every-day         makes one every day, until it is stopped
              restore                  shows the backups
              restore <name>           brings the garage back from one of them
              migrate                  brings the database up to date
              reset-password <e-mail>  shows a link for a new password
            Without a command the site is opened.
            """);
        return 1;
    }

    private static async Task<WebApplication> BuildAsync(string[] args)
    {
        var app = GarageApp.Build(args);
        await app.CheckSettingsAsync();
        return app;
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
