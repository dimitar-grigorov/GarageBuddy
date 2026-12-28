using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Infrastructure.Mail;

/// <summary>Writes the mails as files that every mail program opens, and sends none. For trying the program.</summary>
internal sealed partial class FolderMailSender(IOptions<MailSettings> options, ILogger<FolderMailSender> logger) : IMailSender
{
    private readonly MailSettings _settings = options.Value;

    public bool IsConfigured => true;

    public async Task SendAsync(MailMessage message, CancellationToken cancellationToken = default)
    {
        var folder = Directory.CreateDirectory(_settings.Folder.TrimToNull()!);
        var file = Path.Combine(folder.FullName, $"{Guid.CreateVersion7():N}.eml");

        using var mail = _settings.Compose(message, _settings.From.TrimToNull() ?? "garage@localhost");
        await mail.WriteToAsync(file, cancellationToken);
        LogWritten(logger, message.Subject, file);
    }

    [LoggerMessage(LogLevel.Information, "The mail \"{Subject}\" is not sent but written to {File}")]
    private static partial void LogWritten(ILogger logger, string subject, string file);
}
