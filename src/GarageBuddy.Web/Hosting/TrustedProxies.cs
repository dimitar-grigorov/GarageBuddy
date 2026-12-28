using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace GarageBuddy.Web.Hosting;

/// <summary>Behind a reverse proxy, takes the visitor's address and https from its headers, but only from a proxy named in the settings.</summary>
internal static partial class TrustedProxies
{
    public static void UseTrustedProxies(this WebApplication app, SiteSettings site)
    {
        if (site.TrustedProxies is { Length: > 0 } proxies)
        {
            app.UseForwardedHeaders(Read(proxies));
        }

        var told = false;
        app.Use((context, next) =>
        {
            // The header of a trusted proxy has already been read and renamed.
            var headers = context.Request.Headers;
            if (!told && headers.ContainsKey(ForwardedHeadersDefaults.XForwardedForHeaderName) && !headers.ContainsKey(ForwardedHeadersDefaults.XOriginalForHeaderName))
            {
                told = true;
                var address = context.Connection.RemoteIpAddress;
                LogUnknownProxy(app.Logger, address is { IsIPv4MappedToIPv6: true } ? address.MapToIPv4() : address);
            }

            return next(context);
        });
    }

    private static ForwardedHeadersOptions Read(string[] proxies)
    {
        var options = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto };
        foreach (var (i, proxy) in proxies.Index())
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
                throw SettingsCheck.Wrong($"Site:TrustedProxies:{i}", proxy, "Write an address such as 172.18.0.2 or a network such as 172.16.0.0/12.");
            }
        }

        return options;
    }

    [LoggerMessage(LogLevel.Warning, "A proxy at {Address} is in front of the program, but Site:TrustedProxies does not name it. All visitors look like one and share its limits.")]
    private static partial void LogUnknownProxy(ILogger logger, IPAddress? address);
}
