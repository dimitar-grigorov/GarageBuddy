using GarageBuddy.Web.Controllers;
using GarageBuddy.Web.Infrastructure;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Services;

/// <summary>Makes the link with which a person chooses a new password.</summary>
public sealed class PasswordResetLinkGenerator(IServiceScopeFactory scopes, IOptions<SiteSettings> site)
{
    /// <summary>The address of the site. Null when Site:PublicUrl is not set, and then a link has no scheme and host.</summary>
    public string? PublicUrl { get; } = site.Value.PublicUrl?.TrimEnd('/');

    /// <summary>Null when there is no such active account.</summary>
    public async Task<PasswordResetLink?> GenerateAsync(string email)
    {
        await using var scope = scopes.CreateAsyncScope();
        var reset = await scope.ServiceProvider.GetRequiredService<AccountService>().CreatePasswordResetAsync(email);
        if (reset is null)
        {
            return null;
        }

        var query = new Dictionary<string, string?> { ["email"] = reset.Email, ["code"] = reset.Code };
        return new PasswordResetLink(reset.Email, QueryHelpers.AddQueryString($"{PublicUrl}/Account/{nameof(AccountController.ResetPassword)}", query));
    }
}
