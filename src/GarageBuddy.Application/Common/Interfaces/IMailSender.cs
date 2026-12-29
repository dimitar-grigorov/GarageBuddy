namespace GarageBuddy.Application.Common.Interfaces;

/// <summary>Sends mails: through a mail server or, in the tests, to a list in memory.</summary>
public interface IMailSender
{
    /// <summary>False when no mail server is set up. Features that need mail say so instead of failing.</summary>
    bool IsConfigured { get; }

    Task SendAsync(MailMessage message, CancellationToken cancellationToken = default);
}
