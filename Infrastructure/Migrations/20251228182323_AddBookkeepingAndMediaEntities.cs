using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBookkeepingAndMediaEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Bookkeepings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaxFilingCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookkeepingType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SubtotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    VATAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false, defaultValue: "NGN"),
                    TransactionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsFileUploaded = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SourceOfIncome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CountryOfIncomeSource = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ConversionRate = table.Column<decimal>(type: "decimal(18,6)", nullable: true),
                    IsDeductible = table.Column<bool>(type: "bit", nullable: true),
                    IsReconciled = table.Column<bool>(type: "bit", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bookkeepings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Media",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FileType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BookkeepingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsFileDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UploadedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    FileSizeInBytes = table.Column<long>(type: "bigint", nullable: true),
                    StorageProvider = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CloudinaryPublicId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Media", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bookkeepings_BookkeepingType",
                table: "Bookkeepings",
                column: "BookkeepingType");

            migrationBuilder.CreateIndex(
                name: "IX_Bookkeepings_IsReconciled",
                table: "Bookkeepings",
                column: "IsReconciled",
                filter: "[IsReconciled] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Bookkeepings_TaxFilingCaseId",
                table: "Bookkeepings",
                column: "TaxFilingCaseId");

            migrationBuilder.CreateIndex(
                name: "IX_Bookkeepings_TaxFilingCaseId_BookkeepingType",
                table: "Bookkeepings",
                columns: new[] { "TaxFilingCaseId", "BookkeepingType" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookkeepings_TransactionDate",
                table: "Bookkeepings",
                column: "TransactionDate");

            migrationBuilder.CreateIndex(
                name: "IX_Bookkeepings_UserId",
                table: "Bookkeepings",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Bookkeepings_UserId_TaxFilingCaseId",
                table: "Bookkeepings",
                columns: new[] { "UserId", "TaxFilingCaseId" });

            migrationBuilder.CreateIndex(
                name: "IX_Media_BookkeepingId",
                table: "Media",
                column: "BookkeepingId");

            migrationBuilder.CreateIndex(
                name: "IX_Media_BookkeepingId_IsFileDeleted",
                table: "Media",
                columns: new[] { "BookkeepingId", "IsFileDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_Media_CreatedAt",
                table: "Media",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Media_IsFileDeleted",
                table: "Media",
                column: "IsFileDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_Media_UploadedByUserId",
                table: "Media",
                column: "UploadedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Bookkeepings");

            migrationBuilder.DropTable(
                name: "Media");
        }
    }
}
