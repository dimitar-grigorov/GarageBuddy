using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace GarageBuddy.Web;

/// <summary>The folder with everything the program keeps outside the database: its settings and the keys that sign cookies.</summary>
public sealed class DataFolder
{
    private const UnixFileMode OnlyOwner = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string path;

    public DataFolder(IConfiguration configuration, IHostEnvironment environment)
    {
        path = Path.GetFullPath(configuration["DataFolder"] ?? "data", environment.ContentRootPath);
        CreatePrivate(path);
        Keys = CreatePrivate(Path.Combine(path, "keys"));
    }

    public DirectoryInfo Keys { get; }

    public string SettingsFile => Path.Combine(path, "settings.json");

    /// <summary>
    /// Writes down what the setup has found out and keeps the rest of the file. The database is null when it was not asked for:
    /// it came from outside, or it is already in the file since an earlier try.
    /// </summary>
    public async Task SaveSettingsAsync(DatabaseSettings? database, string publicUrl, CancellationToken cancellation = default)
    {
        var settings = File.Exists(SettingsFile)
            ? JsonNode.Parse(await File.ReadAllTextAsync(SettingsFile, cancellation), documentOptions: new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject()
            : [];

        if (database is not null)
        {
            settings[DatabaseSettings.Section] = JsonSerializer.SerializeToNode(database, Json);
        }

        if (settings[SiteSettings.Section] is not JsonObject site)
        {
            settings[SiteSettings.Section] = site = [];
        }

        site[nameof(SiteSettings.PublicUrl)] = publicUrl;
        await WriteAsync(settings.ToJsonString(Json), cancellation);
    }

    private async Task WriteAsync(string text, CancellationToken cancellation)
    {
        var temporary = SettingsFile + ".new";
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = OnlyOwner;
        }

        await using (var file = new StreamWriter(temporary, options))
        {
            await file.WriteAsync(text.AsMemory(), cancellation);
        }

        File.Move(temporary, SettingsFile, overwrite: true);
    }

    // The password of the database is inside. An existing folder is left as it is: someone may have set its rights on purpose.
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
