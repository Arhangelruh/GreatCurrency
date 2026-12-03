using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GreatCurrency.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddCNY : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "CNYBuyRate",
                table: "Currency",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "CNYSellRate",
                table: "Currency",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "CNYBuyRate",
                table: "CSCurrencies",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "CNYSellRate",
                table: "CSCurrencies",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "CNYBuyRate",
                table: "BestCurrency",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "CNYSellRate",
                table: "BestCurrency",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CNYBuyRate",
                table: "Currency");

            migrationBuilder.DropColumn(
                name: "CNYSellRate",
                table: "Currency");

            migrationBuilder.DropColumn(
                name: "CNYBuyRate",
                table: "CSCurrencies");

            migrationBuilder.DropColumn(
                name: "CNYSellRate",
                table: "CSCurrencies");

            migrationBuilder.DropColumn(
                name: "CNYBuyRate",
                table: "BestCurrency");

            migrationBuilder.DropColumn(
                name: "CNYSellRate",
                table: "BestCurrency");
        }
    }
}
