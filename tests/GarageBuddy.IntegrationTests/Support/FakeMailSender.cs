using System.Collections.Concurrent;

namespace GarageBuddy.IntegrationTests.Support;

/// <summary>Keeps the mails instead of sending them.</summary>
public sealed class FakeMailSender : IMailSender
{
    private readonly ConcurrentQueue<MailMessage> _sent = [];

    public bool IsConfigured { get; set; } = true;

    /// <summary>The mail server does not answer.</summary>
    public bool IsBroken { get; set; }

    public int FailureCount { get; private set; }

    public Task SendAsync(MailMessage message, CancellationToken cancellationToken = default)
    {
        if (IsBroken)
        {
            FailureCount++;
            throw new IOException("The mail server does not answer.");
        }

        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    public IReadOnlyList<MailMessage> GetMailsTo(string address) => [.. _sent.Where(m => m.To == address)];
}
