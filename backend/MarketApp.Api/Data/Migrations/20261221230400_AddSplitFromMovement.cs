using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketApp.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSplitFromMovement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SplitFromMovementId",
                table: "InventoryMovements",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryMovements_SplitFromMovementId",
                table: "InventoryMovements",
                column: "SplitFromMovementId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_InventoryMovements_InventoryMovements_SplitFromMovementId",
                table: "InventoryMovements",
                column: "SplitFromMovementId",
                principalTable: "InventoryMovements",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // The store's earlier version paired the outbound (Type 2) and the inbound (Type 1) of a split
            // under the note "Fraccionado #N". Each inbound is linked to the outbound with its note; the notes are kept.
            const string earlierSplit = "Note GLOB 'Fraccionado #[0-9]*' AND substr(Note, 14) NOT GLOB '*[^0-9]*'";

            migrationBuilder.Sql(
                $"""
                UPDATE InventoryMovements AS Units
                SET SplitFromMovementId =
                    (SELECT Packages.Id FROM InventoryMovements AS Packages WHERE Packages.Type = 2 AND Packages.Note = Units.Note)
                WHERE Units.Type = 1 AND {earlierSplit};
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InventoryMovements_InventoryMovements_SplitFromMovementId",
                table: "InventoryMovements");

            migrationBuilder.DropIndex(
                name: "IX_InventoryMovements_SplitFromMovementId",
                table: "InventoryMovements");

            migrationBuilder.DropColumn(
                name: "SplitFromMovementId",
                table: "InventoryMovements");
        }
    }
}
