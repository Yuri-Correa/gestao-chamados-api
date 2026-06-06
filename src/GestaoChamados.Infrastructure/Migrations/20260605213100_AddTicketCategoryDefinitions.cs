using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestaoChamados.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketCategoryDefinitions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CategoryItemId",
                table: "Tickets",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TicketCategoryDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    DefaultPriority = table.Column<int>(type: "integer", nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TicketCategoryDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TicketCategoryDefinitions_TicketCategoryDefinitions_ParentId",
                        column: x => x.ParentId,
                        principalTable: "TicketCategoryDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_CategoryItemId",
                table: "Tickets",
                column: "CategoryItemId");

            migrationBuilder.CreateIndex(
                name: "IX_TicketCategoryDefinitions_ParentId_SortOrder",
                table: "TicketCategoryDefinitions",
                columns: new[] { "ParentId", "SortOrder" });

            migrationBuilder.AddForeignKey(
                name: "FK_Tickets_TicketCategoryDefinitions_CategoryItemId",
                table: "Tickets",
                column: "CategoryItemId",
                principalTable: "TicketCategoryDefinitions",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tickets_TicketCategoryDefinitions_CategoryItemId",
                table: "Tickets");

            migrationBuilder.DropTable(
                name: "TicketCategoryDefinitions");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_CategoryItemId",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "CategoryItemId",
                table: "Tickets");
        }
    }
}
