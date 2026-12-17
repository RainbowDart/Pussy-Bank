using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PBank.Migrations
{
    /// <inheritdoc />
    public partial class WeeklyCashback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "WeekKey",
                table: "Cashbacks",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WeekKey",
                table: "CashbackCategories",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WeekKey",
                table: "Cashbacks");

            migrationBuilder.DropColumn(
                name: "WeekKey",
                table: "CashbackCategories");
        }
    }
}
