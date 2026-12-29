using GarageBuddy.Infrastructure.Data;
using GarageBuddy.Infrastructure.Files;
using GarageBuddy.Web.Infrastructure;
using GarageBuddy.Web.Services;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace GarageBuddy.Web;

internal static class DependencyInjection
{
    /// <summary>What only the site needs: its settings, cookies, pages and limits. After AddInfrastructureServices, whose cookie it configures.</summary>
    public static void AddWebServices(this IHostApplicationBuilder builder, DataFolder dataFolder)
    {
        builder.Services.Configure<KestrelServerOptions>(kestrel => kestrel.AddServerHeader = false);

        builder.AddSiteSettings();
        builder.Services.AddLoginCookie(dataFolder);
        builder.Services.AddSecureCookiePolicy();
        builder.Services.AddRateLimiter(options => options.AddCredentialsPolicy());
        builder.Services.AddHealthChecks().AddDbContextCheck<GarageDbContext>();
        builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

        // Every page is closed unless it says otherwise.
        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton<PasswordResetLinkGenerator>();
        builder.Services.AddSingleton<PasswordResetMailer>();
        builder.Services.AddSingleton<PasswordResetWorker>();
        builder.Services.AddHostedService(provider => provider.GetRequiredService<PasswordResetWorker>());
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
}
