using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace APQPDashboard.Migrations
{

    public partial class AddMissingTablesAndColumns : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_APQPProjects_Customers_CustomerId",
                table: "APQPProjects");

            migrationBuilder.AddForeignKey(
                name: "FK_APQPProjects_Customers_CustomerId",
                table: "APQPProjects",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "CustomerId",
                onDelete: ReferentialAction.Cascade);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_APQPProjects_Customers_CustomerId",
                table: "APQPProjects");

            migrationBuilder.AddForeignKey(
                name: "FK_APQPProjects_Customers_CustomerId",
                table: "APQPProjects",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "CustomerId");
        }
    }
}
