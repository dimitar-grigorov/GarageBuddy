using GarageBuddy.Domain.Garages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Infrastructure.Data.Configurations;

internal sealed class GarageConfiguration : IEntityTypeConfiguration<Garage>
{
    public void Configure(EntityTypeBuilder<Garage> builder)
    {
        builder.ToTable("Garages", Schemas.Settings);
        builder.Property(g => g.Name).HasMaxLength(Garage.NameMaxLength);
        builder.Property(g => g.Address).HasMaxLength(Garage.AddressMaxLength);
        builder.Property(g => g.Email).HasMaxLength(Garage.EmailMaxLength);
        builder.Property(g => g.Phone).HasMaxLength(Garage.PhoneMaxLength);
        builder.Property(g => g.ImageUrl).HasMaxLength(Garage.ImageUrlMaxLength);
        builder.Property(g => g.WorkingHours).HasMaxLength(Garage.WorkingHoursMaxLength);
        builder.Property(g => g.Description).HasMaxLength(Garage.DescriptionMaxLength);
        builder.Property(g => g.Coordinates).HasMaxLength(Garage.CoordinatesMaxLength);
    }
}
