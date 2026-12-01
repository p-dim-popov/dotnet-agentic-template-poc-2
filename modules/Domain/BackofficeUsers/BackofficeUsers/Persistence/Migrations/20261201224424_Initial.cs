using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BackofficeUsers.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261201224424_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "backoffice_users");

        migrationBuilder.CreateTable(
            name: "roles",
            schema: "backoffice_users",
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
            schema: "backoffice_users",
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
            name: "backoffice_user_role",
            schema: "backoffice_users",
            columns: table => new
            {
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                role_id = table.Column<Guid>(type: "uuid", nullable: false),
                backoffice_user_id = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_backoffice_user_role", x => new { x.user_id, x.role_id });
                table.ForeignKey(
                    name: "fk_backoffice_user_role_roles_role_id",
                    column: x => x.role_id,
                    principalSchema: "backoffice_users",
                    principalTable: "roles",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_backoffice_user_role_users_backoffice_user_id",
                    column: x => x.backoffice_user_id,
                    principalSchema: "backoffice_users",
                    principalTable: "users",
                    principalColumn: "id");
            });

        migrationBuilder.CreateIndex(
            name: "ix_backoffice_user_role_backoffice_user_id",
            schema: "backoffice_users",
            table: "backoffice_user_role",
            column: "backoffice_user_id");

        migrationBuilder.CreateIndex(
            name: "ix_backoffice_user_role_role_id",
            schema: "backoffice_users",
            table: "backoffice_user_role",
            column: "role_id");

        migrationBuilder.CreateIndex(
            name: "ix_roles_name",
            schema: "backoffice_users",
            table: "roles",
            column: "name",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "backoffice_user_role",
            schema: "backoffice_users");

        migrationBuilder.DropTable(
            name: "roles",
            schema: "backoffice_users");

        migrationBuilder.DropTable(
            name: "users",
            schema: "backoffice_users");
    }
}
