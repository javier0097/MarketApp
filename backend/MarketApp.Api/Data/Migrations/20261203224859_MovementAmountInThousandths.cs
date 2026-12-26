using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketApp.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class MovementAmountInThousandths : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE InventoryMovements SET Amount = Amount * 10;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE InventoryMovements SET Amount = Amount / 10;");
        }
    }
}
