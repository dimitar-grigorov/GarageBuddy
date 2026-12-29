using GarageBuddy.Infrastructure.Files;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Infrastructure;

internal static class CookieServiceCollectionExtensions
{
    /// <summary>The cookie of somebody who has logged in, and the keys that protect it. After AddInfrastructureServices, because Identity sets its own values first.</summary>
    public static IServiceCollection AddLoginCookie(this IServiceCollection services, DataFolder dataFolder)
    {
        // Cookies ignore the port, so two installations on one computer would overwrite each other's. Each has its own name and keys.
        var name = $"GarageBuddy-{dataFolder.InstallationId}";
        var dataProtection = services.AddDataProtection().SetApplicationName(name).PersistKeysToFileSystem(dataFolder.Keys);
        if (OperatingSystem.IsWindows())
        {
            dataProtection.ProtectKeysWithDpapi();
        }

        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme).Configure<IOptions<SiteSettings>>((options, site) =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Home/Error/403";
            options.ExpireTimeSpan = TimeSpan.FromDays(14);
            options.SlidingExpiration = true;

            // Browsers tie a cookie with this prefix to the exact address. It works only over https.
            options.Cookie.Name = site.Value.IsHttps ? $"__Host-{name}" : name;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;

            // Do not renew the cookie here: a response arriving after logout would sign the user in again.
            options.Events.OnValidatePrincipal = async context =>
            {
                await SecurityStampValidator.ValidatePrincipalAsync(context);
                context.ShouldRenew = false;
            };
        });
        return services;
    }

    /// <summary>For all cookies: no script can read them, and on a site with https they travel only over it.</summary>
    public static IServiceCollection AddSecureCookiePolicy(this IServiceCollection services)
    {
        return services.AddCookiePolicy<IOptions<SiteSettings>>((policy, site) =>
        {
            policy.HttpOnly = HttpOnlyPolicy.Always;
            policy.Secure = site.Value.IsHttps ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
        });
    }
}
