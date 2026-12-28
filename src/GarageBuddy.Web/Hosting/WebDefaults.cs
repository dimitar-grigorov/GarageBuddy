using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Threading.RateLimiting;
using GarageBuddy.Web.Setup;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Hosting;

/// <summary>What the garage and its setup have in common: settings, pages, limits and rules for the browser.</summary>
internal static class WebDefaults
{
    /// <summary>The limit for pages that check a secret, so that it cannot be guessed by trying.</summary>
    public const string SecretLimit = "secret";

    /// <summary>Null means the current folder, but a service or a scheduled task starts the program from another one.</summary>
    public static string? ContentRoot => Directory.Exists("wwwroot") ? null : AppContext.BaseDirectory;

    /// <param name="args">The command line of the program.</param>
    /// <param name="setup">Only the setup pages, or everything without them.</param>
    /// <param name="data">The folder with the settings, already read.</param>
    public static WebApplicationBuilder CreateBuilder(string[] args, bool setup, out DataFolder data)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ApplicationName = typeof(WebDefaults).Assembly.GetName().Name,
            ContentRootPath = ContentRoot,
        });

        data = builder.AddGarageSettings(args);
        builder.Services.AddOptions<SetupSettings>().BindConfiguration(SetupSettings.Section).ValidateOnStart();
        builder.Services.AddOptions<SiteSettings>()
            .BindConfiguration(SiteSettings.Section)
            .Validate(site => new RegularExpressionAttribute(SiteSettings.UrlRule).IsValid(site.PublicUrl.TrimToNull()), $"Site__PublicUrl is not a whole address. {SiteSettings.UrlExample}")
            .Validate(site => site.TrustedProxies?.All(TrustedProxies.IsValid) != false, "Site__TrustedProxies__0 and the next ones can be addresses such as 172.18.0.2 or networks such as 172.16.0.0/12.")

            // Without a number at the end it would be passed over in silence.
            .Validate<IConfiguration>((_, configuration) => configuration["Site:TrustedProxies"].TrimToNull() is null, "Write the proxy in Site__TrustedProxies__0, and a second one in Site__TrustedProxies__1.")
            .ValidateOnStart();

        // Nobody needs to know which server answers.
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.AddServerHeader = false);

        // Every form is refused without the hidden token of the page it came from.
        builder.Services
            .AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()))
            .ConfigureApplicationPartManager(parts =>
            {
                // The garage does not even know the setup pages, and the setup knows no others.
                parts.FeatureProviders.Remove(parts.FeatureProviders.OfType<ControllerFeatureProvider>().Single());
                parts.FeatureProviders.Add(new Controllers(setup));
            });

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(SecretLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                ClientNetwork.GetKey(context),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
        });

        return builder;
    }

    public static void UseWebDefaults(this WebApplication app)
    {
        var site = app.Services.GetRequiredService<IOptions<SiteSettings>>().Value;
        app.UseTrustedProxies(site);
        app.UseSecurityHeaders(site);
        app.UseCookiePolicy(new CookiePolicyOptions
        {
            HttpOnly = HttpOnlyPolicy.Always,
            Secure = site.IsHttps ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest,
        });

        // Numbers and dates in forms must not depend on the language of the server.
        app.UseRequestLocalization("en-GB");
    }

    /// <summary>The program answers at "live" as long as it runs, and at "ready" only when it can also do its work.</summary>
    public static void MapHealth(this WebApplication app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).ShortCircuit();
        app.MapHealthChecks("/health/ready").ShortCircuit();
    }

    /// <summary>For an unexpected failure. Not an ordinary page, because that asks the database, which may be what has failed.</summary>
    public static void UsePlainErrorPage(this WebApplication app)
    {
        app.UseExceptionHandler(error => error.Run(context =>
        {
            context.Response.ContentType = "text/html; charset=utf-8";
            return context.Response.WriteAsync("""
                <!DOCTYPE html>
                <html lang="en">
                <head><meta name="viewport" content="width=device-width, initial-scale=1"><meta name="color-scheme" content="light dark"><title>Error - GarageBuddy</title></head>
                <body style="font-family: system-ui, sans-serif; margin: 3rem auto; max-width: 30rem; padding: 0 1rem">
                <h1>Something went wrong</h1><p>It is written in the log of the program. Try again in a minute.</p><p><a href="/">Home</a></p>
                </body>
                </html>
                """);
        }));
    }

    private sealed class Controllers(bool setup) : ControllerFeatureProvider
    {
        protected override bool IsController(TypeInfo type)
        {
            var isSetup = type.AsType() == typeof(SetupController);
            return base.IsController(type) && isSetup == setup;
        }
    }
}
