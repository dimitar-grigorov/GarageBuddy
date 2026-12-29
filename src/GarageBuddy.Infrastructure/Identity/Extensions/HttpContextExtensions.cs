using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Http;

namespace GarageBuddy.Infrastructure.Identity.Extensions;

public static class HttpContextExtensions
{
    /// <summary>Identifies the client by address. For IPv6 only the /64 network, because one home owns all of it.</summary>
    public static string GetClientNetwork(this HttpContext context)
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
