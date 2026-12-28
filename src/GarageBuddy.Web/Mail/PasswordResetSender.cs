using System.Threading.Channels;

namespace GarageBuddy.Web.Mail;

/// <summary>Sends the mails for a new password one after another in the background, so an unknown address is answered equally fast.</summary>
public sealed partial class PasswordResetSender(PasswordResetMail mail, ILogger<PasswordResetSender> logger) : BackgroundService
{
    // So many can wait only if the mail server is very slow or somebody is playing.
    private const int Capacity = 100;

    private readonly Channel<string> _emails = Channel.CreateBounded<string>(new BoundedChannelOptions(Capacity) { SingleReader = true });

    public void Enqueue(string email)
    {
        if (!_emails.Writer.TryWrite(email))
        {
            LogFull(logger, Capacity);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var email in _emails.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await mail.SendAsync(email, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                LogFailed(logger, exception);
            }
        }
    }

    [LoggerMessage(LogLevel.Warning, "{Capacity} mails for a new password are waiting already, so one more was refused.")]
    private static partial void LogFull(ILogger logger, int capacity);

    [LoggerMessage(LogLevel.Error, "The mail for a new password was not sent.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
