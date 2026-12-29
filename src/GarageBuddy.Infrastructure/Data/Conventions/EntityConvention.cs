using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace GarageBuddy.Infrastructure.Data.Conventions;

/// <summary>For every <see cref="Entity"/>: the program makes the identifier, the version notices two changes at once, texts ignore letter case, and a row in use is not deleted.</summary>
internal sealed class EntityConvention(string collation) : IModelFinalizingConvention
{
    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        foreach (var entity in modelBuilder.Metadata.GetEntityTypes().Where(e => typeof(Entity).IsAssignableFrom(e.ClrType)))
        {
            entity.FindProperty(nameof(Entity.Id))!.Builder.ValueGenerated(ValueGenerated.Never);
            entity.FindProperty(nameof(Entity.Version))!.Builder.IsConcurrencyToken(true);

            foreach (var text in entity.GetProperties().Where(p => p.ClrType == typeof(string)))
            {
                text.Builder.UseCollation(collation);
            }

            foreach (var key in entity.GetForeignKeys())
            {
                key.Builder.OnDelete(DeleteBehavior.Restrict);
            }
        }
    }
}
