using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GarageBuddy.Migrations.SqlServer.Migrations;

/// <inheritdoc />
public partial class _20261228211200_DrivetrainTypes : Migration
{
    // Written by hand: the generated migration dropped the table with its rows instead of renaming it.

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Vehicles_DriveTypes_DriveTypeId",
            schema: "Vehicles",
            table: "Vehicles");

        migrationBuilder.DropPrimaryKey(
            name: "PK_DriveTypes",
            schema: "Vehicles",
            table: "DriveTypes");

        migrationBuilder.RenameTable(
            name: "DriveTypes",
            schema: "Vehicles",
            newName: "DrivetrainTypes",
            newSchema: "Vehicles");

        migrationBuilder.RenameIndex(
            name: "IX_DriveTypes_Name",
            schema: "Vehicles",
            table: "DrivetrainTypes",
            newName: "IX_DrivetrainTypes_Name");

        migrationBuilder.RenameColumn(
            name: "DriveTypeId",
            schema: "Vehicles",
            table: "Vehicles",
            newName: "DrivetrainTypeId");

        migrationBuilder.RenameIndex(
            name: "IX_Vehicles_DriveTypeId",
            schema: "Vehicles",
            table: "Vehicles",
            newName: "IX_Vehicles_DrivetrainTypeId");

        migrationBuilder.AddPrimaryKey(
            name: "PK_DrivetrainTypes",
            schema: "Vehicles",
            table: "DrivetrainTypes",
            column: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Vehicles_DrivetrainTypes_DrivetrainTypeId",
            schema: "Vehicles",
            table: "Vehicles",
            column: "DrivetrainTypeId",
            principalSchema: "Vehicles",
            principalTable: "DrivetrainTypes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Vehicles_DrivetrainTypes_DrivetrainTypeId",
            schema: "Vehicles",
            table: "Vehicles");

        migrationBuilder.DropPrimaryKey(
            name: "PK_DrivetrainTypes",
            schema: "Vehicles",
            table: "DrivetrainTypes");

        migrationBuilder.RenameTable(
            name: "DrivetrainTypes",
            schema: "Vehicles",
            newName: "DriveTypes",
            newSchema: "Vehicles");

        migrationBuilder.RenameIndex(
            name: "IX_DrivetrainTypes_Name",
            schema: "Vehicles",
            table: "DriveTypes",
            newName: "IX_DriveTypes_Name");

        migrationBuilder.RenameColumn(
            name: "DrivetrainTypeId",
            schema: "Vehicles",
            table: "Vehicles",
            newName: "DriveTypeId");

        migrationBuilder.RenameIndex(
            name: "IX_Vehicles_DrivetrainTypeId",
            schema: "Vehicles",
            table: "Vehicles",
            newName: "IX_Vehicles_DriveTypeId");

        migrationBuilder.AddPrimaryKey(
            name: "PK_DriveTypes",
            schema: "Vehicles",
            table: "DriveTypes",
            column: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_Vehicles_DriveTypes_DriveTypeId",
            schema: "Vehicles",
            table: "Vehicles",
            column: "DriveTypeId",
            principalSchema: "Vehicles",
            principalTable: "DriveTypes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }
}
