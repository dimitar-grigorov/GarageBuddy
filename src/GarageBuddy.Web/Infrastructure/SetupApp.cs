using GarageBuddy.Infrastructure;
using GarageBuddy.Infrastructure.Setup;
using GarageBuddy.Web.Areas.Setup.Controllers;
using GarageBuddy.Web.Areas.Setup.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GarageBuddy.Web.Infrastructure;

/// <summary>A small application with the setup pages and nothing else. It ends when the garage is ready.</summary>
internal static partial class SetupApp
{
    /// <summary>False when the program was stopped before the end of the setup.</summary>
    public static async Task<bool> RunAsync(string[] args)
    {
        await using var app = Build(args);

        // Taken in advance, because the services are gone when the application ends.
        var state = app.Services.GetRequiredService<SetupState>();
        await app.RunAsync();
        return state.IsCompleted;
    }

    /// <param name="args">The command line of the program.</param>
    /// <param name="configure">With it the tests replace the server.</param>
    public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = ContentRoot.Find() });
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.AddServerHeader = false);

        builder.AddDataFolderAndSettings(args);
        builder.AddSiteSettings();
        builder.AddDatabaseSettings();
        builder.Services.AddOptions<SetupSettings>().BindConfiguration(SetupSettings.SectionName);
        builder.Services.AddSingleton<DatabaseSetupService>();
        builder.Services.AddSingleton<SettingsFileWriter>();
        builder.Services.AddSingleton<SetupState>();
        builder.Services.AddSecureCookiePolicy();
        builder.Services.AddRateLimiter(options => options.AddCredentialsPolicy());
        builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
        builder.Services.AddHealthChecks().AddCheck("setup", () => HealthCheckResult.Unhealthy("The garage is not set up yet."));

        // The keys live only as long as the setup, on purpose, so the warning about that is not needed.
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Logging.AddFilter("Microsoft.AspNetCore.DataProtection", LogLevel.Error);

        configure?.Invoke(builder);
        var app = builder.Build();

        app.UseTrustedProxies();
        app.UseSecurityHeaders();
        app.UseCookiePolicy();
        app.UseRequestLocalization("en-GB");
        app.UsePlainErrorPage();
        app.UseRouting();
        app.UseRateLimiter();

        app.MapStaticAssets();
        app.MapHealthEndpoints();
        app.MapAreaControllerRoute("setup", "Setup", "Setup/{action=Index}", new { controller = "Setup" }).WithStaticAssets();
        app.MapFallback(() => Results.Redirect($"/Setup/{nameof(SetupController.Index)}"));

        app.Lifetime.ApplicationStarted.Register(() => LogSetupCode(app));
        return app;
    }

    private static void LogSetupCode(WebApplication app)
    {
        var state = app.Services.GetRequiredService<SetupState>();
        if (state.IsConfiguredCodeWeak)
        {
            LogWeakCode(app.Logger, SetupState.CodeLength);
        }

        var code = string.Join('-', state.Code.Chunk(4).Select(part => new string(part)));

        // 0.0.0.0 and [::] mean "all addresses" and do not open in a browser.
        var addresses = app.Urls.Select(url => url.Replace("[::]", "localhost", StringComparison.Ordinal).Replace("0.0.0.0", "localhost", StringComparison.Ordinal));
        LogCode(app.Logger, string.Join(" or ", addresses), code);
    }

    [LoggerMessage(LogLevel.Warning, "The setup code in the settings has less than {Length} letters and digits. It is easy to guess and is not used.")]
    private static partial void LogWeakCode(ILogger logger, int length);

    [LoggerMessage(LogLevel.Warning, "GarageBuddy is not set up yet. Open the site in a browser, on this machine {Address}, and enter this setup code: {Code}")]
    private static partial void LogCode(ILogger logger, string address, string code);
}
