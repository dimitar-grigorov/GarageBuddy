using System.Security.Cryptography;
using System.Text;
using GarageBuddy.Infrastructure.Data.Connection;

namespace GarageBuddy.Web.Areas.Setup.Services;

/// <summary>What the setup knows so far. Only in memory: the last step writes the chosen database to settings.json, just before it creates anything.</summary>
public sealed class SetupState
{
    private const int CodeLength = 12;
    private const string CookieName = "GarageBuddy.Setup";
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly string _ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    /// <summary>A new one with every start, written in the log.</summary>
    public string Code { get; } = RandomNumberGenerator.GetString(Alphabet, CodeLength);

    /// <summary>The database entered in the browser. Null before that, and when it is in the settings.</summary>
    public DatabaseSettings? EnteredDatabase { get; set; }

    /// <summary>The address of the ready site. Null until the setup is completed.</summary>
    public string? SiteUrl { get; set; }

    public bool IsCompleted => SiteUrl is not null;

    /// <summary>Makes a second click wait for the first one.</summary>
    public SemaphoreSlim CreationLock { get; } = new(1);

    /// <summary>Only for somebody who can read the log of the server, because the code is there.</summary>
    public bool TryUnlock(string? code, HttpContext context)
    {
        if (!AreEqual(Normalize(code), Code))
        {
            return false;
        }

        context.Response.Cookies.Append(CookieName, _ticket, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Secure = context.Request.IsHttps,
            IsEssential = true,
        });
        return true;
    }

    public bool IsUnlockedFor(HttpContext context) => AreEqual(context.Request.Cookies[CookieName], _ticket);

    private static string Normalize(string? code) => string.Concat((code ?? string.Empty).Where(char.IsLetterOrDigit)).ToUpperInvariant();

    private static bool AreEqual(string? first, string second) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(first ?? string.Empty), Encoding.UTF8.GetBytes(second));
}
