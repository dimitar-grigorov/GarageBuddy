using System.Text.Json;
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
        Keys = CreatePrivate(Path.Combine(path, "keys"));
    }

    public DirectoryInfo Keys { get; }

    public string SettingsFile => Path.Combine(path, "settings.json");

    /// <summary>What the setup has collected. The database is left out when it was given from outside, for example by Docker.</summary>
    public async Task SaveSettingsAsync(DatabaseSettings? database, string publicUrl, CancellationToken cancellation = default)
    {
        var temporary = SettingsFile + ".new";
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = OnlyOwner;
        }

        await using (var file = new FileStream(temporary, options))
        {
            await JsonSerializer.SerializeAsync(file, new Content(database, new SiteSettings { PublicUrl = publicUrl }), Json, cancellation);
        }

        File.Move(temporary, SettingsFile, overwrite: true);
    }

    private static DirectoryInfo CreatePrivate(string folder) => OperatingSystem.IsWindows()
        ? Directory.CreateDirectory(folder)
        : Directory.CreateDirectory(folder, OnlyOwner | UnixFileMode.UserExecute);

    private sealed record Content(DatabaseSettings? Database, SiteSettings Site);
}
