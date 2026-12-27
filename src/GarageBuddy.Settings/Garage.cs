using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Settings;

/// <summary>The garage's own details, as customers and documents show them. A database belongs to one garage, so there is one such record.</summary>
public sealed class Garage : Entity
{
    internal Garage()
    {
    }

    public string Name { get; internal set; } = null!;

    public string? Address { get; internal set; }

    public string? Email { get; internal set; }

    public string? Phone { get; internal set; }

    public string? ImageUrl { get; internal set; }

    public string? WorkingHours { get; internal set; }

    public string? Description { get; internal set; }

    public string? Coordinates { get; internal set; }
}

internal sealed class GarageConfiguration : IEntityTypeConfiguration<Garage>
{
    public void Configure(EntityTypeBuilder<Garage> builder)
    {
        builder.ToTable("Garages", "Settings");
        builder.Property(g => g.Name).HasMaxLength(GarageInput.NameLength);
        builder.Property(g => g.Address).HasMaxLength(GarageInput.AddressLength);
        builder.Property(g => g.Email).HasMaxLength(GarageInput.EmailLength);
        builder.Property(g => g.Phone).HasMaxLength(GarageInput.PhoneLength);
        builder.Property(g => g.ImageUrl).HasMaxLength(GarageInput.UrlLength);
        builder.Property(g => g.WorkingHours).HasMaxLength(GarageInput.WorkingHoursLength);
        builder.Property(g => g.Description).HasMaxLength(GarageInput.DescriptionLength);
        builder.Property(g => g.Coordinates).HasMaxLength(GarageInput.CoordinatesLength);
    }
}
