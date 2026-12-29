using System.Text.Json;
using GarageBuddy.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace GarageBuddy.IntegrationTests.Infrastructure.Mail;

/// <summary>Sends to a real mail server, which keeps every mail and delivers none.</summary>
public sealed class SmtpMailSenderTests
{
    private static string[] Server => TestServers.Mail.Split(':');

    [Test]
    public async Task SendAsync_MailWithALink_ArrivesAsItWasWritten()
    {
        var to = CreateAddress();
        const string Html = "<p>Здравей, <a href=\"http://localhost/?email=o'brien@example.com&amp;code=Q2%2B\">избери нова парола</a>.</p>";

        await SendAsync(new MailMessage(to, "Нова парола", Html), allowUnencrypted: true);

        var mail = (await GetReceivedAsync(to)).Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mail.GetProperty("Subject").GetString(), Is.EqualTo("Нова парола"));
            Assert.That(mail.GetProperty("HTML").GetString()!.Trim(), Is.EqualTo(Html));
            Assert.That(mail.GetProperty("Username").GetString(), Is.EqualTo("mailer"), "most servers take mails only after a login");
        }
    }

    [Test]
    public async Task SendAsync_ServerWithoutEncryption_ThrowsAndSendsNothing()
    {
        var to = CreateAddress();

        Assert.That(() => SendAsync(new MailMessage(to, "Secret", "<p>secret</p>"), allowUnencrypted: false), Throws.InstanceOf<NotSupportedException>());

        Assert.That(await GetReceivedAsync(to), Is.Empty);
    }

    private static string CreateAddress() => $"{Guid.NewGuid():N}@example.com";

    private static async Task SendAsync(MailMessage message, bool allowUnencrypted)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Mail:Host"] = Server[0],
            ["Mail:Port"] = Server[1],
            ["Mail:User"] = "mailer",
            ["Mail:Password"] = "secret",
            ["Mail:From"] = "garage@example.com",
            ["Mail:AllowUnencrypted"] = allowUnencrypted.ToString(),
        };
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddInMemoryCollection(settings);
        builder.AddInfrastructureServices();
        using var host = builder.Build();
        await host.Services.GetRequiredService<IMailSender>().SendAsync(message);
    }

    private static async Task<List<JsonElement>> GetReceivedAsync(string to)
    {
        using var client = new HttpClient { BaseAddress = new Uri($"http://{Server[0]}:{Server[2]}/api/v1/") };
        var found = await client.GetFromJsonAsync<JsonElement>($"search?query=to:{to}");

        var mails = new List<JsonElement>();
        foreach (var mail in found.GetProperty("messages").EnumerateArray())
        {
            mails.Add(await client.GetFromJsonAsync<JsonElement>($"message/{mail.GetProperty("ID").GetString()}"));
        }

        return mails;
    }
}
