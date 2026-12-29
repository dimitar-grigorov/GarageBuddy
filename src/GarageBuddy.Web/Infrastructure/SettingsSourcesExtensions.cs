using GarageBuddy.Infrastructure.Files;

namespace GarageBuddy.Web.Infrastructure;

/// <summary>The sources of the settings, from the weakest to the strongest: appsettings.json, settings.json from the setup,
/// secret files, environment variables, the command line.</summary>
internal static class SettingsSourcesExtensions
{
    public const string SecretsFolder = "/run/secrets";

    /// <summary>Finds the data folder, because settings.json is in it, and registers it for the services too.</summary>
    public static DataFolder AddDataFolderAndSettings(this IHostApplicationBuilder builder, string[] args)
    {
        try
        {
            var dataFolder = DataFolder.Open(builder.Configuration, builder.Environment);
            builder.Services.AddSingleton(dataFolder);

            // The builder has already added the environment and the command line. They are added again, because the last source wins.
            builder.Configuration
                .AddJsonFile(dataFolder.SettingsFile, optional: true)
                .AddKeyPerFile(SecretsFolder, optional: true)
                .AddEnvironmentVariables()
                .AddCommandLine(args);
            return dataFolder;
        }
        catch (InvalidDataException exception)
        {
            // It names only the file. What is wrong in it, and on which line, is in the exception inside.
            throw SettingsValidationExtensions.CreateException([$"{exception.Message} {exception.GetBaseException().Message}"]);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw SettingsValidationExtensions.CreateException([$"The program cannot use a file or a folder that it needs. {exception.Message}"]);
        }
    }
}
