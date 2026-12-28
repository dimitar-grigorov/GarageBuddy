using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Web.Hosting;
using Microsoft.AspNetCore.DataProtection;

namespace GarageBuddy.Web.Setup;

/// <summary>A small application with the setup pages and nothing else. It ends when the garage is ready.</summary>
internal static partial class SetupApp
{
    public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? change = null)
    {
        var builder = WebDefaults.CreateBuilder(args, setup: true, out _);
        change?.Invoke(builder);
        builder.Services.Configure<SetupSettings>(builder.Configuration.GetSection(SetupSettings.Section));
        builder.Services.Configure<DatabaseSettings>(builder.Configuration.GetSection(DatabaseSettings.Section));
        builder.Services.AddSingleton<SetupSession>();

        // The keys live only as long as the setup, on purpose.
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Logging.AddFilter("Microsoft.AspNetCore.DataProtection", LogLevel.Error);

        var app = builder.Build();
        app.UseWebDefaults();
        app.UsePlainErrorPage();
        app.UseRouting();
        app.UseRateLimiter();

        app.MapStaticAssets();
        app.MapGet("/health/live", () => "ok");
        app.MapGet("/health/ready", () => Results.Text("The garage is not set up yet.", statusCode: StatusCodes.Status503ServiceUnavailable));
        app.MapControllerRoute("setup", "Setup/{action=Index}", new { controller = "Setup" }).WithStaticAssets();
        app.MapFallback(() => Results.Redirect($"/Setup/{nameof(SetupController.Index)}"));

        app.Lifetime.ApplicationStarted.Register(() => Announce(app));
        return app;
    }

    private static void Announce(WebApplication app)
    {
        var session = app.Services.GetRequiredService<SetupSession>();
        if (session.GivenCodeIsWeak)
        {
            LogWeakCode(app.Logger, SetupSession.CodeLength);
        }

        var code = string.Join('-', session.Code.Chunk(4).Select(part => new string(part)));

        // Listening everywhere is written as an address that no browser understands.
        var addresses = app.Urls.Select(url => url.Replace("[::]", "localhost", StringComparison.Ordinal).Replace("0.0.0.0", "localhost", StringComparison.Ordinal));
        LogCode(app.Logger, string.Join(" or ", addresses), code);
    }

    [LoggerMessage(LogLevel.Warning, "The setup code in the settings has less than {Length} letters and digits. It is easy to guess and is not used.")]
    private static partial void LogWeakCode(ILogger logger, int length);

    [LoggerMessage(LogLevel.Warning, "GarageBuddy is not set up yet. Open the site in a browser, on this machine {Address}, and enter this setup code: {Code}")]
    private static partial void LogCode(ILogger logger, string address, string code);
}
