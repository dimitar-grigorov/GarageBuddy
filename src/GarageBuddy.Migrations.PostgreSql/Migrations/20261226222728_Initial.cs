using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GarageBuddy.Migrations.PostgreSql.Migrations;

/// <inheritdoc />
public partial class _20261226222728_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "vehicles");

        migrationBuilder.EnsureSchema(
            name: "settings");

        migrationBuilder.EnsureSchema(
            name: "access");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:CollationDefinition:ci", "und-u-ks-level2,und-u-ks-level2,icu,False")
            .Annotation("Npgsql:CollationSchemasResolved", true);

        migrationBuilder.CreateTable(
            name: "brands",
            schema: "vehicles",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false, collation: "ci"),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                version = table.Column<int>(type: "integer", nullable: false),
                deactivated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_brands", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "drive_types",
            schema: "vehicles",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                version = table.Column<int>(type: "integer", nullable: false),
                deactivated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, collation: "ci")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_drive_types", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "fuel_types",
            schema: "vehicles",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                version = table.Column<int>(type: "integer", nullable: false),
                deactivated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, collation: "ci")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_fuel_types", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "garages",
            schema: "settings",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci"),
                address = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, collation: "ci"),
                email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true, collation: "ci"),
                phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true, collation: "ci"),
                image_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true, collation: "ci"),
                working_hours = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci"),
                description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true, collation: "ci"),
                coordinates = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true, collation: "ci"),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                version = table.Column<int>(type: "integer", nullable: false),
                deactivated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_garages", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "gearbox_types",
            schema: "vehicles",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                version = table.Column<int>(type: "integer", nullable: false),
                deactivated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, collation: "ci")
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_gearbox_types", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "roles",
            schema: "access",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                normalized_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                concurrency_stamp = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_roles", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "users",
            schema: "access",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                normalized_user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                normalized_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                password_hash = table.Column<string>(type: "text", nullable: true),
                security_stamp = table.Column<string>(type: "text", nullable: true),
                concurrency_stamp = table.Column<string>(type: "text", nullable: true),
                phone_number = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                phone_number_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false),
                lockout_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                lockout_enabled = table.Column<bool>(type: "boolean", nullable: false),
                access_failed_count = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_users", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "brand_models",
            schema: "vehicles",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, collation: "ci"),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                version = table.Column<int>(type: "integer", nullable: false),
                deactivated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_brand_models", x => x.id);
                table.ForeignKey(
                    name: "fk_brand_models_brands_brand_id",
                    column: x => x.brand_id,
                    principalSchema: "vehicles",
                    principalTable: "brands",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "role_claims",
            schema: "access",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                role_id = table.Column<Guid>(type: "uuid", nullable: false),
                claim_type = table.Column<string>(type: "text", nullable: true),
                claim_value = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_role_claims", x => x.id);
                table.ForeignKey(
                    name: "fk_role_claims_roles_role_id",
                    column: x => x.role_id,
                    principalSchema: "access",
                    principalTable: "roles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "customers",
            schema: "vehicles",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, collation: "ci"),
                address = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, collation: "ci"),
                email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true, collation: "ci"),
                phone = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true, collation: "ci"),
                company_name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true, collation: "ci"),
                image_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true, collation: "ci"),
                description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true, collation: "ci"),
                user_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                version = table.Column<int>(type: "integer", nullable: false),
                deactivated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_customers", x => x.id);
                table.ForeignKey(
                    name: "fk_customers_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "access",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "user_claims",
            schema: "access",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                claim_type = table.Column<string>(type: "text", nullable: true),
                claim_value = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_claims", x => x.id);
                table.ForeignKey(
                    name: "fk_user_claims_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "access",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "user_logins",
            schema: "access",
            columns: table => new
            {
                login_provider = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                provider_key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                provider_display_name = table.Column<string>(type: "text", nullable: true),
                user_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_logins", x => new { x.login_provider, x.provider_key });
                table.ForeignKey(
                    name: "fk_user_logins_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "access",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "user_passkeys",
            schema: "access",
            columns: table => new
            {
                credential_id = table.Column<byte[]>(type: "bytea", maxLength: 1024, nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                data = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_passkeys", x => x.credential_id);
                table.ForeignKey(
                    name: "fk_user_passkeys_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "access",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "user_roles",
            schema: "access",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                role_id = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_roles", x => new { x.user_id, x.role_id });
                table.ForeignKey(
                    name: "fk_user_roles_roles_role_id",
                    column: x => x.role_id,
                    principalSchema: "access",
                    principalTable: "roles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_user_roles_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "access",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "user_tokens",
            schema: "access",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                login_provider = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                value = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_user_tokens", x => new { x.user_id, x.login_provider, x.name });
                table.ForeignKey(
                    name: "fk_user_tokens_users_user_id",
                    column: x => x.user_id,
                    principalSchema: "access",
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "vehicles",
            schema: "vehicles",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                brand_model_id = table.Column<Guid>(type: "uuid", nullable: true),
                vehicle_identification_number = table.Column<string>(type: "character varying(17)", maxLength: 17, nullable: true, collation: "ci"),
                registration_number = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: true, collation: "ci"),
                date_of_manufacture = table.Column<DateOnly>(type: "date", nullable: true),
                fuel_type_id = table.Column<Guid>(type: "uuid", nullable: true),
                gearbox_type_id = table.Column<Guid>(type: "uuid", nullable: true),
                drive_type_id = table.Column<Guid>(type: "uuid", nullable: true),
                engine_capacity = table.Column<int>(type: "integer", nullable: true),
                engine_horse_power = table.Column<int>(type: "integer", nullable: true),
                description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true, collation: "ci"),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: true),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                version = table.Column<int>(type: "integer", nullable: false),
                deactivated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_vehicles", x => x.id);
                table.ForeignKey(
                    name: "fk_vehicles_brand_models_brand_model_id",
                    column: x => x.brand_model_id,
                    principalSchema: "vehicles",
                    principalTable: "brand_models",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_vehicles_brands_brand_id",
                    column: x => x.brand_id,
                    principalSchema: "vehicles",
                    principalTable: "brands",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_vehicles_customers_customer_id",
                    column: x => x.customer_id,
                    principalSchema: "vehicles",
                    principalTable: "customers",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_vehicles_drive_types_drive_type_id",
                    column: x => x.drive_type_id,
                    principalSchema: "vehicles",
                    principalTable: "drive_types",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_vehicles_fuel_types_fuel_type_id",
                    column: x => x.fuel_type_id,
                    principalSchema: "vehicles",
                    principalTable: "fuel_types",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_vehicles_gearbox_types_gearbox_type_id",
                    column: x => x.gearbox_type_id,
                    principalSchema: "vehicles",
                    principalTable: "gearbox_types",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_brand_models_brand_id_name",
            schema: "vehicles",
            table: "brand_models",
            columns: new[] { "brand_id", "name" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_brands_name",
            schema: "vehicles",
            table: "brands",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_customers_user_id",
            schema: "vehicles",
            table: "customers",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_drive_types_name",
            schema: "vehicles",
            table: "drive_types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_fuel_types_name",
            schema: "vehicles",
            table: "fuel_types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_gearbox_types_name",
            schema: "vehicles",
            table: "gearbox_types",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_role_claims_role_id",
            schema: "access",
            table: "role_claims",
            column: "role_id");

        migrationBuilder.CreateIndex(
            name: "ix_roles_normalized_name",
            schema: "access",
            table: "roles",
            column: "normalized_name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_user_claims_user_id",
            schema: "access",
            table: "user_claims",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_user_logins_user_id",
            schema: "access",
            table: "user_logins",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_user_passkeys_user_id",
            schema: "access",
            table: "user_passkeys",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "ix_user_roles_role_id",
            schema: "access",
            table: "user_roles",
            column: "role_id");

        migrationBuilder.CreateIndex(
            name: "ix_users_normalized_email",
            schema: "access",
            table: "users",
            column: "normalized_email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_users_normalized_user_name",
            schema: "access",
            table: "users",
            column: "normalized_user_name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_vehicles_brand_id",
            schema: "vehicles",
            table: "vehicles",
            column: "brand_id");

        migrationBuilder.CreateIndex(
            name: "ix_vehicles_brand_model_id",
            schema: "vehicles",
            table: "vehicles",
            column: "brand_model_id");

        migrationBuilder.CreateIndex(
            name: "ix_vehicles_customer_id",
            schema: "vehicles",
            table: "vehicles",
            column: "customer_id");

        migrationBuilder.CreateIndex(
            name: "ix_vehicles_drive_type_id",
            schema: "vehicles",
            table: "vehicles",
            column: "drive_type_id");

        migrationBuilder.CreateIndex(
            name: "ix_vehicles_fuel_type_id",
            schema: "vehicles",
            table: "vehicles",
            column: "fuel_type_id");

        migrationBuilder.CreateIndex(
            name: "ix_vehicles_gearbox_type_id",
            schema: "vehicles",
            table: "vehicles",
            column: "gearbox_type_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "garages",
            schema: "settings");

        migrationBuilder.DropTable(
            name: "role_claims",
            schema: "access");

        migrationBuilder.DropTable(
            name: "user_claims",
            schema: "access");

        migrationBuilder.DropTable(
            name: "user_logins",
            schema: "access");

        migrationBuilder.DropTable(
            name: "user_passkeys",
            schema: "access");

        migrationBuilder.DropTable(
            name: "user_roles",
            schema: "access");

        migrationBuilder.DropTable(
            name: "user_tokens",
            schema: "access");

        migrationBuilder.DropTable(
            name: "vehicles",
            schema: "vehicles");

        migrationBuilder.DropTable(
            name: "roles",
            schema: "access");

        migrationBuilder.DropTable(
            name: "brand_models",
            schema: "vehicles");

        migrationBuilder.DropTable(
            name: "customers",
            schema: "vehicles");

        migrationBuilder.DropTable(
            name: "drive_types",
            schema: "vehicles");

        migrationBuilder.DropTable(
            name: "fuel_types",
            schema: "vehicles");

        migrationBuilder.DropTable(
            name: "gearbox_types",
            schema: "vehicles");

        migrationBuilder.DropTable(
            name: "brands",
            schema: "vehicles");

        migrationBuilder.DropTable(
            name: "users",
            schema: "access");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:CollationDefinition:ci", "und-u-ks-level2,und-u-ks-level2,icu,False")
            .OldAnnotation("Npgsql:CollationSchemasResolved", true);
    }
}
