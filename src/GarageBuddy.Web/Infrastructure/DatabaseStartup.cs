using GarageBuddy.Infrastructure.Setup;
using GarageBuddy.Web.Areas.Setup;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Infrastructure;

/// <summary>What happens before the site opens: the settings are checked, the database is brought up to date, and a new garage is set up in the browser.</summary>
internal static class DatabaseStartup
{
    /// <summary>False when the site cannot open. The reason is in the log, or the program was stopped before the end of the setup.</summary>
    public static async Task<bool> RunAsync(string[] args)
    {
        try
        {
            var result = await InitializeAsync(args);
            while (result == StartupResult.NeedsSetup && await SetupApp.RunAsync(args))
            {
                // Once more from the beginning, with the settings that the setup has written.
                result = await InitializeAsync(args);
            }

            return result == StartupResult.Ready;
        }
        catch (OptionsValidationException exception)
        {
            // A mistake in the settings. The one who installs the program needs the sentence and not the stack trace.
            Console.Error.WriteLine(string.Join(Environment.NewLine, exception.Failures));
            return false;
        }
    }

    private static async Task<StartupResult> InitializeAsync(string[] args)
    {
        await using var services = SiteServices.Create(args);
        await services.ValidateSettingsAsync();
        return await services.GetRequiredService<DatabaseInitializer>().InitializeAsync();
    }
}
