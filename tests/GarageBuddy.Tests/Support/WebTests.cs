using System.Collections.Concurrent;

using GarageBuddy.Web;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace GarageBuddy.Tests;

/// <summary>Tests that open pages. The program is the real one, only without a network and with a mail box in memory.</summary>
[TestFixture(DatabaseProvider.PostgreSql)]
[TestFixture(DatabaseProvider.SqlServer)]
public abstract class WebTests(DatabaseProvider provider)
{
    protected const string Email = "boss@example.com";
    protected const string Password = "lipa kamion reka 7";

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

    internal WebApplication BuildGarage(Action<WebApplicationBuilder>? change = null, params string[] args) => GarageApp.Build(
        ["--DataFolder", DataFolder, .. args],
        builder =>
        {
            InMemory(builder);
            builder.Services.AddSingleton<IMailSender>(Mails);
            change?.Invoke(builder);
        });

    internal WebApplication BuildSetup(params string[] args) => SetupApp.Build(["--DataFolder", DataFolder, .. args], InMemory);

    protected string[] ThisDatabase() =>
        ["--Database:Provider", Database.Provider.ToString(), "--Database:ConnectionString", Database.ConnectionString!];

    protected static string[] Administrator() =>
        ["--Setup:AdminEmail", Email, "--Setup:AdminPassword", Password, "--Setup:GarageName", "Тестов сервиз", "--Setup:LoadCatalogue", "false"];

    private static void InMemory(WebApplicationBuilder builder)
    {
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
    }

    internal sealed class MailBox : IMailSender
    {
        private readonly ConcurrentQueue<MailMessage> sent = [];

        public bool IsConfigured => true;

        /// <summary>The mail server does not answer.</summary>
        public bool IsBroken { get; set; }

        public Task SendAsync(MailMessage message, CancellationToken cancellation = default)
        {
            if (IsBroken)
            {
                throw new IOException("The mail server does not answer.");
            }

            sent.Enqueue(message);
            return Task.CompletedTask;
        }

        public IReadOnlyList<MailMessage> To(string address) => [.. sent.Where(m => m.To == address)];
    }
}
