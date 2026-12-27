using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using MimeKit;

namespace GarageBuddy.Infrastructure;

public sealed class MailSettings
{
    public const string Section = "Mail";

    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    public string? User { get; set; }

    public string? Password { get; set; }

    public string? From { get; set; }

    public string FromName { get; set; } = "GarageBuddy";

    /// <summary>Only for a mail server on the same machine. Without encryption anyone on the way can read the mails.</summary>
    public bool AllowUnencrypted { get; set; }
}

internal sealed partial class SmtpMailSender(IOptions<MailSettings> options, ILogger<SmtpMailSender> logger) : IMailSender
{
    private readonly MailSettings settings = options.Value;

    public bool IsConfigured => settings.Host.Clean() is not null && settings.From.Clean() is not null;

    public async Task SendAsync(MailMessage message, CancellationToken cancellation = default)
    {
        if (settings.Host.Clean() is not { } host || settings.From.Clean() is not { } from)
        {
            throw new InvalidOperationException("No mail server is set up.");
        }

        using var mail = new MimeMessage();
        mail.From.Add(new MailboxAddress(settings.FromName, from));
        mail.To.Add(MailboxAddress.Parse(message.To));
        mail.Subject = message.Subject;
        mail.Body = new BodyBuilder { HtmlBody = message.Html }.ToMessageBody();

        using var client = new SmtpClient();
        var security = settings.AllowUnencrypted ? SecureSocketOptions.Auto
            : settings.Port == 465 ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTls;
        await client.ConnectAsync(host, settings.Port, security, cancellation);
        if (settings.User.Clean() is { } user)
        {
            await client.AuthenticateAsync(user, settings.Password ?? string.Empty, cancellation);
        }

        await client.SendAsync(new SendRequest(mail), cancellation);
        await client.DisconnectAsync(quit: true, cancellation);

        // Never the text: a mail may carry a link that opens an account.
        LogSent(logger, message.Subject);
    }

    [LoggerMessage(LogLevel.Information, "A mail was sent: {Subject}")]
    private static partial void LogSent(ILogger logger, string subject);
}
