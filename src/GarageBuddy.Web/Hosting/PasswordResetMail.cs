using System.Text.Encodings.Web;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web;

public sealed record ResetLink(string Email, string Url);

/// <summary>Sends the link for a new password in the background, so an unknown address is answered equally fast.</summary>
public sealed partial class PasswordResetMail(
    IServiceScopeFactory scopes, IMailSender mails, IMemoryCache cache, IOptions<SiteSettings> site, ILogger<PasswordResetMail> logger)
{
    // Otherwise anyone could fill the mail box of someone whose address they know.
    private static readonly TimeSpan BetweenMails = TimeSpan.FromMinutes(5);

    private readonly Lock _lock = new();

    private readonly string? _publicUrl = site.Value.PublicUrl.TrimToNull()?.TrimEnd('/');

    public bool IsPossible => _publicUrl is not null && mails.IsConfigured;

    /// <summary>False when nobody has said where the garage is. Then a link has no beginning.</summary>
    public bool HasAddress => _publicUrl is not null;

    /// <summary>Null when there is no such active account.</summary>
    public async Task<ResetLink?> CreateLinkAsync(string email)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AccountService>().CreatePasswordResetAsync(email) is { } reset
            ? new ResetLink(reset.Email, QueryHelpers.AddQueryString(
                $"{_publicUrl}/Account/ResetPassword", new Dictionary<string, string?> { ["email"] = reset.Email, ["code"] = reset.Code }))
            : null;
    }

    public Task SendAsync(string email)
    {
        return Task.Run(async () =>
        {
            try
            {
                if (await CreateLinkAsync(email) is not { } link || !TryReserve(link))
                {
                    return;
                }

                var text = $"""
                    <p>Someone, hopefully you, asked for a new password for {HtmlEncoder.Default.Encode(_publicUrl!)}.</p>
                    <p><a href="{HtmlEncoder.Default.Encode(link.Url)}">Choose a new password</a></p>
                    <p>The link works for {AccessLimits.ResetLinkHours} hours. If it was not you, simply ignore this mail.</p>
                    """;

                // Never to the typed address: two that look equal to a database can be two mail boxes.
                try
                {
                    await mails.SendAsync(new MailMessage(link.Email, "New password for GarageBuddy", text));
                }
                catch
                {
                    // Nothing has arrived, so there is nothing to wait for before the next try.
                    cache.Remove(GetCacheKey(link));
                    throw;
                }
            }
            catch (Exception exception)
            {
                LogFailed(logger, exception);
            }
        });
    }

    // Of two quick requests only the first one sends a mail.
    private bool TryReserve(ResetLink link)
    {
        lock (_lock)
        {
            if (cache.TryGetValue(GetCacheKey(link), out _))
            {
                return false;
            }

            cache.Set(GetCacheKey(link), true, BetweenMails);
            return true;
        }
    }

    private static (Type Owner, string Email) GetCacheKey(ResetLink link) => (typeof(PasswordResetMail), link.Email);

    [LoggerMessage(LogLevel.Error, "The mail for a new password was not sent.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
