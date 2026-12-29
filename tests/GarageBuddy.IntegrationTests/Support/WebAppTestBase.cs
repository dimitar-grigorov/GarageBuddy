using GarageBuddy.Infrastructure.Setup;
using GarageBuddy.Web.Areas.Setup;
using GarageBuddy.Web.Areas.Setup.Services;
using GarageBuddy.Web.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GarageBuddy.IntegrationTests.Support;

/// <summary>Tests that start the web application, only without a network and without sending mails. Each class says on which databases it runs.</summary>
public abstract class WebAppTestBase(DatabaseProvider provider) : DatabaseTestBase(provider)
{
    protected const string AdminEmail = "admin@example.com";
    protected const string PublicUrl = "http://garage.example.com";

    /// <summary>With these a garage is set up without the pages of the setup.</summary>
    protected static string[] SetupArguments { get; } =
        ["--Setup:AdminEmail", AdminEmail, "--Setup:AdminPassword", Password, "--Setup:GarageName", "Тестов сервиз", "--Setup:LoadCatalogue", "false"];

    /// <summary>The settings for the database of this test, as they are given on the command line.</summary>
    protected string[] DatabaseArguments => ["--Database:Provider", Provider.ToString(), "--Database:ConnectionString", Database.ConnectionString!];

    protected string DataFolder { get; } = Path.Combine(Path.GetTempPath(), $"garagebuddy-test-{Guid.NewGuid():N}");

    protected FakeMailSender MailSender { get; } = new();

    [OneTimeTearDown]
    public void DeleteDataFolder()
    {
        if (Directory.Exists(DataFolder))
        {
            Directory.Delete(DataFolder, recursive: true);
        }
    }

    /// <summary>Starts the whole program, from its first line: it prepares the database and opens the pages.</summary>
    protected WebApplicationFactory<Program> StartSiteApp(params string[] args)
    {
        var site = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Production);
            foreach (var (name, value) in new ConfigurationBuilder().AddCommandLine(["--DataFolder", DataFolder, .. args]).Build().AsEnumerable().Where(setting => setting.Value is not null))
            {
                builder.UseSetting(name, value);
            }

            // The preparation writes there before the pages have their own log.
            builder.UseSetting("Logging:Console:LogLevel:Default", nameof(LogLevel.None));
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureTestServices(services =>
            {
                services.AddSingleton<IMailSender>(MailSender);
                services.AddSingleton<TimeProvider>(Clock);
                services.Configure<MemoryCacheOptions>(cache => cache.Clock = new FakeSystemClock(Clock));
            });
        });
        site.StartServer();
        return site;
    }

    /// <summary>Opens the pages of the setup.</summary>
    protected async Task<WebApplication> StartSetupAppAsync(params string[] args)
    {
        // The pages and the scripts are found by the name of the application. Here another program is the one that was started.
        string[] all = ["--applicationName", typeof(SetupApp).Assembly.GetName().Name!, "--DataFolder", DataFolder, .. args];
        var app = SetupApp.Build(all, builder =>
        {
            builder.WebHost.UseTestServer();
            builder.Logging.ClearProviders();
        });
        await app.StartAsync();
        return app;
    }

    /// <summary>The code that a person reads in the log.</summary>
    protected static string GetSetupCode(WebApplication setup) => setup.Services.GetRequiredService<SetupState>().Code;

    /// <summary>What the program does before it opens the pages.</summary>
    protected async Task<StartupResult> InitializeDatabaseAsync(params string[] args)
    {
        await using var services = CreateSiteServices(args);
        return await services.GetRequiredService<DatabaseInitializer>().InitializeAsync(timeout: TimeSpan.Zero);
    }

    protected ServiceProvider CreateSiteServices(params string[] args) =>
        SiteServices.Create(["--DataFolder", DataFolder, "--Logging:Console:LogLevel:Default", nameof(LogLevel.None), .. args]);
}
