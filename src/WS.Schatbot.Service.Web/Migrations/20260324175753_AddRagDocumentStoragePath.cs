using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WS.Schatbot.Service.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddRagDocumentStoragePath : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StoragePath",
                table: "TRagDocument",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StoragePath",
                table: "TRagDocument");
        }
    }
}
