using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Vehicles;

/// <summary>A vehicle of a customer. Only the customer and the brand have to be known.</summary>
public sealed class Vehicle : DeactivatableEntity
{
    internal Vehicle()
    {
    }

    public Guid CustomerId { get; internal set; }

    public Customer Customer { get; internal set; } = null!;

    public Guid BrandId { get; internal set; }

    public Brand Brand { get; internal set; } = null!;

    public Guid? BrandModelId { get; internal set; }

    public BrandModel? BrandModel { get; internal set; }

    public string? VehicleIdentificationNumber { get; internal set; }

    public string? RegistrationNumber { get; internal set; }

    public DateOnly? DateOfManufacture { get; internal set; }

    public Guid? FuelTypeId { get; internal set; }

    public FuelType? FuelType { get; internal set; }

    public Guid? GearboxTypeId { get; internal set; }

    public GearboxType? GearboxType { get; internal set; }

    public Guid? DriveTypeId { get; internal set; }

    public DriveType? DriveType { get; internal set; }

    public int? EngineCapacity { get; internal set; }

    public int? EngineHorsePower { get; internal set; }

    public string? Description { get; internal set; }
}

internal sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ToTable("Vehicles", VehiclesModule.Schema);
        builder.Property(v => v.VehicleIdentificationNumber).HasMaxLength(VehicleInput.VinLength);
        builder.Property(v => v.RegistrationNumber).HasMaxLength(VehicleInput.RegistrationNumberLength);
        builder.Property(v => v.Description).HasMaxLength(VehicleInput.DescriptionLength);
    }
}
