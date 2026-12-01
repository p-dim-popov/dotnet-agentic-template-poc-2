using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CatalogInventory.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261201223543_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "catalog_inventory");

        migrationBuilder.CreateTable(
            name: "stock_items",
            schema: "catalog_inventory",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                on_hand = table.Column<int>(type: "integer", nullable: false),
                reserved = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_stock_items", x => x.id);
                table.ForeignKey(
                    name: "fk_stock_items_products_product_id",
                    column: x => x.product_id,
                    principalSchema: "catalog",
                    principalTable: "products",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "stock_reservation",
            schema: "catalog_inventory",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                stock_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                order_id = table.Column<Guid>(type: "uuid", nullable: false),
                quantity = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_stock_reservation", x => x.id);
                table.ForeignKey(
                    name: "fk_stock_reservation_stock_items_stock_item_id",
                    column: x => x.stock_item_id,
                    principalSchema: "catalog_inventory",
                    principalTable: "stock_items",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_stock_items_product_id",
            schema: "catalog_inventory",
            table: "stock_items",
            column: "product_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_stock_reservation_order_id",
            schema: "catalog_inventory",
            table: "stock_reservation",
            column: "order_id");

        migrationBuilder.CreateIndex(
            name: "ix_stock_reservation_stock_item_id",
            schema: "catalog_inventory",
            table: "stock_reservation",
            column: "stock_item_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "stock_reservation",
            schema: "catalog_inventory");

        migrationBuilder.DropTable(
            name: "stock_items",
            schema: "catalog_inventory");
    }
}
