using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace GarageBuddy.Infrastructure.Data.Conventions;

/// <summary>CustomerId becomes customer_id, because PostgreSQL wants quotes around a name with capital letters.
/// Not the package EFCore.NamingConventions, which changes neither the schemas nor the names of tables that we set ourselves.</summary>
internal sealed partial class SnakeCaseConvention : IModelFinalizingConvention
{
    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        var entities = modelBuilder.Metadata.GetEntityTypes().ToList();
        foreach (var entity in entities)
        {
            // Set past the builder, which respects what a configuration says: the configurations write these two names once for both servers.
            entity.SetSchema(ToSnakeCase(entity.GetSchema()!));
            entity.SetTableName(ToSnakeCase(entity.GetTableName()!));
            foreach (var property in entity.GetProperties())
            {
                property.Builder.HasColumnName(ToSnakeCase(property.Name));
            }
        }

        // The names of keys and indexes are made of the names above, so these come when all tables are done.
        foreach (var entity in entities)
        {
            foreach (var key in entity.GetKeys())
            {
                key.Builder.HasName(ToSnakeCase(key.GetDefaultName()!));
            }

            foreach (var key in entity.GetForeignKeys())
            {
                key.Builder.HasConstraintName(ToSnakeCase(key.GetDefaultName()!));
            }

            foreach (var index in entity.GetIndexes())
            {
                index.Builder.HasDatabaseName(ToSnakeCase(index.GetDefaultDatabaseName()!));
            }
        }
    }

    private static string ToSnakeCase(string name) => BetweenWords().Replace(name, "_").ToLowerInvariant();

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex BetweenWords();
}
