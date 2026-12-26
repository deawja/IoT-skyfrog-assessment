using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Learn_IoT.Migrations
{
    /// <inheritdoc />
    public partial class CampMaterials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SlidesUrl",
                table: "CampSessions",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceCodeUrl",
                table: "ActivityRounds",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SlidesUrl",
                table: "CampSessions");

            migrationBuilder.DropColumn(
                name: "SourceCodeUrl",
                table: "ActivityRounds");
        }
    }
}
