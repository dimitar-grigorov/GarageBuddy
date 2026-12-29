using GarageBuddy.Infrastructure.Data.Connection;
using GarageBuddy.Web.Services;

namespace GarageBuddy.Web.Commands;

/// <summary>"reset-password" shows the link that a mail would bring, for a garage without a mail server.</summary>
internal sealed partial class ResetPasswordCommand(PasswordResetLinkGenerator passwordResetLinkGenerator, ILogger<ResetPasswordCommand> logger)
{
    public async Task<int> RunAsync(string email)
    {
        try
        {
            var link = await passwordResetLinkGenerator.GenerateAsync(email);
            if (link is null)
            {
                Console.Error.WriteLine($"There is no active account {email}.");
                return 1;
            }

            Console.WriteLine($"Open this within {AccountLimits.ResetLinkHours} hours and choose a new password:");
            Console.WriteLine(passwordResetLinkGenerator.PublicUrl is not null ? link.Url : $"ADDRESS{link.Url}");
            if (passwordResetLinkGenerator.PublicUrl is null)
            {
                Console.WriteLine("Instead of ADDRESS write the one you open the garage with, such as http://localhost:8080. The setting Site__PublicUrl does it by itself.");
            }

            return 0;
        }
        catch (Exception exception) when (DatabaseErrors.Describe(exception) is { } problem)
        {
            LogFailed(exception);
            Console.Error.WriteLine(problem);
            return 1;
        }
    }

    [LoggerMessage(LogLevel.Error, "The link for a new password was not made.")]
    private partial void LogFailed(Exception exception);
}
