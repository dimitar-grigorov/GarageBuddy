using System.Reflection;
using System.Threading.RateLimiting;
using GarageBuddy.Web.Controllers;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.Configuration.KeyPerFile;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web;

/// <summary>What the garage and its setup have in common.</summary>
internal static class WebParts
{
    /// <summary>For pages that check a secret, so that it cannot be guessed by trying.</summary>
    public const string SecretLimit = "secret";

    private const string SecretsFolder = "/run/secrets";

    public static WebApplicationBuilder CreateBuilder(string[] args, bool setup)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ApplicationName = typeof(WebParts).Assembly.GetName().Name,
        });

        var data = new DataFolder(builder.Configuration, builder.Environment);
        AddSettingsFiles(builder.Configuration, data);
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.AddServerHeader = false);

        builder.Services.AddSingleton(data);
        builder.Services.Configure<SiteSettings>(builder.Configuration.GetSection(SiteSettings.Section));
        builder.Services
            .AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()))
            .ConfigureApplicationPartManager(parts =>
            {
                parts.FeatureProviders.Remove(parts.FeatureProviders.OfType<ControllerFeatureProvider>().Single());
                parts.FeatureProviders.Add(new Controllers(setup));
            });

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(SecretLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
        });

        return builder;
    }

    public static void UseWebParts(this WebApplication app)
    {
        var site = app.Services.GetRequiredService<IOptions<SiteSettings>>().Value;
        UseTrustedProxies(app, site);
        app.UseSecurityHeaders(site);
        app.UseCookiePolicy(new CookiePolicyOptions
        {
            HttpOnly = HttpOnlyPolicy.Always,
            Secure = site.IsHttps ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest,
        });

        // Numbers and dates in forms must not depend on the language of the server.
        app.UseRequestLocalization("en-GB");
    }

    // Weaker than the environment and the command line, stronger than the files that come with the program.
    private static void AddSettingsFiles(ConfigurationManager configuration, DataFolder data)
    {
        var environment = configuration.Sources.OfType<EnvironmentVariablesConfigurationSource>().Last(s => string.IsNullOrEmpty(s.Prefix));
        var place = configuration.Sources.IndexOf(environment);

        var files = new ConfigurationBuilder().AddJsonFile(
            new PhysicalFileProvider(Path.GetDirectoryName(data.SettingsFile)!), Path.GetFileName(data.SettingsFile), optional: true, reloadOnChange: false);
        configuration.Sources.Insert(place, files.Sources[0]);

        if (Directory.Exists(SecretsFolder))
        {
            configuration.Sources.Insert(place + 1, new KeyPerFileConfigurationSource { FileProvider = new PhysicalFileProvider(SecretsFolder), Optional = true });
        }
    }

    private static void UseTrustedProxies(WebApplication app, SiteSettings site)
    {
        if (site.TrustedProxies is not { Length: > 0 } proxies)
        {
            return;
        }

        var options = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto };
        foreach (var network in proxies)
        {
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        }

        app.UseForwardedHeaders(options);
    }

    private sealed class Controllers(bool setup) : ControllerFeatureProvider
    {
        protected override bool IsController(TypeInfo type) =>
            base.IsController(type) && (type.AsType() == typeof(SetupController)) == setup;
    }
}
