using GarageBuddy.Domain.Customers;

namespace GarageBuddy.Domain.Vehicles;

/// <summary>A vehicle of a customer. Only the customer and the brand have to be known.</summary>
public sealed class Vehicle : DeactivatableEntity
{
    public const int VehicleIdentificationNumberMinLength = 8;
    public const int VehicleIdentificationNumberMaxLength = 17;
    public const int RegistrationNumberMinLength = 3;
    public const int RegistrationNumberMaxLength = 15;
    public const int DescriptionMaxLength = 2000;
    public const int MinYearOfManufacture = 1886;
    public const int MaxYearOfManufacture = 2100;
    public const int MaxEngineCapacity = 100_000;
    public const int MaxEngineHorsepower = 10_000;

    public Guid CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public Guid BrandId { get; set; }

    public Brand Brand { get; set; } = null!;

    public Guid? BrandModelId { get; set; }

    public BrandModel? BrandModel { get; set; }

    public string? VehicleIdentificationNumber { get; set; }

    public string? RegistrationNumber { get; set; }

    public DateOnly? DateOfManufacture { get; set; }

    public Guid? FuelTypeId { get; set; }

    public FuelType? FuelType { get; set; }

    public Guid? GearboxTypeId { get; set; }

    public GearboxType? GearboxType { get; set; }

    public Guid? DrivetrainTypeId { get; set; }

    public DrivetrainType? DrivetrainType { get; set; }

    /// <summary>In cubic centimetres.</summary>
    public int? EngineCapacity { get; set; }

    public int? EngineHorsepower { get; set; }

    public string? Description { get; set; }
}
