using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;

namespace GarageBuddy.Access;

/// <summary>Stops whoever keeps trying passwords for an account from one place. Its owner can still log in from elsewhere.</summary>
public sealed class WrongPasswords(IMemoryCache cache, IHttpContextAccessor accessor)
{
    public bool AreTooMany(string email) => cache.TryGetValue<Counter>(Key(email), out var counter) && counter!.Value >= AccessLimits.TriesFromOnePlace;

    public void Add(string email)
    {
        var counter = cache.GetOrCreate(Key(email), entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(AccessLimits.WaitMinutes);
            return new Counter();
        });
        Interlocked.Increment(ref counter!.Value);
    }

    public void Forget(string email) => cache.Remove(Key(email));

    private (Type Owner, string Email, string Place) Key(string email) =>
        (typeof(WrongPasswords), email.Normalize().ToUpperInvariant(), Visitor.PlaceOf(accessor.HttpContext));

    private sealed class Counter
    {
        public int Value;
    }
}

public static class Visitor
{
    /// <summary>Where a request comes from. A home has countless IPv6 addresses, so only its network counts.</summary>
    public static string PlaceOf(HttpContext? context)
    {
        var address = context?.Connection.RemoteIpAddress ?? IPAddress.None;
        return address.IsIPv4MappedToIPv6 ? address.MapToIPv4().ToString()
            : address.GetAddressBytes() is { Length: 16 } bytes ? Convert.ToHexString(bytes, 0, 8)
            : address.ToString();
    }
}
