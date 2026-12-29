using System.ComponentModel.DataAnnotations;
using GarageBuddy.Infrastructure.Identity.Constants;
using GarageBuddy.Infrastructure.Identity.Entities;

namespace GarageBuddy.Infrastructure.Identity.Models;

/// <summary>An account as its administrator changes it. What people change themselves is in <see cref="ChangePasswordInput"/>.</summary>
public sealed class UserInput
{
    [Required]
    [EmailAddress]
    [StringLength(User.EmailMaxLength)]
    [Display(Name = "E-mail")]
    public string Email { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <summary>Required for a new user. When a user is edited, an empty password means no change.</summary>
    [DataType(DataType.Password)]
    [StringLength(AccountLimits.MaxPasswordLength)]
    public string? Password { get; set; }

    public List<string> Roles { get; set; } = [];

    [Display(Name = "Deactivated")]
    public bool IsDeactivated { get; set; }

    /// <summary>What was read, returned unchanged, so that parallel edits are noticed.</summary>
    public string? Version { get; set; }
}
