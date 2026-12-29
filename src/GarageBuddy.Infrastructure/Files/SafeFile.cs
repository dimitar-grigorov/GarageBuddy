namespace GarageBuddy.Infrastructure.Files;

/// <summary>Writes a file so that nobody reads a half of it and no link that was left in its place is followed.</summary>
public static class SafeFile
{
    public const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    /// <summary>With <paramref name="overwrite"/> off it throws when the file is already there.</summary>
    public static void Write(string path, string text, UnixFileMode? mode = null, bool overwrite = true)
    {
        var temporary = $"{path}.{Guid.NewGuid():N}";
        try
        {
            using (var writer = new StreamWriter(Create(temporary, mode)))
            {
                writer.Write(text);
            }

            File.Move(temporary, path, overwrite);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    /// <summary>Throws when there is already a file or a link, which the other modes would follow. On Windows the folder decides who may read it.</summary>
    public static FileStream Create(string path, UnixFileMode? mode)
    {
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (mode is not null && !OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = mode;
        }

        return new FileStream(path, options);
    }
}
