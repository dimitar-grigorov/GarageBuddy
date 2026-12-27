using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Infrastructure;

/// <summary>Works with any mail server and any service that has one, such as SendGrid or Brevo.</summary>
internal sealed partial class SmtpMailSender(IOptions<MailSettings> options, ILogger<SmtpMailSender> logger) : IMailSender
{
    private readonly MailSettings settings = options.Value;

    public bool IsConfigured => settings.Host.TrimToNull() is not null && settings.From.TrimToNull() is not null;

    public async Task SendAsync(MailMessage message, CancellationToken cancellation = default)
    {
        if (settings.Host.TrimToNull() is not { } host || settings.From.TrimToNull() is not { } from)
        {
            throw new InvalidOperationException("No mail server is set up.");
        }

        using var mail = settings.Compose(message, from);
        using var client = new SmtpClient();
        var security = settings.AllowUnencrypted ? SecureSocketOptions.Auto
            : settings.Port == 465 ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTls;
        await client.ConnectAsync(host, settings.Port, security, cancellation);
        if (settings.User.TrimToNull() is { } user)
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
