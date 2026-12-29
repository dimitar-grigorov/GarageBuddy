using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Web.Infrastructure;

/// <summary>How the site is reached from outside.</summary>
public sealed class SiteSettings
{
    public const string SectionName = "Site";

    /// <summary>For PublicUrl. The attribute [Url] is not used, because its check in the browser refuses http://localhost.</summary>
    public const string UrlPattern = @"https?://[^\s/?#]+/?";
    public const string UrlErrorMessage = "Write an address such as http://localhost:8080 or https://garage.example.com.";

    /// <summary>The address people type. Links in mails use it and never the request, which can claim any address.</summary>
    [RegularExpression(UrlPattern, ErrorMessage = $"Site__PublicUrl is not a whole address. {UrlErrorMessage}")]
    public string? PublicUrl { get; set => field = value.TrimToNull(); }

    /// <summary>The reverse proxies in front of the program: addresses or networks such as 172.16.0.0/12.</summary>
    public string[]? TrustedProxies { get; set; }

    internal bool IsHttps => PublicUrl?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) == true;

    internal bool IsLocal => Uri.TryCreate(PublicUrl, UriKind.Absolute, out var address) && address.IsLoopback;
}
