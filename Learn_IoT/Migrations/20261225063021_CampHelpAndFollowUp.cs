using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Learn_IoT.Migrations
{
    /// <inheritdoc />
    public partial class CampHelpAndFollowUp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StudentFollowUps_SessionId_StudentId",
                table: "StudentFollowUps");

            migrationBuilder.AddColumn<string>(
                name: "StudentDetails",
                table: "HelpRequests",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StudentReason",
                table: "HelpRequests",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentFollowUps_SessionId_StudentId",
                table: "StudentFollowUps",
                columns: new[] { "SessionId", "StudentId" },
                unique: true,
                filter: "[ResolvedAt] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StudentFollowUps_SessionId_StudentId",
                table: "StudentFollowUps");

            migrationBuilder.DropColumn(
                name: "StudentDetails",
                table: "HelpRequests");

            migrationBuilder.DropColumn(
                name: "StudentReason",
                table: "HelpRequests");

            migrationBuilder.CreateIndex(
                name: "IX_StudentFollowUps_SessionId_StudentId",
                table: "StudentFollowUps",
                columns: new[] { "SessionId", "StudentId" });
        }
    }
}
