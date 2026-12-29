using System.Security.Cryptography;
using GarageBuddy.Infrastructure.Files;
using GarageBuddy.Web.Infrastructure;

namespace GarageBuddy.Web.Commands;

/// <summary>"make-password" makes up the password of the database before its server starts for the first time.</summary>
internal static class MakePasswordCommand
{
    public static int Run()
    {
        if (!Directory.Exists(SettingsSourcesExtensions.SecretsFolder))
        {
            Console.Error.WriteLine($"There is no folder {SettingsSourcesExtensions.SecretsFolder}. In compose.yaml it is a volume.");
            return 1;
        }

        var file = Path.Combine(SettingsSourcesExtensions.SecretsFolder, "Database__Password");
        if (!File.Exists(file) || new FileInfo(file).Length == 0)
        {
            // Open for others, because the database server and the site read it as different users.
            SafeFile.Write(file, RandomNumberGenerator.GetHexString(64, lowercase: true));
        }

        return 0;
    }
}
