using System.Text.Json.Serialization;

using Microsoft.Data.SqlClient;

using Npgsql;

namespace GarageBuddy.Infrastructure;

public enum DatabaseProvider
{
    PostgreSql,
    SqlServer,
}

/// <summary>Where the garage's data is. Either separate fields, so that the password can come from a secret file, or a whole connection string.</summary>
public sealed class DatabaseSettings
{
    public const string Section = "Database";

    public DatabaseProvider Provider { get; set; }

    public string? Host { get; set; }

    public int? Port { get; set; }

    public string? Name { get; set; }

    /// <summary>With SQL Server on Windows an empty user means the account under which the program runs.</summary>
    public string? User { get; set; }

    public string? Password { get; set; }

    /// <summary>Accept a certificate that nobody has signed. SQL Server makes such a certificate for itself by default.</summary>
    public bool TrustServerCertificate { get; set; }

    public string? ConnectionString { get; set; }

    /// <summary>Apply new migrations when the program starts. Turn it off to do it yourself with the command "migrate".</summary>
    public bool MigrateOnStart { get; set; } = true;

    [JsonIgnore]
    public bool IsConfigured => ConnectionString.Clean() is not null || Host.Clean() is not null;

    public string ToConnectionString() => ConnectionString.Clean() ?? (Provider == DatabaseProvider.SqlServer ? SqlServer() : PostgreSql());

    private string PostgreSql() => new NpgsqlConnectionStringBuilder
    {
        Host = Host.Clean(),
        Port = Port ?? 5432,
        Database = Name.Clean() ?? "garagebuddy",
        Username = User.Clean(),
        Password = Password,
        ApplicationName = "GarageBuddy",
    }.ConnectionString;

    private string SqlServer()
    {
        var server = Host.Clean();
        var connection = new SqlConnectionStringBuilder
        {
            DataSource = Port is null ? server : $"{server},{Port}",
            InitialCatalog = Name.Clean() ?? "GarageBuddy",
            TrustServerCertificate = TrustServerCertificate,
            ApplicationName = "GarageBuddy",
        };

        if (User.Clean() is { } user)
        {
            connection.UserID = user;
            connection.Password = Password;
        }
        else
        {
            connection.IntegratedSecurity = true;
        }

        return connection.ConnectionString;
    }
}
