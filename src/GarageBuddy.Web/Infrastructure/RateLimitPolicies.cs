using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace GarageBuddy.Web.Infrastructure;

/// <summary>How often one visitor may ask.</summary>
internal static class RateLimitPolicies
{
    /// <summary>For the pages that check a password or a code, so that it cannot be guessed by trying.</summary>
    public const string Credentials = "credentials";

    public static void AddCredentialsPolicy(this RateLimiterOptions options)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(Credentials, context => RateLimitPartition.GetFixedWindowLimiter(
            GetClientNetwork(context),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    }

    /// <summary>Identifies the visitor by address. For IPv6 only the /64 network, because one home owns all of it.</summary>
    internal static string GetClientNetwork(HttpContext context)
    {
        var address = context.Connection.RemoteIpAddress ?? IPAddress.None;
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes(), 0, 8)
            : address.ToString();
    }
}
