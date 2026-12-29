using System.Threading.RateLimiting;
using GarageBuddy.Infrastructure.Identity.Extensions;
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
            context.GetClientNetwork(),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
    }
}
