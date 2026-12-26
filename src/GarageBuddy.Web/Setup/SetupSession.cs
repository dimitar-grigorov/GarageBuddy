using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Options;

namespace GarageBuddy.Web;

/// <summary>
/// What the setup knows so far. It lives only in memory, so no password is written anywhere before the end.
/// </summary>
public sealed class SetupSession(IOptions<SetupSettings> settings)
{
    private const string CookieName = "GarageBuddy.Setup";
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly string ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public string Code { get; } = settings.Value.Code.Clean() ?? RandomNumberGenerator.GetString(Alphabet, 12);

    /// <summary>The database entered in the browser. Null while it is not entered or when it was given from outside.</summary>
    public DatabaseSettings? Database { get; set; }

    public bool IsCompleted { get; set; }

    public SemaphoreSlim OneAtATime { get; } = new(1);

    /// <summary>Only someone who can read the log of the server may go on.</summary>
    public bool Open(string? code, HttpContext context)
    {
        if (!AreEqual(Plain(code), Plain(Code)))
        {
            return false;
        }

        context.Response.Cookies.Append(CookieName, ticket, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Strict,
            Secure = context.Request.IsHttps,
            IsEssential = true,
        });
        return true;
    }

    public bool IsOpenFor(HttpContext context) => AreEqual(context.Request.Cookies[CookieName], ticket);

    private static string Plain(string? code) => (code ?? string.Empty).Replace("-", string.Empty, StringComparison.Ordinal).Trim().ToUpperInvariant();

    private static bool AreEqual(string? first, string second) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(first ?? string.Empty), Encoding.UTF8.GetBytes(second));
}
