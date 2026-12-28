using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Access;

public sealed class UserInput
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Required for a new user. When a user is edited, an empty password means no change.</summary>
    [DataType(DataType.Password)]
    [StringLength(AccessLimits.MaxPasswordLength)]
    public string? Password { get; set; }

    public List<string> Roles { get; set; } = [];

    [Display(Name = "Deactivated")]
    public bool IsDeactivated { get; set; }

    /// <summary>What was read, returned unchanged, so that parallel edits are noticed.</summary>
    public string? Version { get; set; }
}
