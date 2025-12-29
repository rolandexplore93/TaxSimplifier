using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBankStatementTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BankStatements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaxFilingCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    BankName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AccountNumberLast4 = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    FileUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FileType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    FileSizeInBytes = table.Column<long>(type: "bigint", nullable: false),
                    CloudinaryPublicId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    StorageProvider = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Cloudinary"),
                    IsFileDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsReconciled = table.Column<bool>(type: "bit", nullable: true),
                    ReconciledBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReconciledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReconciliationNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UploadedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BankStatements", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BankStatements_IsReconciled",
                table: "BankStatements",
                column: "IsReconciled",
                filter: "[IsReconciled] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatements_ReconciledBy",
                table: "BankStatements",
                column: "ReconciledBy",
                filter: "[ReconciledBy] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatements_TaxFilingCaseId",
                table: "BankStatements",
                column: "TaxFilingCaseId");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatements_TaxFilingCaseId_Year_Month",
                table: "BankStatements",
                columns: new[] { "TaxFilingCaseId", "Year", "Month" },
                unique: true,
                filter: "[IsFileDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatements_UserId",
                table: "BankStatements",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_BankStatements_UserId_IsReconciled",
                table: "BankStatements",
                columns: new[] { "UserId", "IsReconciled" });

            migrationBuilder.CreateIndex(
                name: "IX_BankStatements_Year_Month",
                table: "BankStatements",
                columns: new[] { "Year", "Month" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BankStatements");
        }
    }
}
