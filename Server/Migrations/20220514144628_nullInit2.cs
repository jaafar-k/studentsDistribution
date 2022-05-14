using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentsDistribution.Server.Migrations
{
    public partial class nullInit2 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Rooms_Subjects_Subjectid",
                table: "Rooms");

            migrationBuilder.AlterColumn<int>(
                name: "Subjectid",
                table: "Rooms",
                type: "INTEGER",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AddForeignKey(
                name: "FK_Rooms_Subjects_Subjectid",
                table: "Rooms",
                column: "Subjectid",
                principalTable: "Subjects",
                principalColumn: "id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Rooms_Subjects_Subjectid",
                table: "Rooms");

            migrationBuilder.AlterColumn<int>(
                name: "Subjectid",
                table: "Rooms",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Rooms_Subjects_Subjectid",
                table: "Rooms",
                column: "Subjectid",
                principalTable: "Subjects",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
