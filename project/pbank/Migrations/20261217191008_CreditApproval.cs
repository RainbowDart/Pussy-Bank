using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PBank.Migrations
{
    /// <inheritdoc />
    public partial class CreditApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ApprovedAmount",
                table: "Credits",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "Credits",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ApprovedByUserId",
                table: "Credits",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ApprovedRate",
                table: "Credits",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "ApprovedTermMonths",
                table: "Credits",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RejectReason",
                table: "Credits",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RequestedAmount",
                table: "Credits",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "RequestedRate",
                table: "Credits",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "RequestedTermMonths",
                table: "Credits",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApprovedAmount",
                table: "Credits");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "Credits");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "Credits");

            migrationBuilder.DropColumn(
                name: "ApprovedRate",
                table: "Credits");

            migrationBuilder.DropColumn(
                name: "ApprovedTermMonths",
                table: "Credits");

            migrationBuilder.DropColumn(
                name: "RejectReason",
                table: "Credits");

            migrationBuilder.DropColumn(
                name: "RequestedAmount",
                table: "Credits");

            migrationBuilder.DropColumn(
                name: "RequestedRate",
                table: "Credits");

            migrationBuilder.DropColumn(
                name: "RequestedTermMonths",
                table: "Credits");
        }
    }
}
