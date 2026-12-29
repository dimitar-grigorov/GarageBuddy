using GarageBuddy.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Infrastructure.Data.Configurations;

internal sealed class FuelTypeConfiguration : IEntityTypeConfiguration<FuelType>
{
    public void Configure(EntityTypeBuilder<FuelType> builder)
    {
        builder.ToTable("FuelTypes", Schemas.Vehicles);
        builder.Property(t => t.Name).HasMaxLength(FuelType.NameMaxLength);
        builder.HasIndex(t => t.Name).IsUnique();
    }
}
