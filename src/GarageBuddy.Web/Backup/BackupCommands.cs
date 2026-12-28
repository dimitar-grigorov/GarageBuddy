using GarageBuddy.Infrastructure;
using GarageBuddy.Infrastructure.Backup;
using GarageBuddy.Web.Hosting;
using Microsoft.Extensions.Options;

namespace GarageBuddy.Web.Backup;

/// <summary>The commands "backup" and "restore". The backup service of Docker is "backup every-day" and nothing else.</summary>
internal static class BackupCommands
{
    public static Task<int> MakeAsync(string[] args)
    {
        return RunAsync(args, async (services, cancellationToken) =>
        {
            var backup = services.GetRequiredService<GarageBackup>();
            var folder = services.GetRequiredService<BackupFolder>();
            var garage = await backup.HasGarageAsync(cancellationToken);
            if (garage is { Succeeded: true, Value: false })
            {
                return WriteResult(new Error("backup_nothing", "There is no garage yet, so there is nothing to keep."));
            }

            var file = folder.GetManualPath(TimeProvider.System.GetUtcNow());
            var allowed = garage.Succeeded ? folder.Claim(services.GetRequiredService<DataFolder>().GarageId) : garage;
            return WriteResult(allowed.Succeeded ? await backup.MakeAsync(file, cancellationToken) : allowed, $"The backup is {file}");
        });
    }

    public static async Task<int> EveryDayAsync(string[] args)
    {
        var builder = CreateBuilder(args);
        builder.Services.AddHostedService<DailyBackup>();
        using var host = builder.Build();
        await host.CheckSettingsAsync();
        await host.RunAsync();
        return 0;
    }

    /// <summary>For Docker and other watchers: did the last look end well.</summary>
    public static Task<int> CheckAsync(string[] args)
    {
        return RunAsync(args, (services, _) =>
        {
            var status = BackupStatus.Read(services.GetRequiredService<DataFolder>().BackupStatus);
            return Task.FromResult(status is { Problem: null } ? 0 : 1);
        });
    }

    /// <summary>Without a name it only shows what there is.</summary>
    public static Task<int> RestoreAsync(string[] args, string? name)
    {
        return RunAsync(args, async (services, cancellationToken) =>
        {
            var backup = services.GetRequiredService<GarageBackup>();
            var data = services.GetRequiredService<DataFolder>();
            var folder = services.GetRequiredService<BackupFolder>();

            // Those before an upgrade are with the data of the site, which made them.
            var all = folder.All.Concat(new BackupFolder(data.FullName).All).ToList();
            if (all.Find(file => file.Name == name) is { } chosen)
            {
                var isKept = await KeepAsync(backup, folder, cancellationToken);
                var restored = await backup.RestoreAsync(chosen.FullName, isKept, cancellationToken);
                if (!restored.Succeeded)
                {
                    return WriteResult(new Error("not_restored", $"{restored.Errors[0].Message.TrimEnd('.')}. Nothing was changed."));
                }

                var before = isKept ? string.Empty : $" The one from before the restore is in the database {backup.Aside}.";
                Console.WriteLine($"The garage is back as it was in {name}.{before} If the site shows its setup, restart it.");
                return WriteResult(folder.Claim(data.GarageId, takeOver: true));
            }

            if (name is not null)
            {
                Console.WriteLine($"There is no backup {name}.");
            }

            Console.WriteLine(all.Count == 0 ? "There are no backups yet." : "Choose one and write its name after \"restore\":");
            all.ForEach(file => Console.WriteLine($"  {file.Name}  {file.LastWriteTimeUtc:yyyy-MM-dd HH:mm} UTC, {(file.Length / 1024) + 1} KB"));
            return name is null ? 0 : 1;
        });
    }

    // The way back when the wrong one was chosen. The garage may be what is broken, so a failure here must not stop the restore.
    private static async Task<bool> KeepAsync(GarageBackup backup, BackupFolder folder, CancellationToken cancellationToken)
    {
        var garage = await backup.HasGarageAsync(cancellationToken);
        if (garage is { Succeeded: true, Value: false })
        {
            return true;
        }

        var file = folder.GetManualPath(TimeProvider.System.GetUtcNow());
        var kept = garage.Succeeded ? await backup.MakeAsync(file, cancellationToken) : garage;
        Console.WriteLine(kept.Succeeded
            ? $"The garage as it is now was kept in {Path.GetFileName(file)}"
            : $"The garage as it is now could not be kept in a file. {kept.Errors[0].Message}");
        return kept.Succeeded;
    }

    private static async Task<int> RunAsync(string[] args, Func<IServiceProvider, CancellationToken, Task<int>> work)
    {
        using var host = CreateBuilder(args).Build();
        await host.CheckSettingsAsync();
        await host.StartAsync();
        try
        {
            return await work(host.Services, host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping);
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

    /// <summary>A program without a site. It stops cleanly when Docker or Ctrl+C asks for it.</summary>
    private static HostApplicationBuilder CreateBuilder(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = WebDefaults.ContentRoot });
        builder.AddGarageSettings(args);
        builder.Services.AddGarageBackup(builder.Configuration);
        builder.Services.AddSingleton(provider =>
            new BackupFolder(Path.GetFullPath(provider.GetRequiredService<IOptions<BackupSettings>>().Value.Folder, builder.Environment.ContentRootPath)));
        builder.Services.Configure<ConsoleLifetimeOptions>(console => console.SuppressStatusMessages = true);

        // These commands have nothing to do with cookies, and the warnings about their keys would only worry the reader.
        builder.Logging.AddFilter("Microsoft.AspNetCore.DataProtection", LogLevel.Error);
        return builder;
    }

    private static int WriteResult(Result result, string? success = null)
    {
        if (result.Succeeded)
        {
            if (success is not null)
            {
                Console.WriteLine(success);
            }

            return 0;
        }

        Console.Error.WriteLine(result.Errors[0].Message);
        return 1;
    }
}
