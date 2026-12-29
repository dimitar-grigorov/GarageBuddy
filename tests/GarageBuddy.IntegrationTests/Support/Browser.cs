using System.Net;
using System.Net.Http.Headers;
using AngleSharp.Html.Dom;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.AspNetCore.TestHost;

namespace GarageBuddy.IntegrationTests.Support;

/// <summary>Does what a browser does: keeps cookies, sends whole forms and has an address of its own. Redirects are not followed, so that a test sees them.</summary>
public sealed class Browser : IDisposable
{
    private static int _count;

    private readonly CookieContainerHandler _cookies;
    private readonly HttpClient _client;

    public Browser(TestServer server, string baseAddress = "http://localhost/")
    {
        var address = IPAddress.Parse($"10.0.0.{Interlocked.Increment(ref _count) % 250}");
        _cookies = new CookieContainerHandler { InnerHandler = server.CreateHandler(context => context.Connection.RemoteIpAddress = address) };
        _client = new HttpClient(_cookies) { BaseAddress = new Uri(baseAddress) };
    }

    public IEnumerable<Cookie> Cookies => _cookies.Container.GetAllCookies();

    /// <summary>As a proxy does, which adds the address of the visitor for whom it asks.</summary>
    public void SetForwardedFor(string address)
    {
        _client.DefaultRequestHeaders.Remove("X-Forwarded-For");
        _client.DefaultRequestHeaders.Add("X-Forwarded-For", address);
    }

    public async Task<PageResponse> SendAsync(HttpRequestMessage request) => await PageResponse.ReadAsync(await _client.SendAsync(request));

    public Task<PageResponse> GetAsync(string path) => SendAsync(new HttpRequestMessage(HttpMethod.Get, path));

    /// <summary>Sends only these fields, without opening the form first.</summary>
    public Task<PageResponse> PostAsync(string path, IEnumerable<KeyValuePair<string, string?>> fields) =>
        SendAsync(new HttpRequestMessage(HttpMethod.Post, path) { Content = new FormUrlEncodedContent(fields!) });

    /// <summary>Opens the page, changes the given fields and sends the whole form, with the hidden fields and the ones left as they were.</summary>
    /// <param name="path">Where the form goes.</param>
    /// <param name="changes">The fields and their new values, for example new { Name = "Ivan" }.</param>
    /// <param name="from">The page with the form, when it is another one.</param>
    public async Task<PageResponse> SubmitAsync(string path, object changes, string? from = null)
    {
        var page = await GetAsync(from ?? path);
        var form = page.Document.Forms.FirstOrDefault(f => f.GetSubmission()?.Target.PathName == path.Split('?')[0]);
        Assert.That(form, Is.Not.Null, $"There is no form to {path} on {from ?? path}.");

        foreach (var property in changes.GetType().GetProperties())
        {
            FillIn(form!, property.Name, property.GetValue(changes));
        }

        var submission = form!.GetSubmission()!;
        var content = new StreamContent(submission.Body) { Headers = { ContentType = MediaTypeHeaderValue.Parse(submission.MimeType!) } };
        return await SendAsync(new HttpRequestMessage(HttpMethod.Post, submission.Target.Href) { Content = content });
    }

    public Task<PageResponse> LogInAsync(string email, string password, string? returnUrl = null)
    {
        var query = returnUrl is null ? string.Empty : $"?returnUrl={Uri.EscapeDataString(returnUrl)}";
        return SubmitAsync("/Account/Login" + query, new { Email = email, Password = password });
    }

    /// <summary>The first page of the setup.</summary>
    public Task<PageResponse> EnterSetupCodeAsync(string code) => SubmitAsync("/Setup/Code", new { code }, from: "/Setup");

    public void Dispose() => _client.Dispose();

    private static void FillIn(IHtmlFormElement form, string name, object? value)
    {
        var text = value?.ToString() ?? string.Empty;
        var fields = form.Elements.Where(e => e.GetAttribute("name") == name).ToList();
        Assert.That(fields, Is.Not.Empty, $"The form has no field {name}.");

        // Next to a checkbox ASP.NET Core puts a hidden field with the answer "no". It stays as it is.
        var boxes = fields.OfType<IHtmlInputElement>().Where(i => i.Type == "checkbox").ToList();
        foreach (var box in boxes)
        {
            box.IsChecked = value is true || box.Value == text;
        }

        foreach (var field in boxes.Count > 0 ? [] : fields)
        {
            switch (field)
            {
                case IHtmlInputElement input:
                    input.Value = text;
                    break;
                case IHtmlSelectElement select:
                    select.Value = text;
                    break;
                case IHtmlTextAreaElement area:
                    area.Value = text;
                    break;
            }
        }
    }
}
