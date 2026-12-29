using GarageBuddy.Application;
using GarageBuddy.Infrastructure;

namespace GarageBuddy.Web.Infrastructure;

/// <summary>All services without an open site, for the start and for the commands.</summary>
internal static class SiteServices
{
    public static ServiceProvider Create(string[] args)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = ContentRoot.Find() });
        var dataFolder = builder.AddDataFolderAndSettings(args);

        // This list has to be the same as in Program.cs.
        builder.AddApplicationServices();
        builder.AddInfrastructureServices();
        builder.AddWebServices(dataFolder);

        // Not builder.Build(): nothing is opened here, and the tests take the first application that is built for the site.
        return builder.Services.BuildServiceProvider();
    }
}
