namespace GarageBuddy.IntegrationTests.Support;

/// <summary>One page or form of the application: the method and the path that lead to an action of a controller.</summary>
public sealed record PageRoute(string Method, string Path, string Controller, string Action, bool AllowsAnonymous)
{
    public bool IsForm => Method == "POST";

    public Task<PageResponse> OpenAsync(Browser browser) => browser.SendAsync(new HttpRequestMessage(new HttpMethod(Method), Path));
}
