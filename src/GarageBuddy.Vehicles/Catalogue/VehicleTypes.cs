using System.ComponentModel.DataAnnotations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Vehicles;

/// <summary>One entry of a short list that the garage edits itself. The three lists below differ only in what they are for.</summary>
public abstract class VehicleType : DeactivatableEntity
{
    public string Name { get; internal set; } = null!;
}

public sealed class FuelType : VehicleType;

public sealed class GearboxType : VehicleType;

public sealed class DriveType : VehicleType;

public sealed class VehicleTypeInput : DeactivatableInput
{
    internal const int NameLength = 50;

    [Required]
    [StringLength(NameLength, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
}

internal sealed class VehicleTypeConfiguration :
    IEntityTypeConfiguration<FuelType>, IEntityTypeConfiguration<GearboxType>, IEntityTypeConfiguration<DriveType>
{
    public void Configure(EntityTypeBuilder<FuelType> builder) => Configure(builder, "FuelTypes");

    public void Configure(EntityTypeBuilder<GearboxType> builder) => Configure(builder, "GearboxTypes");

    public void Configure(EntityTypeBuilder<DriveType> builder) => Configure(builder, "DriveTypes");

    private static void Configure<T>(EntityTypeBuilder<T> builder, string table)
        where T : VehicleType
    {
        builder.ToTable(table, VehiclesModule.Schema);
        builder.Property(t => t.Name).HasMaxLength(VehicleTypeInput.NameLength);
        builder.HasIndex(t => t.Name).IsUnique();
    }
}
