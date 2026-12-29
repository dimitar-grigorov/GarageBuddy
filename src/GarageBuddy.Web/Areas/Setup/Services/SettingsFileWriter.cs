using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using GarageBuddy.Infrastructure.Data.Connection;
using GarageBuddy.Infrastructure.Files;
using GarageBuddy.Web.Infrastructure;

namespace GarageBuddy.Web.Areas.Setup.Services;

/// <summary>Writes what was chosen in the setup to settings.json, from which the site reads it on its start.</summary>
public sealed class SettingsFileWriter(DataFolder dataFolder)
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly JsonDocumentOptions ReadOptions = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    // The configuration ignores letter case, so "site" and "Site" must not become two entries.
    private static readonly JsonNodeOptions IgnoreCase = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Everything else in the file stays. The database is null when it is configured in another place.</summary>
    public void Save(DatabaseSettings? database, string publicUrl)
    {
        var text = File.Exists(dataFolder.SettingsFile) ? File.ReadAllText(dataFolder.SettingsFile) : "{}";
        var settings = JsonNode.Parse(text, IgnoreCase, ReadOptions)!.AsObject();

        if (database is not null)
        {
            settings[DatabaseSettings.SectionName] = JsonSerializer.SerializeToNode(database, SerializerOptions);
        }

        if (settings[SiteSettings.SectionName] is JsonObject site)
        {
            site[nameof(SiteSettings.PublicUrl)] = publicUrl;
        }
        else
        {
            settings[SiteSettings.SectionName] = new JsonObject { [nameof(SiteSettings.PublicUrl)] = publicUrl };
        }

        SafeFile.Write(dataFolder.SettingsFile, settings.ToJsonString(SerializerOptions), SafeFile.OwnerOnly);
    }
}
