using System.Text.RegularExpressions;
using GarageBuddy.Infrastructure.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;

namespace GarageBuddy.Tests.Support;

/// <summary>Tests with the pages of a garage that is already set up and open.</summary>
public abstract class SiteTestBase(DatabaseProvider provider) : WebTestBase(provider)
{
    internal WebApplication Site { get; private set; } = null!;

    [OneTimeSetUp]
    public async Task OpenAsync() => Site = await OpenGarageAsync([.. ThisDatabase(), .. Administrator(), "--Site:PublicUrl", Address]);

    [OneTimeTearDown]
    public async Task CloseAsync()
    {
        if (Site is not null)
        {
            await Site.DisposeAsync();
        }
    }

    internal Browser CreateBrowser() => new(Site.GetTestServer());

    internal Task<Browser> BossAsync() => LoggedInAsync(Email);

    internal async Task<Browser> LoggedInAsync(string email)
    {
        var browser = CreateBrowser();
        Assert.That((await browser.LogInAsync(email, Password)).Location, Is.EqualTo("/Account/Start"));
        return browser;
    }

    /// <summary>A person with an account of their own, so that no test disturbs another.</summary>
    protected async Task<string> CreateUserAsync(string role)
    {
        var email = $"{role}-{Guid.NewGuid():N}@example.com".ToLowerInvariant();
        await using var scope = Site.Services.CreateAsyncScope();
        var created = await scope.ServiceProvider.GetRequiredService<UserService>().CreateAsync(new UserInput { Email = email, Password = Password, Roles = [role] });
        Assert.That(created.Succeeded, Is.True);
        return email;
    }

    /// <summary>Every page and every form of the program, as it finds them itself. A new one is included without a change here.</summary>
    internal IReadOnlyList<SitePage> Pages()
    {
        var pages = new HashSet<SitePage>();
        foreach (var data in Site.Services.GetRequiredService<EndpointDataSource>().Endpoints.Select(e => e.Metadata))
        {
            if (data.GetMetadata<ControllerActionDescriptor>() is { } action)
            {
                // An action that names no method answers to all of them.
                foreach (var method in data.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["GET"])
                {
                    pages.Add(new SitePage(method, PathOf(action), action.ControllerName, action.ActionName, data.GetMetadata<IAllowAnonymous>() is not null));
                }
            }
        }

        return [.. pages];
    }

    private static string PathOf(ControllerActionDescriptor action)
    {
        // A route written on the action itself, such as api/visits/{id}, says nothing about the names of the class and the method.
        if (action.AttributeRouteInfo?.Template is { } template)
        {
            return "/" + Regex.Replace(template, @"\{[^}]+\}", Guid.Empty.ToString());
        }

        var area = action.RouteValues.TryGetValue("area", out var name) && name is not null ? $"/{name}" : string.Empty;
        return $"{area}/{action.ControllerName}/{action.ActionName}";
    }

    internal sealed record SitePage(string Method, string Path, string Controller, string Action, bool IsOpen)
    {
        public bool IsForm => Method == "POST";

        public Task<Page> OpenAsync(Browser browser) => browser.SendAsync(new HttpRequestMessage(new HttpMethod(Method), Path));
    }
}
