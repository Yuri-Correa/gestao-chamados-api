using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestaoChamados.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddClientDocumentToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClientDocumentNumber",
                table: "Users",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ClientDocumentType",
                table: "Users",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrganizationName",
                table: "Users",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_ClientDocumentNumber",
                table: "Users",
                column: "ClientDocumentNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_ClientDocumentNumber",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ClientDocumentNumber",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ClientDocumentType",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "OrganizationName",
                table: "Users");
        }
    }
}
