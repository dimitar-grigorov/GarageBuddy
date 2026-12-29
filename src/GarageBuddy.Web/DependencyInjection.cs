using GarageBuddy.Infrastructure.Data;
using GarageBuddy.Infrastructure.Files;
using GarageBuddy.Web.Infrastructure;
using GarageBuddy.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web;

internal static class DependencyInjection
{
    /// <summary>What only the site needs. After AddInfrastructureServices, because Identity sets its own values for the login cookie first.</summary>
    public static void AddWebServices(this IHostApplicationBuilder builder, DataFolder dataFolder)
    {
        builder.AddSiteSettings();
        builder.AddDataProtectionKeys(dataFolder);
        builder.AddLoginCookie();
        builder.AddSecureCookiePolicy();
        builder.AddPasswordReset();

        builder.Services.Configure<KestrelServerOptions>(kestrel => kestrel.AddServerHeader = false);
        builder.Services.AddRateLimiter(options => options.AddCredentialsPolicy());
        builder.Services.AddHealthChecks().AddDbContextCheck<GarageDbContext>();
        builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

        // Every page is closed unless it says otherwise.
        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
    }

    /// <summary>For the site and for the setup.</summary>
    public static void AddSiteSettings(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<SiteSettings>()
            .BindConfiguration(SiteSettings.SectionName)
            .ValidateDataAnnotations()
            .Validate(site => site.TrustedProxies?.All(TrustedProxiesExtensions.IsValid) != false, "Site__TrustedProxies__0 and the next ones can be addresses such as 172.18.0.2 or networks such as 172.16.0.0/12.")

            // Without a number at the end the binder ignores the value and says nothing.
            .Validate<IConfiguration>((_, configuration) => configuration["Site:TrustedProxies"].TrimToNull() is null, "Write the proxy in Site__TrustedProxies__0, and a second one in Site__TrustedProxies__1.")
            .ValidateOnStart();
    }

    /// <summary>For the site and for the setup. No script can read the cookies, and on a site with https they travel only over it.</summary>
    public static void AddSecureCookiePolicy(this IHostApplicationBuilder builder)
    {
        builder.Services.AddCookiePolicy<IOptions<SiteSettings>>((options, site) =>
        {
            options.HttpOnly = HttpOnlyPolicy.Always;
            options.Secure = site.Value.IsHttps ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
        });
    }

    /// <summary>The keys that protect the cookies and the links for a new password. They stay in the data folder, so a restart logs nobody out.</summary>
    private static void AddDataProtectionKeys(this IHostApplicationBuilder builder, DataFolder dataFolder)
    {
        // With another name everybody would be logged out.
        var dataProtection = builder.Services.AddDataProtection()
            .SetApplicationName($"GarageBuddy-{dataFolder.InstallationId}")
            .PersistKeysToFileSystem(dataFolder.Keys);
        if (OperatingSystem.IsWindows())
        {
            dataProtection.ProtectKeysWithDpapi();
        }
    }

    private static void AddLoginCookie(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme).Configure<IOptions<SiteSettings>, DataFolder>((options, site, dataFolder) =>
        {
            options.AccessDeniedPath = "/Home/Error/403";

            // Cookies ignore the port, so two installations on one computer would overwrite each other's.
            var name = $"GarageBuddy-{dataFolder.InstallationId}";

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
    }

    private static void AddPasswordReset(this IHostApplicationBuilder builder)
    {
        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton<PasswordResetLinkGenerator>();
        builder.Services.AddSingleton<PasswordResetMailer>();
        builder.Services.AddSingleton<PasswordResetWorker>();
        builder.Services.AddHostedService(provider => provider.GetRequiredService<PasswordResetWorker>());
    }
}
