using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GarageBuddy.Migrations.PostgreSql.Migrations;

/// <inheritdoc />
public partial class _20261228212826_NameLength : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "name",
            schema: "vehicles",
            table: "gearbox_types",
            type: "character varying(60)",
            maxLength: 60,
            nullable: false,
            collation: "ci",
            oldClrType: typeof(string),
            oldType: "character varying(50)",
            oldMaxLength: 50,
            oldCollation: "ci");

        migrationBuilder.AlterColumn<string>(
            name: "name",
            schema: "vehicles",
            table: "fuel_types",
            type: "character varying(60)",
            maxLength: 60,
            nullable: false,
            collation: "ci",
            oldClrType: typeof(string),
            oldType: "character varying(50)",
            oldMaxLength: 50,
            oldCollation: "ci");

        migrationBuilder.AlterColumn<string>(
            name: "name",
            schema: "vehicles",
            table: "drivetrain_types",
            type: "character varying(60)",
            maxLength: 60,
            nullable: false,
            collation: "ci",
            oldClrType: typeof(string),
            oldType: "character varying(50)",
            oldMaxLength: 50,
            oldCollation: "ci");

        migrationBuilder.AlterColumn<string>(
            name: "name",
            schema: "vehicles",
            table: "brand_models",
            type: "character varying(60)",
            maxLength: 60,
            nullable: false,
            collation: "ci",
            oldClrType: typeof(string),
            oldType: "character varying(50)",
            oldMaxLength: 50,
            oldCollation: "ci");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "name",
            schema: "vehicles",
            table: "gearbox_types",
            type: "character varying(50)",
            maxLength: 50,
            nullable: false,
            collation: "ci",
            oldClrType: typeof(string),
            oldType: "character varying(60)",
            oldMaxLength: 60,
            oldCollation: "ci");

        migrationBuilder.AlterColumn<string>(
            name: "name",
            schema: "vehicles",
            table: "fuel_types",
            type: "character varying(50)",
            maxLength: 50,
            nullable: false,
            collation: "ci",
            oldClrType: typeof(string),
            oldType: "character varying(60)",
            oldMaxLength: 60,
            oldCollation: "ci");

        migrationBuilder.AlterColumn<string>(
            name: "name",
            schema: "vehicles",
            table: "drivetrain_types",
            type: "character varying(50)",
            maxLength: 50,
            nullable: false,
            collation: "ci",
            oldClrType: typeof(string),
            oldType: "character varying(60)",
            oldMaxLength: 60,
            oldCollation: "ci");

        migrationBuilder.AlterColumn<string>(
            name: "name",
            schema: "vehicles",
            table: "brand_models",
            type: "character varying(50)",
            maxLength: 50,
            nullable: false,
            collation: "ci",
            oldClrType: typeof(string),
            oldType: "character varying(60)",
            oldMaxLength: 60,
            oldCollation: "ci");
    }
}
