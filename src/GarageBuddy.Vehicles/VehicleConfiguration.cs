using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Vehicles;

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
