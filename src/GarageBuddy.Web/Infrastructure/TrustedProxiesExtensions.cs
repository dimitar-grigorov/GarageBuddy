using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Infrastructure;

/// <summary>Behind a reverse proxy, takes the visitor's address and https from its headers, but only from a proxy named in the settings.</summary>
internal static partial class TrustedProxiesExtensions
{
    public static bool IsValid(string proxy) => IPAddress.TryParse(proxy, out _) || System.Net.IPNetwork.TryParse(proxy, out _);

    public static WebApplication UseTrustedProxies(this WebApplication app)
    {
        if (app.Services.GetRequiredService<IOptions<SiteSettings>>().Value.TrustedProxies is { Length: > 0 } proxies)
        {
            app.UseForwardedHeaders(CreateOptions(proxies));
        }

        var warned = false;
        app.Use((context, next) =>
        {
            // For a trusted proxy the middleware above has already moved X-Forwarded-For to X-Original-For.
            var headers = context.Request.Headers;
            var isUnknownProxy = headers.ContainsKey(ForwardedHeadersDefaults.XForwardedForHeaderName) && !headers.ContainsKey(ForwardedHeadersDefaults.XOriginalForHeaderName);
            if (isUnknownProxy && !warned)
            {
                warned = true;
                var address = context.Connection.RemoteIpAddress;
                LogUnknownProxy(app.Logger, address is { IsIPv4MappedToIPv6: true } ? address.MapToIPv4() : address);
            }

            return next(context);
        });
        return app;
    }

    private static ForwardedHeadersOptions CreateOptions(string[] proxies)
    {
        var options = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto };
        foreach (var proxy in proxies)
        {
            if (IPAddress.TryParse(proxy, out var address))
            {
                options.KnownProxies.Add(address);
            }
            else
            {
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(proxy));
            }
        }

        return options;
    }

    [LoggerMessage(LogLevel.Warning, "A proxy at {Address} is in front of the program, but Site:TrustedProxies does not name it. All visitors look like one and share its limits.")]
    private static partial void LogUnknownProxy(ILogger logger, IPAddress? address);
}
