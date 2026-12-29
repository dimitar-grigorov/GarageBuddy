using GarageBuddy.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Infrastructure.Data.Configurations;

internal sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ToTable("Vehicles", Schemas.Vehicles);
        builder.Property(v => v.VehicleIdentificationNumber).HasMaxLength(Vehicle.VehicleIdentificationNumberMaxLength);
        builder.Property(v => v.RegistrationNumber).HasMaxLength(Vehicle.RegistrationNumberMaxLength);
        builder.Property(v => v.Description).HasMaxLength(Vehicle.DescriptionMaxLength);
    }
}
