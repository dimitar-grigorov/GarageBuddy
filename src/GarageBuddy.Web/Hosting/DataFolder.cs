using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using GarageBuddy.Infrastructure.Database;

namespace GarageBuddy.Web.Hosting;

/// <summary>What the program keeps outside the database: its settings, the keys that sign cookies and the name of this garage in a browser.</summary>
public sealed class DataFolder
{
    private const UnixFileMode OnlyOwner = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    // The program does not care about letter case in names, so "site" and "Site" must not become two entries.
    private static readonly JsonNodeOptions AnyCase = new() { PropertyNameCaseInsensitive = true };

    public DataFolder(IConfiguration configuration, IHostEnvironment environment)
    {
        FullName = Path.GetFullPath(configuration["DataFolder"] ?? "data", environment.ContentRootPath);
        CreatePrivate(FullName);
        Keys = CreatePrivate(Path.Combine(FullName, "keys"));
        GarageId = ReadOrMakeId(Path.Combine(FullName, "garage-id"));
    }

    public string FullName { get; }

    public DirectoryInfo Keys { get; }

    /// <summary>Random, made on the first start and never changed. It keeps apart the cookies and the backups of two installations.</summary>
    public string GarageId { get; }

    /// <summary>Written by the backup service, read by the site.</summary>
    public string BackupStatus => Path.Combine(FullName, "backup-status.json");

    public string SettingsFile => Path.Combine(FullName, "settings.json");

    /// <summary>Keeps the rest of the file. The database is null when it came from outside or is already there.</summary>
    public async Task SaveSettingsAsync(DatabaseSettings? database, string publicUrl, CancellationToken cancellationToken = default)
    {
        var settings = File.Exists(SettingsFile)
            ? JsonNode.Parse(await File.ReadAllTextAsync(SettingsFile, cancellationToken), AnyCase, new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject()
            : new JsonObject(AnyCase);

        if (database is not null)
        {
            settings[DatabaseSettings.Section] = JsonSerializer.SerializeToNode(database, Json);
        }

        if (settings[SiteSettings.Section] is not JsonObject site)
        {
            settings[SiteSettings.Section] = site = new JsonObject(AnyCase);
        }

        site[nameof(SiteSettings.PublicUrl)] = publicUrl;

        var temporary = SettingsFile + ".new";
        await using (var file = new StreamWriter(temporary, GetPrivateFileOptions()))
        {
            await file.WriteAsync(settings.ToJsonString(Json).AsMemory(), cancellationToken);
        }

        File.Move(temporary, SettingsFile, overwrite: true);
    }

    private static string ReadOrMakeId(string file)
    {
        if (!File.Exists(file))
        {
            var temporary = $"{file}.{Guid.NewGuid():N}";

            // Not a secret, every browser sees it. The backup service may be the first to make it, and the site under another user reads it.
            File.WriteAllText(temporary, RandomNumberGenerator.GetHexString(12, lowercase: true));

            try
            {
                File.Move(temporary, file);
            }
            catch (IOException) when (File.Exists(file))
            {
                // A command that started at the same moment was faster, and its name stays.
                File.Delete(temporary);
            }
        }

        return File.ReadAllText(file).Trim();
    }

    private static FileStreamOptions GetPrivateFileOptions()
    {
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = OnlyOwner;
        }

        return options;
    }

    // The password of the database is inside. The rights of an existing folder may be set on purpose.
    private static DirectoryInfo CreatePrivate(string folder)
    {
        if (!OperatingSystem.IsWindows())
        {
            return Directory.CreateDirectory(folder, OnlyOwner | UnixFileMode.UserExecute);
        }

        var directory = new DirectoryInfo(folder);
        if (!directory.Exists)
        {
            var rights = new DirectorySecurity();
            rights.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            using var me = WindowsIdentity.GetCurrent();
            foreach (var who in new[] { me.User!, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null) })
            {
                rights.AddAccessRule(new FileSystemAccessRule(
                    who, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            }

            directory.Create(rights);
        }

        return directory;
    }
}
