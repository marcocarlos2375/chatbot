using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WS.Schatbot.Service.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddDepartmentAndTicketAssignment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Department",
                table: "TUser",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedDepartment",
                table: "TTicket",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedToEmail",
                table: "TTicket",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Department",
                table: "TUser");

            migrationBuilder.DropColumn(
                name: "AssignedDepartment",
                table: "TTicket");

            migrationBuilder.DropColumn(
                name: "AssignedToEmail",
                table: "TTicket");
        }
    }
}
