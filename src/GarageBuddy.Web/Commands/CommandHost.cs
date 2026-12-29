using GarageBuddy.Infrastructure;
using GarageBuddy.Infrastructure.Data.Connection;
using GarageBuddy.Web.Infrastructure;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Commands;

/// <summary>Builds what a command works with: a small host for the backups, or the services of the site without its pages.</summary>
internal static class CommandHost
{
    public static HostApplicationBuilder CreateBuilder(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = ContentRoot.Find() });
        builder.AddDataFolderAndSettings(args);
        builder.AddDatabaseSettings();
        builder.AddBackup();
        builder.Services.Configure<ConsoleLifetimeOptions>(console => console.SuppressStatusMessages = true);
        return builder;
    }

    /// <summary>For the backups. The command stops cleanly when Docker or Ctrl+C asks for it.</summary>
    public static async Task<int> RunAsync<TCommand>(string[] args, Func<TCommand, CancellationToken, Task<int>> run)
    {
        using var host = CreateBuilder(args).Build();
        await host.Services.ValidateSettingsAsync();
        await host.StartAsync();
        try
        {
            var stopping = host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
            return await run(ActivatorUtilities.CreateInstance<TCommand>(host.Services), stopping);
        }
        catch (OperationCanceledException)
        {
            return 1;
        }
        finally
        {
            await host.StopAsync();
        }
    }

    /// <summary>For the commands that need the accounts or the migrations.</summary>
    public static async Task<int> RunWithSiteServicesAsync<TCommand>(string[] args, Func<TCommand, Task<int>> run)
    {
        await using var services = SiteServices.Create(args);
        await services.ValidateSettingsAsync();
        if (!services.GetRequiredService<IOptions<DatabaseSettings>>().Value.IsConfigured)
        {
            Console.Error.WriteLine(DatabaseSettings.NotConfiguredMessage);
            return 1;
        }

        return await run(ActivatorUtilities.CreateInstance<TCommand>(services));
    }
}
