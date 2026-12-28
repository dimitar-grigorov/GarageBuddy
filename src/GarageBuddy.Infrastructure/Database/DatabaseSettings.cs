using System.Text.Json.Serialization;
using Microsoft.Data.SqlClient;
using Npgsql;

namespace GarageBuddy.Infrastructure;

public enum DatabaseProvider
{
    PostgreSql,
    SqlServer,
}

/// <summary>Where the data is: separate fields, so that the password can be in a secret file, or a whole connection string.</summary>
public sealed class DatabaseSettings
{
    public const string Section = "Database";

    /// <summary>PostgreSQL allows 63, and a restore adds its own endings to the name.</summary>
    public const int MaxNameLength = 48;

    public DatabaseProvider Provider { get; set; }

    public string? Host { get; set; }

    public int? Port { get; set; }

    public string? Name { get; set; }

    /// <summary>With SQL Server on Windows an empty user means the account under which the program runs.</summary>
    public string? User { get; set; }

    public string? Password { get; set; }

    /// <summary>Accept a self-signed certificate, such as the one SQL Server makes for itself.</summary>
    public bool TrustServerCertificate { get; set; }

    public string? ConnectionString { get; set; }

    /// <summary>Apply new migrations on start. When off, that is done with the command "migrate".</summary>
    public bool MigrateOnStart { get; set; } = true;

    [JsonIgnore]
    public bool IsConfigured => ConnectionString.TrimToNull() is not null || Host.TrimToNull() is not null;

    public string ToConnectionString() => ConnectionString.TrimToNull() ?? (Provider == DatabaseProvider.SqlServer ? GetSqlServerConnectionString() : GetPostgreSqlConnectionString());

    private string GetPostgreSqlConnectionString()
    {
        return new NpgsqlConnectionStringBuilder
        {
            Host = Host.TrimToNull(),
            Port = Port ?? 5432,
            Database = Name.TrimToNull() ?? "garagebuddy",
            Username = User.TrimToNull(),
            Password = Password,
            ApplicationName = "GarageBuddy",
        }.ConnectionString;
    }

    private string GetSqlServerConnectionString()
    {
        var server = Host.TrimToNull();
        var connection = new SqlConnectionStringBuilder
        {
            DataSource = Port is null ? server : $"{server},{Port}",
            InitialCatalog = Name.TrimToNull() ?? "GarageBuddy",
            TrustServerCertificate = TrustServerCertificate,
            ApplicationName = "GarageBuddy",
        };

        if (User.TrimToNull() is { } user)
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
