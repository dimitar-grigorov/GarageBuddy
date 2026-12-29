using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GarageBuddy.Migrations.PostgreSql.Migrations;

/// <inheritdoc />
public partial class _20261228225911_CustomerRoleAndHorsepower : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "engine_horse_power",
            schema: "vehicles",
            table: "vehicles",
            newName: "engine_horsepower");

        // Added by hand: the setup writes the roles, so the model knows nothing of them.
        migrationBuilder.UpdateData(
            schema: "access",
            table: "roles",
            keyColumn: "normalized_name",
            keyValue: "USER",
            columns: ["name", "normalized_name"],
            values: ["Customer", "CUSTOMER"]);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "engine_horsepower",
            schema: "vehicles",
            table: "vehicles",
            newName: "engine_horse_power");

        // Added by hand: the setup writes the roles, so the model knows nothing of them.
        migrationBuilder.UpdateData(
            schema: "access",
            table: "roles",
            keyColumn: "normalized_name",
            keyValue: "CUSTOMER",
            columns: ["name", "normalized_name"],
            values: ["User", "USER"]);
    }
}
