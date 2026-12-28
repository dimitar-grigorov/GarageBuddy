using System.Net;
using Microsoft.AspNetCore.Http;

namespace GarageBuddy.Access;

public static class ClientNetwork
{
    /// <summary>Where a request comes from. A home has countless IPv6 addresses, so only its network counts.</summary>
    public static string GetKey(HttpContext? context)
    {
        var address = context?.Connection.RemoteIpAddress ?? IPAddress.None;
        return address.IsIPv4MappedToIPv6 ? address.MapToIPv4().ToString()
            : address.GetAddressBytes() is { Length: 16 } bytes ? Convert.ToHexString(bytes, 0, 8)
            : address.ToString();
    }
}
