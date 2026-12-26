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
    [StringLength(60)]
    [RegularExpression("[A-Za-z_][A-Za-z0-9_]*", ErrorMessage = "Only letters, digits and underscores.")]
    [Display(Name = "Database name")]
    public string Name { get; set; } = "garagebuddy";

    [Display(Name = "User")]
    public string? User { get; set; }

    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Display(Name = "Only for SQL Server: trust its certificate even if nobody has signed it")]
    public bool TrustServerCertificate { get; set; }

    public DatabaseSettings ToSettings() => new()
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

public sealed class SetupGarageInput : InstallationInput
{
    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The two passwords are different.")]
    [Display(Name = "The password again")]
    public string PasswordAgain { get; set; } = string.Empty;

    [Required]
    // Not the ready-made rule for addresses: in the browser it refuses http://localhost.
    [RegularExpression(@"https?://[^\s/?#]+/?", ErrorMessage = "An address such as http://localhost:8080 or https://garage.example.com.")]
    [Display(Name = "Address of this site")]
    public string PublicUrl { get; set; } = string.Empty;
}

/// <param name="Url">Where the garage is from now on.</param>
/// <param name="IsHere">False when that is not the address in the browser now, for example because a proxy with https stands in front.</param>
public sealed record SetupDone(string Url, bool IsHere);
