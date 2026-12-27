using System.Text.RegularExpressions;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace GarageBuddy.Infrastructure;

/// <summary>What is the same for every table, so that no module has to remember it.</summary>
internal static partial class ModelConventions
{
    private const string PostgreSqlCollation = "ci";
    private const string SqlServerCollation = "Latin1_General_100_CI_AS";

    public static void ApplyGarageConventions(this ModelBuilder builder, bool postgreSql)
    {
        if (postgreSql)
        {
            // PostgreSQL has no ready collation that ignores the letter case. Searching in such a column needs version 18.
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
            // Every table of ours has a schema. A type without one is a leftover of Identity that Entity Framework drops at the end.
            UseSnakeCase([.. builder.Model.GetEntityTypes().Where(e => e.GetSchema() is not null)]);
        }
    }

    // CustomerId becomes customer_id, the habit of PostgreSQL, where a name with capital letters has to be quoted in every query.
    private static void UseSnakeCase(List<IMutableEntityType> entities)
    {
        foreach (var entity in entities)
        {
            entity.SetSchema(SnakeCase(entity.GetSchema()!));
            entity.SetTableName(SnakeCase(entity.GetTableName()!));
            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(SnakeCase(property.Name));
            }
        }

        // The names of keys and indexes are made of the names above, so these come when all tables are done.
        foreach (var entity in entities)
        {
            foreach (var key in entity.GetKeys())
            {
                key.SetName(SnakeCase(key.GetName()!));
            }

            foreach (var key in entity.GetForeignKeys())
            {
                key.SetConstraintName(SnakeCase(key.GetConstraintName()!));
            }

            foreach (var index in entity.GetIndexes())
            {
                index.SetDatabaseName(null);
                index.SetDatabaseName(SnakeCase(index.GetDatabaseName()!));
            }
        }
    }

    private static string SnakeCase(string name) => BetweenWords().Replace(name, "_").ToLowerInvariant();

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex BetweenWords();
}
