using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace GarageBuddy.Infrastructure.Database;

/// <summary>What is the same for every table, so that no module has to remember it.</summary>
internal static partial class ModelConventions
{
    private const string PostgreSqlCollation = "ci";
    private const string SqlServerCollation = "Latin1_General_100_CI_AS";

    public static void ApplyGarageConventions(this ModelBuilder builder, bool postgreSql)
    {
        if (postgreSql)
        {
            // PostgreSQL has none ready that ignores letter case. Searching in such a column needs version 18.
            builder.HasCollation(PostgreSqlCollation, locale: "und-u-ks-level2", provider: "icu", deterministic: false);
        }

        foreach (var entity in builder.Model.GetEntityTypes().Where(e => typeof(Entity).IsAssignableFrom(e.ClrType)))
        {
            entity.FindProperty(nameof(Entity.Id))!.ValueGenerated = ValueGenerated.Never;
            entity.FindProperty(nameof(Entity.Version))!.IsConcurrencyToken = true;

            foreach (var text in entity.GetProperties().Where(p => p.ClrType == typeof(string)))
            {
                text.SetCollation(postgreSql ? PostgreSqlCollation : SqlServerCollation);
            }

            foreach (var key in entity.GetForeignKeys())
            {
                key.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }

        if (postgreSql)
        {
            // Only a leftover of Identity has no schema, and Entity Framework drops it at the end.
            UseSnakeCase([.. builder.Model.GetEntityTypes().Where(e => e.GetSchema() is not null)]);
        }
    }

    // CustomerId becomes customer_id, because PostgreSQL wants quotes around a name with capital letters.
    private static void UseSnakeCase(List<IMutableEntityType> entities)
    {
        foreach (var entity in entities)
        {
            entity.SetSchema(ToSnakeCase(entity.GetSchema()!));
            entity.SetTableName(ToSnakeCase(entity.GetTableName()!));
            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(ToSnakeCase(property.Name));
            }
        }

        // The names of keys and indexes are made of the names above, so these come when all tables are done.
        foreach (var entity in entities)
        {
            foreach (var key in entity.GetKeys())
            {
                key.SetName(ToSnakeCase(key.GetName()!));
            }

            foreach (var key in entity.GetForeignKeys())
            {
                key.SetConstraintName(ToSnakeCase(key.GetConstraintName()!));
            }

            foreach (var index in entity.GetIndexes())
            {
                // Identity has named some by hand. Without that name it is made again, from the new names.
                index.SetDatabaseName(null);
                index.SetDatabaseName(ToSnakeCase(index.GetDatabaseName()!));
            }
        }
    }

    private static string ToSnakeCase(string name) => BetweenWords().Replace(name, "_").ToLowerInvariant();

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex BetweenWords();
}
