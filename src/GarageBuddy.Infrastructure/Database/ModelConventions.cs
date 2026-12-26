using EFCore.NamingConventions.Internal;

using System.Globalization;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace GarageBuddy.Infrastructure;

/// <summary>What is the same for every table, so that no module has to remember it.</summary>
internal static class ModelConventions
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
            UseSnakeCase(builder.Model);
        }
    }

    // The naming package translates what Entity Framework names by itself, but leaves names that are written in the code.
    private static void UseSnakeCase(IMutableModel model)
    {
        var names = new SnakeCaseNameRewriter(CultureInfo.InvariantCulture);
        foreach (var entity in model.GetEntityTypes())
        {
            // Every table has a schema. A type without one is a leftover that Entity Framework drops at the end.
            if (entity.GetSchema() is not { } schema)
            {
                continue;
            }

            entity.SetSchema(names.RewriteName(schema));
            entity.SetTableName(names.RewriteName(entity.GetTableName()!));

            foreach (var index in entity.GetIndexes())
            {
                index.SetDatabaseName(null);
                index.SetDatabaseName(names.RewriteName(index.GetDatabaseName()!.Replace("IX_", "ix_", StringComparison.Ordinal)));
            }
        }
    }
}
