using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PBank.Migrations
{
    /// <inheritdoc />
    public partial class SupportReply : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "RepliedAt",
                table: "SupportTickets",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RepliedByUserId",
                table: "SupportTickets",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reply",
                table: "SupportTickets",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RepliedAt",
                table: "SupportTickets");

            migrationBuilder.DropColumn(
                name: "RepliedByUserId",
                table: "SupportTickets");

            migrationBuilder.DropColumn(
                name: "Reply",
                table: "SupportTickets");
        }
    }
}
