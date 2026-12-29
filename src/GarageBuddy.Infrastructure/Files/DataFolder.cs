using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace GarageBuddy.Infrastructure.Files;

/// <summary>The folder for what is not in the database: settings.json, the keys that sign the cookies and the id of this installation.</summary>
public sealed class DataFolder
{
    private DataFolder(string fullName, DirectoryInfo keys, string installationId)
    {
        FullName = fullName;
        Keys = keys;
        InstallationId = installationId;
    }

    public string FullName { get; }

    public DirectoryInfo Keys { get; }

    /// <summary>Random, made on the first start and never changed. It keeps apart the cookies and the backups of two installations.</summary>
    public string InstallationId { get; }

    /// <summary>Written by the backup service, read by the site.</summary>
    public string BackupStatusFile => Path.Combine(FullName, "backup-status.json");

    public string SettingsFile => Path.Combine(FullName, "settings.json");

    /// <summary>The folder from the settings. On the first start it is created, with the folder for the keys and the id in it. Throws when the program may not write there.</summary>
    public static DataFolder Open(IConfiguration configuration, IHostEnvironment environment)
    {
        var fullName = Path.GetFullPath(configuration["DataFolder"] ?? "data", environment.ContentRootPath);
        CreatePrivate(fullName);
        var keys = CreatePrivate(Path.Combine(fullName, "keys"));
        EnsureWritable(fullName);
        EnsureWritable(keys.FullName);
        return new DataFolder(fullName, keys, ReadOrCreateId(Path.Combine(fullName, "garage-id")));
    }

    private static string ReadOrCreateId(string file)
    {
        if (!File.Exists(file))
        {
            try
            {
                // Not a secret, it is part of the cookie name. The backup service may create it as root, and the site has to read it.
                SafeFile.Write(file, RandomNumberGenerator.GetHexString(12, lowercase: true), overwrite: false);
            }
            catch (IOException) when (File.Exists(file))
            {
                // Another process was faster, so its id is the one.
            }
        }

        return File.ReadAllText(file).Trim();
    }

    // Otherwise the site opens and every login page fails, because a key for the cookies cannot be written.
    private static void EnsureWritable(string folder) =>
        File.Create(Path.Combine(folder, $"write-test-{Path.GetRandomFileName()}"), bufferSize: 1, FileOptions.DeleteOnClose).Dispose();

    // settings.json holds the password of the database. The permissions of an existing folder may be set on purpose, so they stay.
    private static DirectoryInfo CreatePrivate(string folder)
    {
        if (!OperatingSystem.IsWindows())
        {
            return Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        var directory = new DirectoryInfo(folder);
        if (!directory.Exists)
        {
            var security = new DirectorySecurity();
            security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            using var current = WindowsIdentity.GetCurrent();
            foreach (var identity in new[] { current.User!, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null) })
            {
                security.AddAccessRule(new FileSystemAccessRule(
                    identity, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            }

            directory.Create(security);
        }

        return directory;
    }
}
