using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBookkeepingItemAndUpdateBookkeepingTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "IsDeductible",
                table: "Bookkeepings",
                newName: "HasDeductibleItems");

            migrationBuilder.AddColumn<int>(
                name: "NumberOfItems",
                table: "Bookkeepings",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BookkeepingItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookkeepingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsDeductible = table.Column<bool>(type: "bit", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookkeepingItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookkeepingItems_Bookkeepings_BookkeepingId",
                        column: x => x.BookkeepingId,
                        principalTable: "Bookkeepings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bookkeepings_HasDeductibleItems",
                table: "Bookkeepings",
                column: "HasDeductibleItems",
                filter: "[HasDeductibleItems] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BookkeepingItems_BookkeepingId",
                table: "BookkeepingItems",
                column: "BookkeepingId");

            migrationBuilder.CreateIndex(
                name: "IX_BookkeepingItems_IsDeductible",
                table: "BookkeepingItems",
                column: "IsDeductible",
                filter: "[IsDeductible] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BookkeepingItems");

            migrationBuilder.DropIndex(
                name: "IX_Bookkeepings_HasDeductibleItems",
                table: "Bookkeepings");

            migrationBuilder.DropColumn(
                name: "NumberOfItems",
                table: "Bookkeepings");

            migrationBuilder.RenameColumn(
                name: "HasDeductibleItems",
                table: "Bookkeepings",
                newName: "IsDeductible");
        }
    }
}
