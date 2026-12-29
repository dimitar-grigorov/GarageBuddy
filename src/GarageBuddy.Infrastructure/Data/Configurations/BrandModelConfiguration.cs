using GarageBuddy.Domain.Vehicles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Infrastructure.Data.Configurations;

internal sealed class BrandModelConfiguration : IEntityTypeConfiguration<BrandModel>
{
    public void Configure(EntityTypeBuilder<BrandModel> builder)
    {
        builder.ToTable("BrandModels", Schemas.Vehicles);
        builder.Property(m => m.Name).HasMaxLength(BrandModel.NameMaxLength);
        builder.HasIndex(m => new { m.BrandId, m.Name }).IsUnique();
    }
}
