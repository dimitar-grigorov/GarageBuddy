using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GarageBuddy.Migrations.SqlServer.Migrations;

/// <inheritdoc />
public partial class _20261228212927_NameLength : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "Name",
            schema: "Vehicles",
            table: "GearboxTypes",
            type: "nvarchar(60)",
            maxLength: 60,
            nullable: false,
            collation: "Latin1_General_100_CI_AS",
            oldClrType: typeof(string),
            oldType: "nvarchar(50)",
            oldMaxLength: 50,
            oldCollation: "Latin1_General_100_CI_AS");

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            schema: "Vehicles",
            table: "FuelTypes",
            type: "nvarchar(60)",
            maxLength: 60,
            nullable: false,
            collation: "Latin1_General_100_CI_AS",
            oldClrType: typeof(string),
            oldType: "nvarchar(50)",
            oldMaxLength: 50,
            oldCollation: "Latin1_General_100_CI_AS");

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            schema: "Vehicles",
            table: "DrivetrainTypes",
            type: "nvarchar(60)",
            maxLength: 60,
            nullable: false,
            collation: "Latin1_General_100_CI_AS",
            oldClrType: typeof(string),
            oldType: "nvarchar(50)",
            oldMaxLength: 50,
            oldCollation: "Latin1_General_100_CI_AS");

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            schema: "Vehicles",
            table: "BrandModels",
            type: "nvarchar(60)",
            maxLength: 60,
            nullable: false,
            collation: "Latin1_General_100_CI_AS",
            oldClrType: typeof(string),
            oldType: "nvarchar(50)",
            oldMaxLength: 50,
            oldCollation: "Latin1_General_100_CI_AS");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "Name",
            schema: "Vehicles",
            table: "GearboxTypes",
            type: "nvarchar(50)",
            maxLength: 50,
            nullable: false,
            collation: "Latin1_General_100_CI_AS",
            oldClrType: typeof(string),
            oldType: "nvarchar(60)",
            oldMaxLength: 60,
            oldCollation: "Latin1_General_100_CI_AS");

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            schema: "Vehicles",
            table: "FuelTypes",
            type: "nvarchar(50)",
            maxLength: 50,
            nullable: false,
            collation: "Latin1_General_100_CI_AS",
            oldClrType: typeof(string),
            oldType: "nvarchar(60)",
            oldMaxLength: 60,
            oldCollation: "Latin1_General_100_CI_AS");

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            schema: "Vehicles",
            table: "DrivetrainTypes",
            type: "nvarchar(50)",
            maxLength: 50,
            nullable: false,
            collation: "Latin1_General_100_CI_AS",
            oldClrType: typeof(string),
            oldType: "nvarchar(60)",
            oldMaxLength: 60,
            oldCollation: "Latin1_General_100_CI_AS");

        migrationBuilder.AlterColumn<string>(
            name: "Name",
            schema: "Vehicles",
            table: "BrandModels",
            type: "nvarchar(50)",
            maxLength: 50,
            nullable: false,
            collation: "Latin1_General_100_CI_AS",
            oldClrType: typeof(string),
            oldType: "nvarchar(60)",
            oldMaxLength: 60,
            oldCollation: "Latin1_General_100_CI_AS");
    }
}
