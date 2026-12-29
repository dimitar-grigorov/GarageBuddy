using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;

namespace GarageBuddy.IntegrationTests.Support;

/// <summary>Tests that open pages in a garage that is already set up. All tests of a class share it.</summary>
public abstract class PageTestBase(DatabaseProvider provider) : WebAppTestBase(provider)
{
    protected WebApplicationFactory<Program> App { get; private set; } = null!;

    [OneTimeSetUp]
    public void StartApp() => App = StartSiteApp([.. DatabaseArguments, .. SetupArguments, "--Site:PublicUrl", PublicUrl]);

    [OneTimeTearDown]
    public async Task StopAppAsync()
    {
        if (App is not null)
        {
            await App.DisposeAsync();
        }
    }

    protected Browser CreateBrowser() => new(App.Server);

    protected Task<Browser> LogInAsAdministratorAsync() => LogInAsync(AdminEmail);

    protected async Task<Browser> LogInAsync(string email)
    {
        var browser = CreateBrowser();
        Assert.That((await browser.LogInAsync(email, Password)).Location, Is.EqualTo("/Account/AfterLogin"));
        return browser;
    }

    /// <summary>A person with an account of their own, so that no test disturbs another. Returns the e-mail.</summary>
    protected async Task<string> CreateUserAsync(string role)
    {
        var email = $"{role}-{Guid.NewGuid():N}@example.com".ToLowerInvariant();
        await using var scope = App.Services.CreateAsyncScope();
        var created = await scope.ServiceProvider.GetRequiredService<UserService>().CreateAsync(new UserInput { Email = email, Password = Password, Roles = [role] });
        Assert.That(created.Succeeded, Is.True);
        return email;
    }

    /// <summary>Every page and every form of the application, from its own routes. A new one is included without a change here.</summary>
    protected IReadOnlyList<PageRoute> GetPageRoutes()
    {
        var routes = new HashSet<PageRoute>();
        foreach (var metadata in App.Services.GetRequiredService<EndpointDataSource>().Endpoints.Select(e => e.Metadata))
        {
            if (metadata.GetMetadata<ControllerActionDescriptor>() is { } action)
            {
                // An action that names no method answers to all of them.
                foreach (var method in metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["GET"])
                {
                    routes.Add(new PageRoute(method, GetPath(action), action.ControllerName, action.ActionName, metadata.GetMetadata<IAllowAnonymous>() is not null));
                }
            }
        }

        return [.. routes];
    }

    private static string GetPath(ControllerActionDescriptor action)
    {
        var area = action.RouteValues.TryGetValue("area", out var name) && name is not null ? $"/{name}" : string.Empty;
        return $"{area}/{action.ControllerName}/{action.ActionName}";
    }
}
