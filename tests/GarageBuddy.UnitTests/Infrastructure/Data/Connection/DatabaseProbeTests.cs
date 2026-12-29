namespace GarageBuddy.UnitTests.Infrastructure.Data.Connection;

public sealed class DatabaseProbeTests
{
    // Without quotes the second half of a password with ; in it looks like the name of a setting.
    [TestCase(DatabaseProvider.PostgreSql, "Host=localhost;Username=garage;Password=first;second=third")]
    [TestCase(DatabaseProvider.SqlServer, "Server=localhost;User Id=garage;Password=first;second=third")]
    public async Task ProbeAsync_MistypedConnectionString_ExplainsWithoutThePassword(DatabaseProvider provider, string connectionString)
    {
        var result = await DatabaseProbe.ProbeAsync(new DatabaseSettings { Provider = provider, ConnectionString = connectionString });

        Assert.That(result.Errors.Single().Message, Does.StartWith("The connection details cannot be read.").And.Not.Contain("second"));
    }
}
