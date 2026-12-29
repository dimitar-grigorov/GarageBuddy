using System.Net;
using AngleSharp;
using AngleSharp.Html.Dom;

namespace GarageBuddy.IntegrationTests.Support;

/// <summary>What the application answered to a browser.</summary>
public sealed class PageResponse
{
    private readonly HttpResponseMessage _response;

    private PageResponse(HttpResponseMessage response, string html, IHtmlDocument document)
    {
        _response = response;
        Html = html;
        Document = document;
    }

    public HttpStatusCode Status => _response.StatusCode;

    /// <summary>Where the browser is sent next, or null when it stays.</summary>
    public string? Location => _response.Headers.Location?.ToString();

    public string Html { get; }

    public IHtmlDocument Document { get; }

    /// <summary>What a person reads: without tags and with the real characters.</summary>
    public string Text => Document.Body!.TextContent;

    /// <summary>What the browser is told to keep, with the conditions for it.</summary>
    public IReadOnlyList<string> SetCookies => _response.Headers.TryGetValues("Set-Cookie", out var cookies) ? [.. cookies] : [];

    public static async Task<PageResponse> ReadAsync(HttpResponseMessage response)
    {
        var html = await response.Content.ReadAsStringAsync();

        // With the address of the page, because a form without one of its own goes back there.
        var document = await BrowsingContext.New().OpenAsync(page => page.Content(html).Address(response.RequestMessage!.RequestUri!.AbsoluteUri));
        return new PageResponse(response, html, (IHtmlDocument)document);
    }

    public string? GetHeader(string name)
    {
        return _response.Headers.TryGetValues(name, out var values) || _response.Content.Headers.TryGetValues(name, out values)
            ? string.Join(", ", values)
            : null;
    }
}
