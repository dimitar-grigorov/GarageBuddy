namespace GarageBuddy.Kernel;

public sealed record MailMessage(string To, string Subject, string Html);

public interface IMailSender
{
    /// <summary>False when no mail server is set up. Features that need mail say so instead of failing.</summary>
    bool IsConfigured { get; }

    Task SendAsync(MailMessage message, CancellationToken cancellation = default);
}
