using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StudentsDistribution.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddDistributionSeats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Seats",
                table: "Distributions",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Seats",
                table: "Distributions");
        }
    }
}
