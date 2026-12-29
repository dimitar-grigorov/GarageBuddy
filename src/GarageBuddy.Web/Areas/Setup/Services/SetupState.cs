using System.Security.Cryptography;
using System.Text;
using GarageBuddy.Infrastructure.Data.Connection;
using GarageBuddy.Infrastructure.Setup;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Areas.Setup.Services;

/// <summary>What the setup knows so far. Only in memory, so no password is written before the end.</summary>
public sealed class SetupState
{
    public const int CodeLength = 12;

    private const string CookieName = "GarageBuddy.Setup";
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly string _ticket = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public SetupState(IOptions<SetupSettings> settings)
    {
        var configuredCode = Normalize(settings.Value.Code);
        var isLongEnough = configuredCode.Length >= CodeLength;
        Code = isLongEnough ? configuredCode : RandomNumberGenerator.GetString(Alphabet, CodeLength);
        IsConfiguredCodeWeak = settings.Value.Code.TrimToNull() is not null && !isLongEnough;
    }

    public string Code { get; }

    public bool IsConfiguredCodeWeak { get; }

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
