using System.Text.Encodings.Web;

using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web;

/// <summary>Sends the link for a new password in the background, so that the page answers equally fast for an unknown address.</summary>
public sealed partial class PasswordResetMail(IServiceScopeFactory scopes, IOptions<SiteSettings> site, ILogger<PasswordResetMail> logger)
{
    private readonly string? address = site.Value.PublicUrl.Clean()?.TrimEnd('/');

    public bool IsPossible
    {
        get
        {
            using var scope = scopes.CreateScope();
            return address is not null && scope.ServiceProvider.GetRequiredService<IMailSender>().IsConfigured;
        }
    }

    public Task SendAsync(string email) => Task.Run(async () =>
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            if (await scope.ServiceProvider.GetRequiredService<AccountService>().CreatePasswordResetCodeAsync(email) is not { } code)
            {
                return;
            }

            var link = QueryHelpers.AddQueryString($"{address}/Account/ResetPassword", new Dictionary<string, string?> { ["email"] = email, ["code"] = code });
            var text = $"""
                <p>Someone, hopefully you, asked for a new password for {HtmlEncoder.Default.Encode(address!)}.</p>
                <p><a href="{HtmlEncoder.Default.Encode(link)}">Choose a new password</a></p>
                <p>The link works for two hours. If it was not you, simply ignore this mail.</p>
                """;
            await scope.ServiceProvider.GetRequiredService<IMailSender>().SendAsync(new MailMessage(email, "New password for GarageBuddy", text));
        }
        catch (Exception exception)
        {
            LogFailed(logger, exception);
        }
    });

    [LoggerMessage(LogLevel.Error, "The mail for a new password was not sent.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
