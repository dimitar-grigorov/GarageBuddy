namespace GarageBuddy.Web;

public sealed class SiteSettings
{
    public const string Section = "Site";

    /// <summary>
    /// The address people type to open the site. Links in mails are made from it and never from the request,
    /// because a request can claim any address.
    /// </summary>
    public string? PublicUrl { get; set; }

    /// <summary>Addresses or networks of the reverse proxies in front of the program, for example 172.16.0.0/12. Empty when there is none.</summary>
    public string[]? TrustedProxies { get; set; }

    internal bool IsHttps => PublicUrl?.StartsWith("https://", StringComparison.OrdinalIgnoreCase) == true;

    internal bool IsLocal => Uri.TryCreate(PublicUrl, UriKind.Absolute, out var address) && address.IsLoopback;
}
