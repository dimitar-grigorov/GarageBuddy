using System.ComponentModel.DataAnnotations;
using GarageBuddy.Domain.Vehicles;

namespace GarageBuddy.Application.Vehicles.Models;

/// <summary>A model of a brand as the form sends it.</summary>
public sealed class BrandModelInput
{
    [Required]
    [StringLength(BrandModel.NameMaxLength)]
    [Display(Name = "Model name")]
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [Required]
    [Display(Name = "Brand")]
    public Guid? BrandId { get; set; }

    [Display(Name = "Deactivated")]
    public bool IsDeactivated { get; set; }

    /// <summary>The version that was read, returned unchanged, so that parallel edits are noticed.</summary>
    public int Version { get; set; }
}
