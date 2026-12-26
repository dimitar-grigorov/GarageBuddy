using System.Net;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.TestHost;

namespace GarageBuddy.Tests;

internal sealed record Page(HttpStatusCode Status, string Html, string? Location, HttpResponseMessage Response)
{
    public string? Header(string name) =>
        Response.Headers.TryGetValues(name, out var values) || Response.Content.Headers.TryGetValues(name, out values) ? string.Join(", ", values) : null;
}

/// <summary>Does what a browser does: keeps cookies and sends back the hidden token of a form. Every one comes from its own address.</summary>
internal sealed partial class Browser : IDisposable
{
    private static int number;

    private readonly CookieContainer cookies = new();
    private readonly HttpClient client;

    public Browser(TestServer server, string site = "http://localhost/")
    {
        var mine = IPAddress.Parse($"10.0.0.{Interlocked.Increment(ref number) % 250}");
        client = new HttpClient(new Cookies(cookies, server.CreateHandler(context => context.Connection.RemoteIpAddress = mine))) { BaseAddress = new Uri(site) };
    }

    public IEnumerable<Cookie> Kept => cookies.GetAllCookies();

    /// <summary>What a proxy adds: the address of the one it speaks for.</summary>
    public void SpeakFor(string visitor)
    {
        client.DefaultRequestHeaders.Remove("X-Forwarded-For");
        client.DefaultRequestHeaders.Add("X-Forwarded-For", visitor);
    }

    public Task<Page> GetAsync(string path) => SendAsync(new HttpRequestMessage(HttpMethod.Get, path));

    /// <summary>Opens the page, fills in the given fields and sends the form.</summary>
    public async Task<Page> SubmitAsync(string path, object fields, string? from = null)
    {
        var token = Token().Match((await GetAsync(from ?? path)).Html);
        Assert.That(token.Success, Is.True, $"There is no form on {from ?? path}.");

        var values = fields.GetType().GetProperties().Select(p => KeyValuePair.Create(p.Name, p.GetValue(fields)?.ToString()))
            .Append(new("__RequestVerificationToken", token.Groups[1].Value));
        return await PostAsync(path, values);
    }

    public Task<Page> PostAsync(string path, IEnumerable<KeyValuePair<string, string?>> values) =>
        SendAsync(new HttpRequestMessage(HttpMethod.Post, path) { Content = new FormUrlEncodedContent(values!) });

    public Task<Page> LogInAsync(string email, string password, string? returnUrl = null) => SubmitAsync(
        "/Account/Login" + (returnUrl is null ? string.Empty : $"?returnUrl={Uri.EscapeDataString(returnUrl)}"), new { Email = email, Password = password });

    public void Dispose() => client.Dispose();

    private async Task<Page> SendAsync(HttpRequestMessage request)
    {
        var response = await client.SendAsync(request);
        return new Page(response.StatusCode, await response.Content.ReadAsStringAsync(), response.Headers.Location?.ToString(), response);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex Token();

    private sealed class Cookies(CookieContainer cookies, HttpMessageHandler server) : DelegatingHandler(server)
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (cookies.GetCookieHeader(request.RequestUri!) is { Length: > 0 } header)
            {
                request.Headers.Add("Cookie", header);
            }

            var response = await base.SendAsync(request, cancellationToken);
            foreach (var cookie in response.Headers.TryGetValues("Set-Cookie", out var set) ? set : [])
            {
                cookies.SetCookies(request.RequestUri!, cookie);
            }

            return response;
        }
    }
}
