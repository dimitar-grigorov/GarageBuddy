using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GarageBuddy.Migrations.PostgreSql.Migrations;

/// <inheritdoc />
public partial class _20261228211157_DrivetrainTypes : Migration
{
    // Written by hand: the generated migration dropped the table with its rows instead of renaming it.

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_vehicles_drive_types_drive_type_id",
            schema: "vehicles",
            table: "vehicles");

        migrationBuilder.DropPrimaryKey(
            name: "pk_drive_types",
            schema: "vehicles",
            table: "drive_types");

        migrationBuilder.RenameTable(
            name: "drive_types",
            schema: "vehicles",
            newName: "drivetrain_types",
            newSchema: "vehicles");

        migrationBuilder.RenameIndex(
            name: "ix_drive_types_name",
            schema: "vehicles",
            table: "drivetrain_types",
            newName: "ix_drivetrain_types_name");

        migrationBuilder.RenameColumn(
            name: "drive_type_id",
            schema: "vehicles",
            table: "vehicles",
            newName: "drivetrain_type_id");

        migrationBuilder.RenameIndex(
            name: "ix_vehicles_drive_type_id",
            schema: "vehicles",
            table: "vehicles",
            newName: "ix_vehicles_drivetrain_type_id");

        migrationBuilder.AddPrimaryKey(
            name: "pk_drivetrain_types",
            schema: "vehicles",
            table: "drivetrain_types",
            column: "id");

        migrationBuilder.AddForeignKey(
            name: "fk_vehicles_drivetrain_types_drivetrain_type_id",
            schema: "vehicles",
            table: "vehicles",
            column: "drivetrain_type_id",
            principalSchema: "vehicles",
            principalTable: "drivetrain_types",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "fk_vehicles_drivetrain_types_drivetrain_type_id",
            schema: "vehicles",
            table: "vehicles");

        migrationBuilder.DropPrimaryKey(
            name: "pk_drivetrain_types",
            schema: "vehicles",
            table: "drivetrain_types");

        migrationBuilder.RenameTable(
            name: "drivetrain_types",
            schema: "vehicles",
            newName: "drive_types",
            newSchema: "vehicles");

        migrationBuilder.RenameIndex(
            name: "ix_drivetrain_types_name",
            schema: "vehicles",
            table: "drive_types",
            newName: "ix_drive_types_name");

        migrationBuilder.RenameColumn(
            name: "drivetrain_type_id",
            schema: "vehicles",
            table: "vehicles",
            newName: "drive_type_id");

        migrationBuilder.RenameIndex(
            name: "ix_vehicles_drivetrain_type_id",
            schema: "vehicles",
            table: "vehicles",
            newName: "ix_vehicles_drive_type_id");

        migrationBuilder.AddPrimaryKey(
            name: "pk_drive_types",
            schema: "vehicles",
            table: "drive_types",
            column: "id");

        migrationBuilder.AddForeignKey(
            name: "fk_vehicles_drive_types_drive_type_id",
            schema: "vehicles",
            table: "vehicles",
            column: "drive_type_id",
            principalSchema: "vehicles",
            principalTable: "drive_types",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);
    }
}
