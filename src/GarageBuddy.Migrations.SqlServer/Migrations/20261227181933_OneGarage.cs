using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GarageBuddy.Migrations.SqlServer.Migrations;

/// <inheritdoc />
public partial class _20261227181933_OneGarage : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "DeactivatedAt",
            schema: "Settings",
            table: "Garages");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "DeactivatedAt",
            schema: "Settings",
            table: "Garages",
            type: "datetimeoffset",
            nullable: true);
    }
}
