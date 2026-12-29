using GarageBuddy.Infrastructure.Identity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Infrastructure.Data.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users", Schemas.Access);
        builder.Property(u => u.PhoneNumber).HasMaxLength(User.PhoneNumberMaxLength);
        builder.HasIndex(u => u.NormalizedEmail).IsUnique();
    }
}
