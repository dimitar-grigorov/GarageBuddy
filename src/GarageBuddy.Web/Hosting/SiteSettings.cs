using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Web.Hosting;

/// <summary>How the site is reached from outside.</summary>
public sealed class SiteSettings
{
    public const string Section = "Site";

    /// <summary>What an address of the site looks like. The ready-made rule for addresses refuses http://localhost in the browser.</summary>
    public const string UrlRule = @"https?://[^\s/?#]+/?";
    public const string UrlExample = "Write an address such as http://localhost:8080 or https://garage.example.com.";

    /// <summary>The address people type. Links in mails use it and never the request, which can claim any address.</summary>
    public string? PublicUrl { get; set; }

    /// <summary>The reverse proxies in front of the program: addresses or networks such as 172.16.0.0/12.</summary>
    public string[]? TrustedProxies { get; set; }

    internal bool IsHttps => PublicUrl?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) == true;

    internal bool IsLocal => Uri.TryCreate(PublicUrl, UriKind.Absolute, out var address) && address.IsLoopback;

    /// <summary>The form of the setup asks for the same, but this may come from a file or a variable.</summary>
    internal void Check()
    {
        if (PublicUrl.TrimToNull() is { } url && !new RegularExpressionAttribute(UrlRule).IsValid(url))
        {
            throw SettingsCheck.Wrong($"{Section}:{nameof(PublicUrl)}", url, UrlExample);
        }
    }
}
