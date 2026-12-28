using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Vehicles.Catalogue;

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
