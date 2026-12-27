using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.Extensions.Configuration;

namespace GarageBuddy.Tests.Modules;

/// <summary>Sends to a real mail server, which keeps every mail and delivers none.</summary>
public sealed class MailTests
{
    [Test]
    public async Task A_mail_arrives_as_it_was_written()
    {
        var to = NewAddress();
        const string Html = "<p>Здравей, <a href=\"http://localhost/?email=o'brien@example.com&amp;code=Q2%2B\">избери нова парола</a>.</p>";

        await SendAsync(new MailMessage(to, "Нова парола", Html), allowUnencrypted: true);

        var mail = (await ReceivedAsync(to)).Single();
        Assert.Multiple(() =>
        {
            Assert.That(mail.GetProperty("From").GetProperty("Address").GetString(), Is.EqualTo("garage@example.com"));
            Assert.That(mail.GetProperty("From").GetProperty("Name").GetString(), Is.EqualTo("Сервиз Тест"));
            Assert.That(mail.GetProperty("Subject").GetString(), Is.EqualTo("Нова парола"));
            Assert.That(mail.GetProperty("HTML").GetString()!.Trim(), Is.EqualTo(Html));
        });
    }

    [Test]
    public async Task A_server_without_encryption_gets_nothing_unless_that_is_allowed()
    {
        var to = NewAddress();

        Assert.That(() => SendAsync(new MailMessage(to, "Secret", "<p>secret</p>"), allowUnencrypted: false), Throws.InstanceOf<NotSupportedException>());

        Assert.That(await ReceivedAsync(to), Is.Empty);
    }

    private static string NewAddress() => $"{Guid.NewGuid():N}@example.com";

    private static async Task SendAsync(MailMessage message, bool allowUnencrypted)
    {
        var server = TestServers.Mail.Split(':');
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Mail:Host"] = server[0],
            ["Mail:Port"] = server[1],
            ["Mail:From"] = "garage@example.com",
            ["Mail:FromName"] = "Сервиз Тест",
            ["Mail:AllowUnencrypted"] = allowUnencrypted.ToString(),
        }).Build();

        await using var services = new ServiceCollection().AddLogging().AddGarageBuddy(configuration).BuildServiceProvider();
        await services.GetRequiredService<IMailSender>().SendAsync(message);
    }

    private static async Task<List<JsonElement>> ReceivedAsync(string to)
    {
        var server = TestServers.Mail.Split(':');
        using var client = new HttpClient { BaseAddress = new Uri($"http://{server[0]}:{server[2]}/api/v1/") };
        var found = await client.GetFromJsonAsync<JsonElement>($"search?query=to:{to}");

        var mails = new List<JsonElement>();
        foreach (var mail in found.GetProperty("messages").EnumerateArray())
        {
            mails.Add(await client.GetFromJsonAsync<JsonElement>($"message/{mail.GetProperty("ID").GetString()}"));
        }

        return mails;
    }
}
