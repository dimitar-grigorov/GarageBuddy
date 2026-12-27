using System.ComponentModel.DataAnnotations;

namespace GarageBuddy.Vehicles;

public sealed class VehicleInput : DeactivatableInput, IValidatableObject
{
    internal const int VinLength = 17;
    internal const int RegistrationNumberLength = 15;
    internal const int DescriptionLength = 2000;

    [Required]
    [Display(Name = "Customer")]
    public Guid? CustomerId { get; set; }

    [Required]
    [Display(Name = "Brand")]
    public Guid? BrandId { get; set; }

    [Display(Name = "Model")]
    public Guid? BrandModelId { get; set; }

    [StringLength(VinLength, MinimumLength = 8)]
    [Display(Name = "VIN")]
    public string? VehicleIdentificationNumber { get; set; }

    [StringLength(RegistrationNumberLength, MinimumLength = 3)]
    [Display(Name = "Registration number")]
    public string? RegistrationNumber { get; set; }

    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Date of manufacture")]
    public DateOnly? DateOfManufacture { get; set; }

    [Display(Name = "Fuel type")]
    public Guid? FuelTypeId { get; set; }

    [Display(Name = "Gearbox type")]
    public Guid? GearboxTypeId { get; set; }

    [Display(Name = "Drive type")]
    public Guid? DriveTypeId { get; set; }

    [Range(1, 100_000)]
    [Display(Name = "Engine capacity (cm³)")]
    public int? EngineCapacity { get; set; }

    [Range(1, 10_000)]
    [Display(Name = "Engine power (hp)")]
    public int? EngineHorsePower { get; set; }

    [StringLength(DescriptionLength)]
    [DataType(DataType.MultilineText)]
    public string? Description { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateOfManufacture is { Year: < 1886 or > 2100 })
        {
            yield return new ValidationResult("The date of manufacture is not possible.", [nameof(DateOfManufacture)]);
        }
    }
}
