using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Hosting;

/// <summary>Looks at every setting before anything uses it, so that a mistake is told at once and not by the first page that needs it.</summary>
internal static class SettingsCheck
{
    /// <summary>ASP.NET Core does the same when a site starts to listen. For the commands and for the preparation of the database that is too late.</summary>
    public static async Task CheckSettingsAsync(this IHost host)
    {
        try
        {
            await host.Services.GetRequiredService<IAsyncStartupValidator>().ValidateAsync();
        }
        catch (AggregateException several)
        {
            throw Wrong(several.InnerExceptions.OfType<OptionsValidationException>().SelectMany(mistake => mistake.Failures));
        }
        catch (InvalidOperationException notConverted)
        {
            // Text where a number is needed, for example. The message has the name of the setting and what is written in it.
            throw Wrong([notConverted.Message]);
        }
    }

    private static OptionsValidationException Wrong(IEnumerable<string> failures) => new(Options.DefaultName, typeof(SettingsCheck), failures);
}
