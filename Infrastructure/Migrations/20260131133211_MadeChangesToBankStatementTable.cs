using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MadeChangesToBankStatementTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BankStatements_TaxFilingCaseId_Year_Month",
                table: "BankStatements");

            migrationBuilder.DropColumn(
                name: "AccountNumberLast4",
                table: "BankStatements");

            migrationBuilder.DropColumn(
                name: "FileSizeInBytes",
                table: "BankStatements");

            migrationBuilder.DropColumn(
                name: "IsFileDeleted",
                table: "BankStatements");

            migrationBuilder.DropColumn(
                name: "ReconciliationNotes",
                table: "BankStatements");

            migrationBuilder.RenameColumn(
                name: "OriginalFileName",
                table: "BankStatements",
                newName: "FileName");

            migrationBuilder.AlterColumn<string>(
                name: "Month",
                table: "BankStatements",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "AccountNumber",
                table: "BankStatements",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BankStatements_TaxFilingCaseId_Account_Year_Month",
                table: "BankStatements",
                columns: new[] { "TaxFilingCaseId", "AccountNumber", "Year", "Month" },
                unique: true,
                filter: "[AccountNumber] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BankStatements_TaxFilingCaseId_Account_Year_Month",
                table: "BankStatements");

            migrationBuilder.DropColumn(
                name: "AccountNumber",
                table: "BankStatements");

            migrationBuilder.RenameColumn(
                name: "FileName",
                table: "BankStatements",
                newName: "OriginalFileName");

            migrationBuilder.AlterColumn<int>(
                name: "Month",
                table: "BankStatements",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<string>(
                name: "AccountNumberLast4",
                table: "BankStatements",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "FileSizeInBytes",
                table: "BankStatements",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "IsFileDeleted",
                table: "BankStatements",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ReconciliationNotes",
                table: "BankStatements",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BankStatements_TaxFilingCaseId_Year_Month",
                table: "BankStatements",
                columns: new[] { "TaxFilingCaseId", "Year", "Month" },
                unique: true,
                filter: "[IsFileDeleted] = 0");
        }
    }
}
