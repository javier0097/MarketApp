using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketApp.Api.Data.Migrations
{
    // The id matches the migration already applied in the store, so its prices are not multiplied again
    /// <inheritdoc />
    public partial class SalePriceInThousandths : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE Products SET SalePrice = SalePrice * 10;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // A price with a fraction of a cent loses it
            migrationBuilder.Sql("UPDATE Products SET SalePrice = SalePrice / 10;");
        }
    }
}
