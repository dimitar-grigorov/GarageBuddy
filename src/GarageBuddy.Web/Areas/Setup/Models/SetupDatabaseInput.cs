using System.ComponentModel.DataAnnotations;
using GarageBuddy.Infrastructure.Data.Connection;

namespace GarageBuddy.Web.Areas.Setup.Models;

/// <summary>The second step of the setup: where the database is.</summary>
public sealed class SetupDatabaseInput
{
    [Display(Name = "Database type")]
    public DatabaseProvider Provider { get; set; }

    [Required]
    [Display(Name = "Server")]
    public string Host { get; set => field = value?.Trim() ?? string.Empty; } = "localhost";

    [Range(1, 65535)]
    [Display(Name = "Port (empty for the usual one)")]
    public int? Port { get; set; }

    [Required]
    [StringLength(DatabaseSettings.MaxNameLength)]
    [RegularExpression("[A-Za-z_][A-Za-z0-9_]*", ErrorMessage = "Only letters, digits and underscores.")]
    [Display(Name = "Database name")]
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = "garagebuddy";

    [Display(Name = "User")]
    public string? User { get; set => field = value.TrimToNull(); }

    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Display(Name = "Only for SQL Server: trust its self-signed certificate")]
    public bool TrustServerCertificate { get; set; }

    public DatabaseSettings ToSettings()
    {
        return new()
        {
            Provider = Provider,
            Host = Host,
            Port = Port,
            Name = Name,
            User = User,
            Password = Password,
            TrustServerCertificate = TrustServerCertificate,
        };
    }
}
