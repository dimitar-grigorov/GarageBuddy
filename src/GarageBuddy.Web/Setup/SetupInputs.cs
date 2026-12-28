using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Web;

public sealed class SetupDatabaseInput
{
    [Display(Name = "Kind")]
    public DatabaseProvider Provider { get; set; }

    [Required]
    [Display(Name = "Server")]
    public string Host { get; set; } = "localhost";

    [Range(1, 65535)]
    [Display(Name = "Port (empty for the usual one)")]
    public int? Port { get; set; }

    [Required]
    [StringLength(DatabaseSettings.MaxNameLength)]
    [RegularExpression("[A-Za-z_][A-Za-z0-9_]*", ErrorMessage = "Only letters, digits and underscores.")]
    [Display(Name = "Database name")]
    public string Name { get; set; } = "garagebuddy";

    [Display(Name = "User")]
    public string? User { get; set; }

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

public sealed class SetupGarageInput : InstallationInput
{
    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The two passwords are different.")]
    [Display(Name = "Password again")]
    public string PasswordAgain { get; set; } = string.Empty;

    [Required]
    [RegularExpression(SiteSettings.UrlRule, ErrorMessage = SiteSettings.UrlExample)]
    [Display(Name = "Address of this site")]
    public string PublicUrl { get; set; } = string.Empty;
}

/// <param name="Url">Where the garage is from now on.</param>
/// <param name="IsHere">False when the browser is at another address now, for example past a proxy with https.</param>
public sealed record SetupDone(string Url, bool IsHere);
