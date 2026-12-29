namespace GarageBuddy.Web.Infrastructure;

/// <summary>The folder with the program's own files, such as appsettings.json and wwwroot.</summary>
internal static class ContentRoot
{
    /// <summary>Null means the current directory. A service or a scheduled task starts in another one, so then it is the folder of the program.</summary>
    public static string? Find() => Directory.Exists("wwwroot") ? null : AppContext.BaseDirectory;
}
