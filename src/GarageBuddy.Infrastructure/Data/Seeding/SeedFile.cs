using System.Text.Json;

namespace GarageBuddy.Infrastructure.Data.Seeding;

/// <summary>Reads the files in this folder. They are inside the program.</summary>
internal static class SeedFile
{
    public static async Task<T> ReadAsync<T>(string file, CancellationToken cancellationToken)
    {
        await using var stream = typeof(SeedFile).Assembly.GetManifestResourceStream(typeof(SeedFile), file)
            ?? throw new InvalidOperationException($"The data file {file} is missing from the program.");
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonSerializerOptions.Web, cancellationToken)
            ?? throw new InvalidOperationException($"The data file {file} is empty.");
    }
}
