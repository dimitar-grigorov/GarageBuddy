using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Infrastructure;

internal static class SettingsValidationExtensions
{
    /// <summary>What ValidateOnStart does when a site starts to listen. The commands and the database need their settings before that.</summary>
    public static async Task ValidateSettingsAsync(this IServiceProvider services)
    {
        try
        {
            await services.GetRequiredService<IAsyncStartupValidator>().ValidateAsync();
        }
        catch (AggregateException exception)
        {
            throw CreateException(exception.InnerExceptions.OfType<OptionsValidationException>().SelectMany(inner => inner.Failures));
        }
        catch (InvalidOperationException exception)
        {
            // Text where a number is needed, for example. The message has the name of the setting and what is written in it.
            throw CreateException([exception.Message]);
        }
    }

    /// <summary>For a mistake of the person who installs the program. It ends the program with these lines and without a stack trace.</summary>
    public static OptionsValidationException CreateException(IEnumerable<string> failures) =>
        new(Options.DefaultName, typeof(SettingsValidationExtensions), failures);
}
