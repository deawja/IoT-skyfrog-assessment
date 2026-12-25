using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Learn_IoT.Migrations
{
    /// <inheritdoc />
    public partial class DailyCampSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ClosedAt",
                table: "CampSessions",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "OpenedAt",
                table: "CampSessions",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "SessionDate",
                table: "CampSessions",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "CampSessions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Title",
                table: "CampSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CampSessions_SessionDate",
                table: "CampSessions",
                column: "SessionDate");

            migrationBuilder.CreateIndex(
                name: "IX_CampSessions_Status",
                table: "CampSessions",
                column: "Status",
                unique: true,
                filter: "[Status] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CampSessions_SessionDate",
                table: "CampSessions");

            migrationBuilder.DropIndex(
                name: "IX_CampSessions_Status",
                table: "CampSessions");

            migrationBuilder.DropColumn(
                name: "ClosedAt",
                table: "CampSessions");

            migrationBuilder.DropColumn(
                name: "OpenedAt",
                table: "CampSessions");

            migrationBuilder.DropColumn(
                name: "SessionDate",
                table: "CampSessions");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "CampSessions");

            migrationBuilder.DropColumn(
                name: "Title",
                table: "CampSessions");
        }
    }
}
