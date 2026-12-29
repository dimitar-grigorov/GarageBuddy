using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace GarageBuddy.Infrastructure.Mail;

/// <summary>Works with any mail server and any service that has one, such as SendGrid or Brevo.</summary>
internal sealed partial class SmtpMailSender(IOptions<MailSettings> options, ILogger<SmtpMailSender> logger) : IMailSender
{
    private readonly MailSettings _settings = options.Value;

    public bool IsConfigured => _settings.Host.TrimToNull() is not null && _settings.From.TrimToNull() is not null;

    public async Task SendAsync(MailMessage message, CancellationToken cancellationToken = default)
    {
        if (_settings.Host.TrimToNull() is not { } host || _settings.From.TrimToNull() is not { } from)
        {
            throw new InvalidOperationException("No mail server is set up.");
        }

        using var mail = new MimeMessage();
        mail.From.Add(new MailboxAddress(_settings.FromName, from));
        mail.To.Add(MailboxAddress.Parse(message.To));
        mail.Subject = message.Subject;
        mail.Body = new BodyBuilder { HtmlBody = message.Html }.ToMessageBody();

        using var client = new SmtpClient();
        var security = _settings.AllowUnencrypted ? SecureSocketOptions.Auto
            : _settings.Port == 465 ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTls;
        await client.ConnectAsync(host, _settings.Port, security, cancellationToken);
        if (_settings.User.TrimToNull() is { } user)
        {
            await client.AuthenticateAsync(user, _settings.Password ?? string.Empty, cancellationToken);
        }

        await client.SendAsync(new SendRequest(mail), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);

        // Never the text: a mail may carry a link that opens an account.
        LogSent(message.Subject);
    }

    [LoggerMessage(LogLevel.Information, "A mail was sent: {Subject}")]
    private partial void LogSent(string subject);
}
