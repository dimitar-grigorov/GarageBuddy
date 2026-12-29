using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Infrastructure.Mail;

/// <summary>The mail server. Examples for the popular ones are in docs/CONFIGURATION.md.</summary>
public sealed class MailSettings
{
    public const string SectionName = "Mail";

    public string? Host { get; set; }

    [Range(1, 65535, ErrorMessage = "Mail__Port must be a number from 1 to 65535.")]
    public int Port { get; set; } = 587;

    public string? User { get; set; }

    public string? Password { get; set; }

    public string? From { get; set; }

    public string FromName { get; set; } = "GarageBuddy";

    /// <summary>Only for a mail server on the same machine, because anyone on the way can read such mails.</summary>
    public bool AllowUnencrypted { get; set; }
}
