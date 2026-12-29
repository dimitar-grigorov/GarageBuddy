using System.ComponentModel.DataAnnotations;
using GarageBuddy.Domain.Vehicles;

namespace GarageBuddy.Application.Vehicles.Models;

/// <summary>A vehicle as the form sends it.</summary>
public sealed class VehicleInput : IValidatableObject
{
    [Required]
    [Display(Name = "Customer")]
    public Guid? CustomerId { get; set; }

    [Required]
    [Display(Name = "Brand")]
    public Guid? BrandId { get; set; }

    [Display(Name = "Model")]
    public Guid? BrandModelId { get; set; }

    [StringLength(Vehicle.VehicleIdentificationNumberMaxLength, MinimumLength = Vehicle.VehicleIdentificationNumberMinLength)]
    [Display(Name = "VIN")]
    public string? VehicleIdentificationNumber { get; set => field = value.TrimToNull(); }

    [StringLength(Vehicle.RegistrationNumberMaxLength, MinimumLength = Vehicle.RegistrationNumberMinLength)]
    [Display(Name = "Registration number")]
    public string? RegistrationNumber { get; set => field = value.TrimToNull(); }

    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Date of manufacture")]
    public DateOnly? DateOfManufacture { get; set; }

    [Display(Name = "Fuel type")]
    public Guid? FuelTypeId { get; set; }

    [Display(Name = "Gearbox type")]
    public Guid? GearboxTypeId { get; set; }

    [Display(Name = "Drivetrain type")]
    public Guid? DrivetrainTypeId { get; set; }

    [Range(1, Vehicle.MaxEngineCapacity)]
    [Display(Name = "Engine capacity (cm³)")]
    public int? EngineCapacity { get; set; }

    [Range(1, Vehicle.MaxEngineHorsepower)]
    [Display(Name = "Engine power (hp)")]
    public int? EngineHorsepower { get; set; }

    [StringLength(Vehicle.DescriptionMaxLength)]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set => field = value.TrimToNull(); }

    [Display(Name = "Deactivated")]
    public bool IsDeactivated { get; set; }

    /// <summary>The version that was read, returned unchanged, so that parallel edits are noticed.</summary>
    public int Version { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateOfManufacture is { Year: < Vehicle.MinYearOfManufacture or > Vehicle.MaxYearOfManufacture })
        {
            yield return new ValidationResult("The date of manufacture is not possible.", [nameof(DateOfManufacture)]);
        }
    }
}
