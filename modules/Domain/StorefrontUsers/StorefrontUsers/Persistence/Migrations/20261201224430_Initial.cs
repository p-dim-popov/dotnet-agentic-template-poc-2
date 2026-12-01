using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StorefrontUsers.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261201224430_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "storefront_users");

        migrationBuilder.CreateTable(
            name: "roles",
            schema: "storefront_users",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                permissions = table.Column<List<string>>(type: "text[]", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_roles", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "users",
            schema: "storefront_users",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_users", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "storefront_user_role",
            schema: "storefront_users",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                role_id = table.Column<Guid>(type: "uuid", nullable: false),
                storefront_user_id = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_storefront_user_role", x => new { x.user_id, x.role_id });
                table.ForeignKey(
                    name: "fk_storefront_user_role_roles_role_id",
                    column: x => x.role_id,
                    principalSchema: "storefront_users",
                    principalTable: "roles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_storefront_user_role_users_storefront_user_id",
                    column: x => x.storefront_user_id,
                    principalSchema: "storefront_users",
                    principalTable: "users",
                    principalColumn: "id");
            });

        migrationBuilder.CreateIndex(
            name: "ix_roles_name",
            schema: "storefront_users",
            table: "roles",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_storefront_user_role_role_id",
            schema: "storefront_users",
            table: "storefront_user_role",
            column: "role_id");

        migrationBuilder.CreateIndex(
            name: "ix_storefront_user_role_storefront_user_id",
            schema: "storefront_users",
            table: "storefront_user_role",
            column: "storefront_user_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "storefront_user_role",
            schema: "storefront_users");

        migrationBuilder.DropTable(
            name: "roles",
            schema: "storefront_users");

        migrationBuilder.DropTable(
            name: "users",
            schema: "storefront_users");
    }
}
