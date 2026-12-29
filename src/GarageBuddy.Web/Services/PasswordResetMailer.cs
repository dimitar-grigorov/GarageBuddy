using System.Text.Encodings.Web;
using Microsoft.Extensions.Caching.Memory;

namespace GarageBuddy.Web.Services;

/// <summary>Sends the mail with the link for a new password. <see cref="PasswordResetWorker"/> calls it in the background.</summary>
public sealed class PasswordResetMailer(PasswordResetLinkGenerator passwordResetLinkGenerator, IMailSender mailSender, IMemoryCache cache)
{
    // Otherwise a stranger could fill the mail box of somebody whose address they know.
    private static readonly TimeSpan MinInterval = TimeSpan.FromMinutes(5);

    /// <summary>False without a mail server, and without an address that the link could lead to.</summary>
    public bool CanSend => passwordResetLinkGenerator.PublicUrl is not null && mailSender.IsConfigured;

    /// <summary>Does nothing for an unknown address and for one that got a mail a moment ago.</summary>
    public async Task SendAsync(string email, CancellationToken cancellationToken = default)
    {
        if (await passwordResetLinkGenerator.GenerateAsync(email) is not { } link || cache.TryGetValue(GetCacheKey(link), out _))
        {
            return;
        }

        var text = $"""
            <p>Someone, hopefully you, asked for a new password for {HtmlEncoder.Default.Encode(passwordResetLinkGenerator.PublicUrl!)}.</p>
            <p><a href="{HtmlEncoder.Default.Encode(link.Url)}">Choose a new password</a></p>
            <p>The link works for {AccountLimits.ResetLinkHours} hours. If it was not you, simply ignore this mail.</p>
            """;

        // Always to the address in the account: the database may take two different mail boxes for the same one.
        await mailSender.SendAsync(new MailMessage(link.Email, "New password for GarageBuddy", text), cancellationToken);
        cache.Set(GetCacheKey(link), true, MinInterval);
    }

    private static (Type Owner, string Email) GetCacheKey(PasswordResetLink link) => (typeof(PasswordResetMailer), link.Email);
}
