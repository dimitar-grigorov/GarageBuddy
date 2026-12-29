using GarageBuddy.Infrastructure.Setup;
using GarageBuddy.Web.Areas.Setup;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Infrastructure;

/// <summary>What happens before the site opens: the settings are checked, the database is brought up to date, and a new garage is set up in the browser.</summary>
internal static class DatabaseStartup
{
    /// <summary>NeedsSetup means here that the program was stopped before the end of the setup.</summary>
    public static async Task<StartupResult> RunAsync(string[] args)
    {
        try
        {
            while (true)
            {
                // After the setup it begins again, with the settings that the setup has written.
                var result = await InitializeAsync(args);
                if (result != StartupResult.NeedsSetup || !await SetupApp.RunAsync(args))
                {
                    return result;
                }
            }
        }
        catch (OptionsValidationException exception)
        {
            // A mistake in the settings. The one who installs the program needs the sentence and not the stack trace.
            Console.Error.WriteLine(string.Join(Environment.NewLine, exception.Failures));
            return StartupResult.Failed;
        }
    }

    private static async Task<StartupResult> InitializeAsync(string[] args)
    {
        await using var services = SiteServices.Create(args);
        await services.ValidateSettingsAsync();
        return await services.GetRequiredService<DatabaseInitializer>().InitializeAsync();
    }
}
