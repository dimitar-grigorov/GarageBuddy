using MimeKit;

namespace GarageBuddy.Infrastructure.Mail;

/// <summary>The mail server. Examples for the popular ones are in docs/INSTALLATION.md.</summary>
public sealed class MailSettings
{
    public const string Section = "Mail";

    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    public string? User { get; set; }

    public string? Password { get; set; }

    public string? From { get; set; }

    public string FromName { get; set; } = "GarageBuddy";

    /// <summary>Only for a mail server on the same machine, because anyone on the way can read such mails.</summary>
    public bool AllowUnencrypted { get; set; }

    /// <summary>For trying the program without a mail server: the mails are written here as files. A server above wins.</summary>
    public string? Folder { get; set; }

    internal MimeMessage Compose(MailMessage message, string from)
    {
        var mail = new MimeMessage();
        mail.From.Add(new MailboxAddress(FromName, from));
        mail.To.Add(MailboxAddress.Parse(message.To));
        mail.Subject = message.Subject;
        mail.Body = new BodyBuilder { HtmlBody = message.Html }.ToMessageBody();
        return mail;
    }
}
