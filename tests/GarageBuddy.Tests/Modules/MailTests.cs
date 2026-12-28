using System.Text.Json;
using GarageBuddy.Infrastructure;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace GarageBuddy.Tests.Modules;

/// <summary>Sends to a real mail server, which keeps every mail and delivers none.</summary>
public sealed class MailTests
{
    private static string[] Server => TestServers.Mail.Split(':');

    [Test]
    public async Task A_mail_arrives_as_it_was_written()
    {
        var to = CreateAddress();
        const string Html = "<p>Здравей, <a href=\"http://localhost/?email=o'brien@example.com&amp;code=Q2%2B\">избери нова парола</a>.</p>";

        await SendToServerAsync(new MailMessage(to, "Нова парола", Html), allowUnencrypted: true);

        var mail = (await ReceivedAsync(to)).Single();
        Assert.Multiple(() =>
        {
            Assert.That(mail.GetProperty("From").GetProperty("Address").GetString(), Is.EqualTo("garage@example.com"));
            Assert.That(mail.GetProperty("From").GetProperty("Name").GetString(), Is.EqualTo("Сервиз Тест"));
            Assert.That(mail.GetProperty("Subject").GetString(), Is.EqualTo("Нова парола"));
            Assert.That(mail.GetProperty("HTML").GetString()!.Trim(), Is.EqualTo(Html));
            Assert.That(mail.GetProperty("Username").GetString(), Is.EqualTo("mailer"), "most servers take mails only after a login");
        });
    }

    [Test]
    public async Task A_server_without_encryption_gets_nothing_unless_that_is_allowed()
    {
        var to = CreateAddress();

        Assert.That(() => SendToServerAsync(new MailMessage(to, "Secret", "<p>secret</p>"), allowUnencrypted: false), Throws.InstanceOf<NotSupportedException>());

        Assert.That(await ReceivedAsync(to), Is.Empty);
    }

    [Test]
    public async Task Without_a_mail_server_the_mails_can_go_to_a_folder()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"GarageBuddy-{Guid.NewGuid():N}");
        try
        {
            await SendAsync(new MailMessage("person@example.com", "Нова парола", "<p>Здравей</p>"), new() { ["Mail:Folder"] = folder, ["Mail:Host"] = string.Empty });

            using var mail = await MimeMessage.LoadAsync(Directory.GetFiles(folder, "*.eml").Single());
            Assert.That(mail.To.ToString(), Is.EqualTo("person@example.com"));
            Assert.That(mail.Subject, Is.EqualTo("Нова парола"));
            Assert.That(mail.HtmlBody!.Trim(), Is.EqualTo("<p>Здравей</p>"));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestCase("mail.example.com", "garage@example.com", true)]
    [TestCase("mail.example.com", "", false)]
    [TestCase("", "garage@example.com", false)]
    public async Task Mails_are_promised_only_with_a_server_and_a_sender(string host, string from, bool promised)
    {
        await using var services = Services(new() { ["Mail:Host"] = host, ["Mail:From"] = from });

        Assert.That(services.GetRequiredService<IMailSender>().IsConfigured, Is.EqualTo(promised));
    }

    private static string CreateAddress() => $"{Guid.NewGuid():N}@example.com";

    private static Task SendToServerAsync(MailMessage message, bool allowUnencrypted)
    {
        return SendAsync(message, new()
        {
            ["Mail:Host"] = Server[0],
            ["Mail:Port"] = Server[1],
            ["Mail:User"] = "mailer",
            ["Mail:Password"] = "secret",
            ["Mail:From"] = "garage@example.com",
            ["Mail:FromName"] = "Сервиз Тест",
            ["Mail:AllowUnencrypted"] = allowUnencrypted.ToString(),
        });
    }

    private static async Task SendAsync(MailMessage message, Dictionary<string, string?> settings)
    {
        await using var services = Services(settings);
        await services.GetRequiredService<IMailSender>().SendAsync(message);
    }

    private static ServiceProvider Services(Dictionary<string, string?> settings) =>
        new ServiceCollection().AddLogging().AddGarageBuddy(new ConfigurationBuilder().AddInMemoryCollection(settings).Build()).BuildServiceProvider();

    private static async Task<List<JsonElement>> ReceivedAsync(string to)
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
