using GarageBuddy.Infrastructure.Backup;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Infrastructure.Mail;
using GarageBuddy.Web.Setup;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Hosting;

/// <summary>Looks at every setting once on start, so that a mistake is told then and not by the first page that needs it.</summary>
internal static class SettingsCheck
{
    public static void CheckSettings(this IConfiguration configuration)
    {
        CheckValues<SiteSettings>(configuration, SiteSettings.Section);
        CheckValues<DatabaseSettings>(configuration, DatabaseSettings.Section);
        CheckValues<MailSettings>(configuration, MailSettings.Section);
        CheckValues<BackupSettings>(configuration, BackupSettings.Section);
        CheckValues<SetupSettings>(configuration, SetupSettings.Section);
        configuration.GetSection(SiteSettings.Section).Get<SiteSettings>()?.Check();

        // Otherwise no mail would ever leave, and the first to learn it would be somebody with a forgotten password.
        var (host, from) = ($"{MailSettings.Section}:{nameof(MailSettings.Host)}", $"{MailSettings.Section}:{nameof(MailSettings.From)}");
        if (configuration[host].TrimToNull() is not null && configuration[from].TrimToNull() is null)
        {
            throw Wrong(from, null, $"Write the address from which the mails come, because {InEnvFile(host)} is filled in.");
        }
    }

    /// <summary>One line for the person who wrote the setting. The program ends with it.</summary>
    public static OptionsValidationException Wrong(string setting, string? value, string advice) =>
        new(setting, typeof(SettingsCheck), [$"{InEnvFile(setting)} cannot be {(string.IsNullOrWhiteSpace(value) ? "empty" : $"\"{value}\"")}. {advice}"]);

    // Only what is not ordinary text can be wrong here, so a password is never shown.
    private static void CheckValues<T>(IConfiguration configuration, string section)
    {
        foreach (var property in typeof(T).GetProperties())
        {
            var setting = $"{section}:{property.Name}";
            var optional = Nullable.GetUnderlyingType(property.PropertyType);
            if (configuration[setting] is not { } value || (value.Length == 0 && optional is not null))
            {
                continue;
            }

            var type = optional ?? property.PropertyType;
            var advice = type switch
            {
                { IsArray: true } when value.Length > 0 => $"Write it as {InEnvFile(setting)}__0.",
                { IsEnum: true } when !Enum.TryParse(type, value, ignoreCase: true, out _) => $"Write {string.Join(" or ", Enum.GetNames(type))}.",
                _ when type == typeof(bool) && !bool.TryParse(value, out _) => "Write true or false.",

                // All numbers so far are ports.
                _ when type == typeof(int) && !(int.TryParse(value, out var port) && port is > 0 and <= 65535) => "Write a number from 1 to 65535.",
                _ => null,
            };
            if (advice is not null)
            {
                throw Wrong(setting, value, advice);
            }
        }
    }

    private static string InEnvFile(string setting) => setting.Replace(":", "__", StringComparison.Ordinal);
}
