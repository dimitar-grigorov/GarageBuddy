using System.Net;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;

namespace GarageBuddy.Access;

/// <summary>
/// Counts the wrong passwords for one account from one place. A stranger who keeps trying is stopped there,
/// while the owner of the account can still log in from everywhere else.
/// </summary>
public sealed class WrongPasswords(IMemoryCache cache, IHttpContextAccessor accessor)
{
    private const int Allowed = 5;

    private static readonly TimeSpan Rest = TimeSpan.FromMinutes(10);

    public bool AreTooMany(string email) => cache.TryGetValue<Counter>(Key(email), out var counter) && counter!.Value >= Allowed;

    public void Add(string email)
    {
        var counter = cache.GetOrCreate(Key(email), entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = Rest;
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
    /// <summary>
    /// Where a request comes from. With IPv6 a single home has more addresses than anyone could count, so only the part that names the network is used.
    /// </summary>
    public static string PlaceOf(HttpContext? context)
    {
        var address = context?.Connection.RemoteIpAddress ?? IPAddress.None;
        return address.IsIPv4MappedToIPv6 ? address.MapToIPv4().ToString()
            : address.GetAddressBytes() is { Length: 16 } bytes ? Convert.ToHexString(bytes, 0, 8)
            : address.ToString();
    }
}
