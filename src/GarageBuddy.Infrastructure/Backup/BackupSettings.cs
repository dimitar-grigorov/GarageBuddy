namespace GarageBuddy.Infrastructure.Backup;

/// <summary>Where the backups are, and whether the pages warn when there are none.</summary>
public sealed class BackupSettings
{
    public const string SectionName = "Backup";

    public string Folder { get; set; } = "backups";

    /// <summary>Off for those who make their backups in another way.</summary>
    public bool Reminder { get; set; } = true;
}
