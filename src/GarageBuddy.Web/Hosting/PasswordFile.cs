using System.Security.Cryptography;

namespace GarageBuddy.Web.Hosting;

/// <summary>The command "make-password": makes up the password of the database before its server starts for the first time.</summary>
internal static class PasswordFile
{
    public static int Make()
    {
        var file = Path.Combine(SettingsSources.SecretsFolder, "Database__Password");
        if (!File.Exists(file) || new FileInfo(file).Length == 0)
        {
            File.WriteAllText(file + ".new", RandomNumberGenerator.GetHexString(64, lowercase: true));
            File.Move(file + ".new", file, overwrite: true);
        }

        return 0;
    }
}
