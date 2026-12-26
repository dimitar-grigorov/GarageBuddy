using System.Net;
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
internal static partial class WebParts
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

            // Started from another folder, for example by a service or a scheduled task, it still finds its own files.
            ContentRootPath = Directory.Exists("wwwroot") ? null : AppContext.BaseDirectory,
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
                Visitor.PlaceOf(context),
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

    /// <summary>
    /// The answer to an unexpected failure. A plain text on purpose: an ordinary page would ask the database who is looking at it,
    /// and the database may be the very thing that has failed.
    /// </summary>
    public static void UsePlainErrorPage(this WebApplication app) => app.UseExceptionHandler(error => error.Run(context =>
    {
        context.Response.ContentType = "text/html; charset=utf-8";
        return context.Response.WriteAsync("""
            <!DOCTYPE html>
            <html lang="en">
            <head><meta name="viewport" content="width=device-width, initial-scale=1"><title>Error - GarageBuddy</title></head>
            <body style="font-family: system-ui, sans-serif; margin: 3rem auto; max-width: 30rem; padding: 0 1rem">
            <h1>Something went wrong</h1><p>It is written in the log of the program. Try again in a minute.</p><p><a href="/">Home</a></p>
            </body>
            </html>
            """);
    }));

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
        if (site.TrustedProxies is { Length: > 0 } proxies)
        {
            var options = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto };
            foreach (var proxy in proxies)
            {
                if (IPAddress.TryParse(proxy, out var address))
                {
                    options.KnownProxies.Add(address);
                }
                else if (System.Net.IPNetwork.TryParse(proxy, out var network))
                {
                    options.KnownIPNetworks.Add(network);
                }
                else
                {
                    throw new InvalidOperationException($"\"{proxy}\" in Site:TrustedProxies is neither an address nor a network such as 172.16.0.0/12.");
                }
            }

            app.UseForwardedHeaders(options);
        }

        var told = false;
        app.Use((context, next) =>
        {
            // The header of a trusted proxy has already been read and renamed.
            var headers = context.Request.Headers;
            if (!told && headers.ContainsKey(ForwardedHeadersDefaults.XForwardedForHeaderName) && !headers.ContainsKey(ForwardedHeadersDefaults.XOriginalForHeaderName))
            {
                told = true;
                LogUnknownProxy(app.Logger, context.Connection.RemoteIpAddress is { IsIPv4MappedToIPv6: true } mapped ? mapped.MapToIPv4() : context.Connection.RemoteIpAddress);
            }

            return next(context);
        });
    }

    [LoggerMessage(LogLevel.Warning, "A proxy at {Address} is in front of the program, but Site:TrustedProxies does not name it. All visitors look like one and share its limits.")]
    private static partial void LogUnknownProxy(ILogger logger, IPAddress? address);

    private sealed class Controllers(bool setup) : ControllerFeatureProvider
    {
        protected override bool IsController(TypeInfo type) =>
            base.IsController(type) && (type.AsType() == typeof(SetupController)) == setup;
    }
}
