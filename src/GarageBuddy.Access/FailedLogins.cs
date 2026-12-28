using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;

namespace GarageBuddy.Access;

/// <summary>Stops whoever keeps trying passwords for an account from one place. Its owner can still log in from elsewhere.</summary>
public sealed class FailedLogins(IMemoryCache cache, IHttpContextAccessor accessor)
{
    public bool IsBlocked(string email) => cache.TryGetValue<Counter>(GetCacheKey(email), out var counter) && counter!.Value >= AccessLimits.MaxFailuresPerClient;

    public void Add(string email)
    {
        var counter = cache.GetOrCreate(GetCacheKey(email), entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(AccessLimits.LockoutMinutes);
            return new Counter();
        });
        Interlocked.Increment(ref counter!.Value);
    }

    public void Reset(string email) => cache.Remove(GetCacheKey(email));

    private (Type Owner, string Email, string Place) GetCacheKey(string email) =>
        (typeof(FailedLogins), email.Normalize().ToUpperInvariant(), ClientNetwork.GetKey(accessor.HttpContext));

    private sealed class Counter
    {
        public int Value;
    }
}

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
