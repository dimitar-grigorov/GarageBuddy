using System.Net;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.TestHost;

namespace GarageBuddy.Tests;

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
    public IReadOnlyList<string> Cookies => response.Headers.TryGetValues("Set-Cookie", out var _cookies) ? [.. _cookies] : [];

    public string? Header(string name) =>
        response.Headers.TryGetValues(name, out var values) || response.Content.Headers.TryGetValues(name, out values) ? string.Join(", ", values) : null;
}

/// <summary>Does what a browser does: keeps cookies, sends whole forms and has its own address.</summary>
internal sealed class Browser : IDisposable
{
    private static int _number;

    private readonly CookieContainer _cookies = new();
    private readonly HttpClient _client;

    public Browser(TestServer server, string site = "http://localhost/")
    {
        var mine = IPAddress.Parse($"10.0.0.{Interlocked.Increment(ref _number) % 250}");
        _client = new HttpClient(new Cookies(_cookies, server.CreateHandler(context => context.Connection.RemoteIpAddress = mine))) { BaseAddress = new Uri(site) };
    }

    public IEnumerable<Cookie> Kept => _cookies.GetAllCookies();

    /// <summary>What a proxy adds: the address of the one it speaks for.</summary>
    public void SpeakFor(string visitor)
    {
        _client.DefaultRequestHeaders.Remove("X-Forwarded-For");
        _client.DefaultRequestHeaders.Add("X-Forwarded-For", visitor);
    }

    public async Task<Page> SendAsync(HttpRequestMessage request)
    {
        var response = await _client.SendAsync(request);
        return new Page(response, await response.Content.ReadAsStringAsync());
    }

    public Task<Page> GetAsync(string path) => SendAsync(new HttpRequestMessage(HttpMethod.Get, path));

    public Task<Page> PostAsync(string path, IEnumerable<KeyValuePair<string, string?>> values) =>
        SendAsync(new HttpRequestMessage(HttpMethod.Post, path) { Content = new FormUrlEncodedContent(values!) });

    /// <summary>Opens the page, changes the given fields and sends the whole form, with the hidden fields and the ones left as they were.</summary>
    /// <param name="path">Where the form goes.</param>
    /// <param name="changes">The fields and their new values, for example new { Name = "Ivan" }.</param>
    /// <param name="from">The page with the form, when it is another one.</param>
    public async Task<Page> SubmitAsync(string path, object changes, string? from = null)
    {
        from ??= path;
        var page = await GetAsync(from);

        // A form without an address of its own goes back to its page. Any other one has to lead where the test sends it.
        var form = page.Document.Forms.FirstOrDefault(f => (f.GetAttribute("action") ?? from).Split('?')[0] == path.Split('?')[0]);
        Assert.That(form, Is.Not.Null, $"There is no form to {path} on {from}.");

        var changed = changes.GetType().GetProperties().ToDictionary(p => p.Name, p => p.GetValue(changes)?.ToString());
        return await PostAsync(path, Filled(form!).Where(field => !changed.ContainsKey(field.Key)).Concat(changed));
    }

    public Task<Page> LogInAsync(string email, string password, string? returnUrl = null)
    {
        return SubmitAsync(
            "/Account/Login" + (returnUrl is null ? string.Empty : $"?returnUrl={Uri.EscapeDataString(returnUrl)}"), new { Email = email, Password = password });
    }

    public void Dispose() => _client.Dispose();

    private static IEnumerable<KeyValuePair<string, string?>> Filled(IHtmlFormElement form)
    {
        return form.Elements
            .Select(element => element switch
            {
                IHtmlInputElement { Type: "checkbox", IsChecked: false } => default,
                IHtmlInputElement input => KeyValuePair.Create(input.Name, (string?)input.Value),
                IHtmlSelectElement select => KeyValuePair.Create(select.Name, select.Value),
                IHtmlTextAreaElement area => KeyValuePair.Create(area.Name, (string?)area.Value),
                _ => default,
            })
            .Where(field => field.Key is not null)!;
    }

    private sealed class Cookies(CookieContainer _cookies, HttpMessageHandler server) : DelegatingHandler(server)
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (_cookies.GetCookieHeader(request.RequestUri!) is { Length: > 0 } header)
            {
                request.Headers.Add("Cookie", header);
            }

            var response = await base.SendAsync(request, cancellationToken);
            foreach (var cookie in response.Headers.TryGetValues("Set-Cookie", out var set) ? set : [])
            {
                _cookies.SetCookies(request.RequestUri!, cookie);
            }

            return response;
        }
    }
}
