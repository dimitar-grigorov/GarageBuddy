namespace GarageBuddy.Web.Hosting;

/// <summary>Where the settings come from, each one stronger than the one before it:
/// appsettings.json, settings.json from the setup, secret files, environment variables, the command line.</summary>
internal static class SettingsSources
{
    public const string SecretsFolder = "/run/secrets";

    /// <summary>ASP.NET Core has read the first and the last two. They are read again here, because the last word wins.</summary>
    public static DataFolder AddGarageSettings(this IHostApplicationBuilder builder, string[] args)
    {
        var data = new DataFolder(builder.Configuration, builder.Environment);
        builder.Services.AddSingleton(data);
        builder.Configuration
            .AddJsonFile(data.SettingsFile, optional: true)
            .AddKeyPerFile(SecretsFolder, optional: true)
            .AddEnvironmentVariables()
            .AddCommandLine(args);
        return data;
    }
}
