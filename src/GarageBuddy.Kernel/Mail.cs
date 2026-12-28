namespace GarageBuddy.Kernel;

public sealed record MailMessage(string To, string Subject, string Html);

/// <summary>Sends mails, no matter how: through a mail server, to a folder or, in the tests, to a list in memory.</summary>
public interface IMailSender
{
    /// <summary>False when no mail server is set up. Features that need mail say so instead of failing.</summary>
    bool IsConfigured { get; }

    Task SendAsync(MailMessage message, CancellationToken cancellationToken = default);
}
