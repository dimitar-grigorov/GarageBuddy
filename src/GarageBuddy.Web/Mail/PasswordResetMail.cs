using System.Text.Encodings.Web;
using GarageBuddy.Web.Hosting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Mail;

/// <summary>The link for a new password and the mail with it. <see cref="PasswordResetSender"/> decides when it is sent.</summary>
public sealed class PasswordResetMail(IServiceScopeFactory scopes, IMailSender mails, IMemoryCache cache, IOptions<SiteSettings> site)
{
    // Otherwise anyone could fill the mail box of someone whose address they know.
    private static readonly TimeSpan BetweenMails = TimeSpan.FromMinutes(5);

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

    /// <summary>Does nothing for an unknown address and for one that got a mail a moment ago.</summary>
    public async Task SendAsync(string email, CancellationToken cancellationToken = default)
    {
        if (await CreateLinkAsync(email) is not { } link || cache.TryGetValue(GetCacheKey(link), out _))
        {
            return;
        }

        var text = $"""
            <p>Someone, hopefully you, asked for a new password for {HtmlEncoder.Default.Encode(_publicUrl!)}.</p>
            <p><a href="{HtmlEncoder.Default.Encode(link.Url)}">Choose a new password</a></p>
            <p>The link works for {AccessLimits.ResetLinkHours} hours. If it was not you, simply ignore this mail.</p>
            """;

        // Never to the typed address: two that look equal to a database can be two mail boxes.
        await mails.SendAsync(new MailMessage(link.Email, "New password for GarageBuddy", text), cancellationToken);
        cache.Set(GetCacheKey(link), true, BetweenMails);
    }

    private static (Type Owner, string Email) GetCacheKey(ResetLink link) => (typeof(PasswordResetMail), link.Email);
}
