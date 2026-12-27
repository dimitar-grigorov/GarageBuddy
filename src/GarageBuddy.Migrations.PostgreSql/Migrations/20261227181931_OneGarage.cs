using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GarageBuddy.Migrations.PostgreSql.Migrations;

/// <inheritdoc />
public partial class _20261227181931_OneGarage : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "deactivated_at",
            schema: "settings",
            table: "garages");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "deactivated_at",
            schema: "settings",
            table: "garages",
            type: "timestamp with time zone",
            nullable: true);
    }
}
