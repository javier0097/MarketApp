using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketApp.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SaleId",
                table: "InventoryMovements",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Sales",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PaymentMethod = table.Column<int>(type: "INTEGER", nullable: true),
                    PaidAmount = table.Column<int>(type: "INTEGER", nullable: true),
                    Note = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sales", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryMovements_SaleId",
                table: "InventoryMovements",
                column: "SaleId");

            migrationBuilder.AddForeignKey(
                name: "FK_InventoryMovements_Sales_SaleId",
                table: "InventoryMovements",
                column: "SaleId",
                principalTable: "Sales",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // The store's earlier version grouped a sale's outbounds (Type 2) under the note "Venta #N".
            // Each N becomes a sale with that Id; the notes are kept. "Fraccionado #N" groups are not sales.
            const string earlierSale = "Type = 2 AND Note GLOB 'Venta #[0-9]*' AND substr(Note, 8) NOT GLOB '*[^0-9]*'";

            migrationBuilder.Sql(
                $"INSERT INTO Sales (Id) SELECT DISTINCT CAST(substr(Note, 8) AS INTEGER) FROM InventoryMovements WHERE {earlierSale};");

            migrationBuilder.Sql(
                $"UPDATE InventoryMovements SET SaleId = CAST(substr(Note, 8) AS INTEGER) WHERE {earlierSale};");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // SQLite drops the foreign key by rebuilding the table at the end of the migration, so it still
            // holds when Sales is dropped. The notes keep which sale each outbound belonged to.
            migrationBuilder.Sql("UPDATE InventoryMovements SET SaleId = NULL;");

            migrationBuilder.DropForeignKey(
                name: "FK_InventoryMovements_Sales_SaleId",
                table: "InventoryMovements");

            migrationBuilder.DropTable(
                name: "Sales");

            migrationBuilder.DropIndex(
                name: "IX_InventoryMovements_SaleId",
                table: "InventoryMovements");

            migrationBuilder.DropColumn(
                name: "SaleId",
                table: "InventoryMovements");
        }
    }
}
