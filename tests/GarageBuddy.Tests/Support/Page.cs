using System.Net;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

namespace GarageBuddy.Tests.Support;

/// <summary>What the site answered.</summary>
internal sealed class Page(HttpResponseMessage response, string html)
{
    public HttpStatusCode Status => response.StatusCode;

    /// <summary>Where the browser is sent next, or null when it stays.</summary>
    public string? Location => response.Headers.Location?.ToString();

    public string Html => html;

    public IHtmlDocument Document { get; } = new HtmlParser().ParseDocument(html);

    /// <summary>What a person reads: without tags and with the real signs.</summary>
    public string Text => Document.Body!.TextContent;

    /// <summary>What the browser is told to keep, with the conditions for it.</summary>
    public IReadOnlyList<string> Cookies => response.Headers.TryGetValues("Set-Cookie", out var cookies) ? [.. cookies] : [];

    public string? Header(string name) =>
        response.Headers.TryGetValues(name, out var values) || response.Content.Headers.TryGetValues(name, out values) ? string.Join(", ", values) : null;
}
