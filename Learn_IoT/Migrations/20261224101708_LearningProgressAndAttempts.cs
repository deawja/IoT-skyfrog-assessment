using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Learn_IoT.Migrations
{
    /// <inheritdoc />
    public partial class LearningProgressAndAttempts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Submissions_StudentId",
                table: "Submissions");

            migrationBuilder.DropIndex(
                name: "IX_Lessons_CourseId_Position",
                table: "Lessons");

            migrationBuilder.DropIndex(
                name: "IX_Exercises_LessonId_Position",
                table: "Exercises");

            migrationBuilder.AddColumn<int>(
                name: "AttemptNumber",
                table: "Submissions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Lessons",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Exercises",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Courses",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.Sql("""
                WITH attempts AS (
                    SELECT AttemptNumber, ROW_NUMBER() OVER (
                        PARTITION BY StudentId, ExerciseId ORDER BY SubmittedAt, Id
                    ) AS SequenceNumber
                    FROM Submissions
                )
                UPDATE attempts SET AttemptNumber = SequenceNumber;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_StudentId_ExerciseId_AttemptNumber",
                table: "Submissions",
                columns: new[] { "StudentId", "ExerciseId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_CourseId_Position",
                table: "Lessons",
                columns: new[] { "CourseId", "Position" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_LessonId_Position",
                table: "Exercises",
                columns: new[] { "LessonId", "Position" },
                unique: true,
                filter: "[IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Submissions_StudentId_ExerciseId_AttemptNumber",
                table: "Submissions");

            migrationBuilder.DropIndex(
                name: "IX_Lessons_CourseId_Position",
                table: "Lessons");

            migrationBuilder.DropIndex(
                name: "IX_Exercises_LessonId_Position",
                table: "Exercises");

            migrationBuilder.DropColumn(
                name: "AttemptNumber",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Lessons");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Exercises");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Courses");

            migrationBuilder.CreateIndex(
                name: "IX_Submissions_StudentId",
                table: "Submissions",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_CourseId_Position",
                table: "Lessons",
                columns: new[] { "CourseId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_LessonId_Position",
                table: "Exercises",
                columns: new[] { "LessonId", "Position" },
                unique: true);
        }
    }
}
