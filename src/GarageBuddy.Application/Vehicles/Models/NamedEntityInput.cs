using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Application.Vehicles.Models;

/// <summary>A fuel, gearbox or drivetrain type as the form sends it. They have nothing but a name.</summary>
public sealed class NamedEntityInput
{
    [Required]
    [StringLength(NamedEntity.NameMaxLength)]
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [Display(Name = "Deactivated")]
    public bool IsDeactivated { get; set; }

    /// <summary>The version that was read, returned unchanged, so that parallel edits are noticed.</summary>
    public int Version { get; set; }
}
