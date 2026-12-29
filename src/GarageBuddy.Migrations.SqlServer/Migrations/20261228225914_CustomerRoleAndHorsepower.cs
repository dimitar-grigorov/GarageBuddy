using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GarageBuddy.Migrations.SqlServer.Migrations;

/// <inheritdoc />
public partial class _20261228225914_CustomerRoleAndHorsepower : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "EngineHorsePower",
            schema: "Vehicles",
            table: "Vehicles",
            newName: "EngineHorsepower");

        // Added by hand: the setup writes the roles, so the model knows nothing of them.
        migrationBuilder.UpdateData(
            schema: "Access",
            table: "Roles",
            keyColumn: "NormalizedName",
            keyValue: "USER",
            columns: ["Name", "NormalizedName"],
            values: ["Customer", "CUSTOMER"]);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "EngineHorsepower",
            schema: "Vehicles",
            table: "Vehicles",
            newName: "EngineHorsePower");

        // Added by hand: the setup writes the roles, so the model knows nothing of them.
        migrationBuilder.UpdateData(
            schema: "Access",
            table: "Roles",
            keyColumn: "NormalizedName",
            keyValue: "CUSTOMER",
            columns: ["Name", "NormalizedName"],
            values: ["User", "USER"]);
    }
}
