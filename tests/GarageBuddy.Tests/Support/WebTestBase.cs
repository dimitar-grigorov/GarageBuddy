using System.Collections.Concurrent;
using GarageBuddy.Infrastructure.Database;
using GarageBuddy.Web.Hosting;
using GarageBuddy.Web.Setup;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace GarageBuddy.Tests.Support;

/// <summary>Tests that start the real program, only without a network and with a mail box in memory. Each class says on which databases it runs.</summary>
public abstract class WebTestBase(DatabaseProvider provider)
{
    protected const string Email = "boss@example.com";
    protected const string Password = "lipa kamion reka 7";
    protected const string Address = "http://garage.example.com";

    protected ManualClock Clock { get; } = new();

    protected DatabaseSettings Database { get; private set; } = null!;

    protected string DataFolder { get; private set; } = null!;

    protected DatabaseProvider Provider => provider;

    internal MailBox Mails { get; } = new();

    [OneTimeSetUp]
    public void ChooseDatabase()
    {
        Database = TestServers.NewDatabase(provider);
        DataFolder = Path.Combine(Path.GetTempPath(), $"garagebuddy-test-{Guid.NewGuid():N}");
    }

    [OneTimeTearDown]
    public async Task CleanAsync()
    {
        await TestServers.DropAsync(Database);
        if (Directory.Exists(DataFolder))
        {
            Directory.Delete(DataFolder, recursive: true);
        }
    }

    internal WebApplication BuildGarage(params string[] args)
    {
        return GarageApp.Build(["--DataFolder", DataFolder, .. args], builder =>
        {
            InMemory(builder);
            builder.Services.AddSingleton<IMailSender>(Mails);
            builder.Services.AddSingleton<TimeProvider>(Clock);
            builder.Services.Configure<MemoryCacheOptions>(cache => cache.Clock = Clock);
        });
    }

    /// <summary>Checks the database and opens the pages, as the program does on every start.</summary>
    internal async Task<WebApplication> OpenGarageAsync(params string[] args)
    {
        var garage = BuildGarage(args);
        Assert.That(await StartupPreparation.RunAsync(garage.Services, timeout: TimeSpan.Zero), Is.EqualTo(StartState.Ready));
        await garage.StartAsync();
        return garage;
    }

    internal WebApplication BuildSetup(params string[] args) => SetupApp.Build(["--DataFolder", DataFolder, .. args], InMemory);

    protected string[] ThisDatabase() => Settings(Database);

    protected static string[] Settings(DatabaseSettings database) =>
        ["--Database:Provider", database.Provider.ToString(), "--Database:ConnectionString", database.ConnectionString!];

    protected static string[] Administrator() =>
        ["--Setup:AdminEmail", Email, "--Setup:AdminPassword", Password, "--Setup:GarageName", "Тестов сервиз", "--Setup:LoadCatalogue", "false"];

    private static void InMemory(WebApplicationBuilder builder)
    {
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
    }

    internal sealed class MailBox : IMailSender
    {
        private readonly ConcurrentQueue<MailMessage> _sent = [];

        public bool IsConfigured { get; set; } = true;

        /// <summary>The mail server does not answer.</summary>
        public bool IsBroken { get; set; }

        public int Failures { get; private set; }

        public Task SendAsync(MailMessage message, CancellationToken cancellationToken = default)
        {
            if (IsBroken)
            {
                Failures++;
                throw new IOException("The mail server does not answer.");
            }

            _sent.Enqueue(message);
            return Task.CompletedTask;
        }

        public IReadOnlyList<MailMessage> To(string address) => [.. _sent.Where(m => m.To == address)];
    }
}
