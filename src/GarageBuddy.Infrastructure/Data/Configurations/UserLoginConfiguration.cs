using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GarageBuddy.Infrastructure.Data.Configurations;

internal sealed class UserLoginConfiguration : IEntityTypeConfiguration<IdentityUserLogin<Guid>>
{
    // SQL Server limits the size of a key, so its columns cannot be of any length.
    private const int KeyMaxLength = 128;

    public void Configure(EntityTypeBuilder<IdentityUserLogin<Guid>> builder)
    {
        builder.ToTable("UserLogins", Schemas.Access);
        builder.Property(l => l.LoginProvider).HasMaxLength(KeyMaxLength);
        builder.Property(l => l.ProviderKey).HasMaxLength(KeyMaxLength);
    }
}
