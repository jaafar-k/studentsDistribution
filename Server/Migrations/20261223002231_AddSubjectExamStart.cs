using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentsDistribution.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddSubjectExamStart : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ExamStart",
                table: "Subjects",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExamStart",
                table: "Subjects");
        }
    }
}
