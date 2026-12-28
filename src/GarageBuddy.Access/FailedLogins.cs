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
