using GarageBuddy.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Infrastructure.Data.Configurations;

internal sealed class GearboxTypeConfiguration : IEntityTypeConfiguration<GearboxType>
{
    public void Configure(EntityTypeBuilder<GearboxType> builder)
    {
        builder.ToTable("GearboxTypes", Schemas.Vehicles);
        builder.Property(t => t.Name).HasMaxLength(GearboxType.NameMaxLength);
        builder.HasIndex(t => t.Name).IsUnique();
    }
}
