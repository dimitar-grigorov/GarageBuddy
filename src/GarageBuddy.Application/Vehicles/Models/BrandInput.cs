using System.ComponentModel.DataAnnotations;
using GarageBuddy.Domain.Vehicles;

namespace GarageBuddy.Application.Vehicles.Models;

/// <summary>A brand as the form sends it.</summary>
public sealed class BrandInput
{
    [Required]
    [StringLength(Brand.NameMaxLength)]
    [Display(Name = "Brand name")]
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [Display(Name = "Deactivated")]
    public bool IsDeactivated { get; set; }

    /// <summary>The version that was read, returned unchanged, so that parallel edits are noticed.</summary>
    public int Version { get; set; }
}
