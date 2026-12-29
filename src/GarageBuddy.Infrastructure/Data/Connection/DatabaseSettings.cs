using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using System.Text.Json.Serialization;
using Microsoft.Data.SqlClient;
using Npgsql;

namespace GarageBuddy.Infrastructure.Data.Connection;

/// <summary>Where the data is: separate fields, so that the password can be in a secret file, or a whole connection string.</summary>
public sealed class DatabaseSettings
{
    public const string SectionName = "Database";

    /// <summary>PostgreSQL allows 63, and a restore adds its own endings to the name.</summary>
    public const int MaxNameLength = 48;

    public DatabaseProvider Provider { get; set; }

    public string? Host { get; set; }

    [Range(1, 65535, ErrorMessage = "Database__Port must be a number from 1 to 65535.")]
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

    /// <summary>Throws <see cref="InvalidConnectionStringException"/> when something in the settings is missing or mistyped.</summary>
    public string ToConnectionString()
    {
        var isSqlServer = Provider == DatabaseProvider.SqlServer;
        try
        {
            var connectionString = ConnectionString.TrimToNull() ?? (isSqlServer ? GetSqlServerConnectionString() : GetPostgreSqlConnectionString());

            // Nothing is opened. The client only reads the text, so that a mistake is found here and not somewhere later.
            using DbConnection connection = isSqlServer ? new SqlConnection(connectionString) : new NpgsqlConnection(connectionString);
            return connectionString;
        }
        catch (ArgumentException)
        {
            // Without the reason: the "unknown name" in it can be a part of a password with ; inside.
            throw new InvalidConnectionStringException();
        }
    }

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
