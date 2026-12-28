using System.Security.Cryptography;
using System.Text;
using GarageBuddy.Infrastructure.Database;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Setup;

/// <summary>What the setup knows so far. Only in memory, so no password is written before the end.</summary>
public sealed class SetupSession(IOptions<SetupSettings> settings)
{
    public const int CodeLength = 12;

    private const string CookieName = "GarageBuddy.Setup";
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly string _ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public string Code { get; } = Normalize(settings.Value.Code) is { Length: >= CodeLength } given ? given : RandomNumberGenerator.GetString(Alphabet, CodeLength);

    public bool GivenCodeIsWeak { get; } = settings.Value.Code.TrimToNull() is not null && Normalize(settings.Value.Code).Length < CodeLength;

    /// <summary>The database entered in the browser. Null before that, or when it was given from outside.</summary>
    public DatabaseSettings? Database { get; set; }

    /// <summary>Where the ready garage will be. Known only when the setup is completed.</summary>
    public string? GarageUrl { get; set; }

    public bool IsCompleted => GarageUrl is not null;

    public SemaphoreSlim OneAtATime { get; } = new(1);

    /// <summary>Only someone who can read the log of the server may go on.</summary>
    public bool TryOpen(string? code, HttpContext context)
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

    public bool IsOpenFor(HttpContext context) => AreEqual(context.Request.Cookies[CookieName], _ticket);

    private static string Normalize(string? code) => string.Concat((code ?? string.Empty).Where(char.IsLetterOrDigit)).ToUpperInvariant();

    private static bool AreEqual(string? first, string second) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(first ?? string.Empty), Encoding.UTF8.GetBytes(second));
}
