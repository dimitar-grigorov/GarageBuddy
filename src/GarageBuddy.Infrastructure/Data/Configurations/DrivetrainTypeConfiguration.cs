using GarageBuddy.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Infrastructure.Data.Configurations;

internal sealed class DrivetrainTypeConfiguration : IEntityTypeConfiguration<DrivetrainType>
{
    public void Configure(EntityTypeBuilder<DrivetrainType> builder)
    {
        builder.Property(t => t.Name).HasMaxLength(DrivetrainType.NameMaxLength);
        builder.HasIndex(t => t.Name).IsUnique();
    }
}
