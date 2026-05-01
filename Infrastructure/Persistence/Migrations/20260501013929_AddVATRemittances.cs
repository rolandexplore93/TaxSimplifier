using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVATRemittances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VATRemittances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaxYear = table.Column<int>(type: "int", nullable: false),
                    TaxFilingCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VatMonth = table.Column<int>(type: "int", nullable: false),
                    VATRemittanceStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "NotStarted"),
                    RemittanceDeadline = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FMTProcessingCutOff = table.Column<DateTime>(type: "datetime2", nullable: false),
                    WarningThresholdDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VATRemittances", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VATRemittances_CaseId_Year_Month_Unique",
                table: "VATRemittances",
                columns: new[] { "TaxFilingCaseId", "TaxYear", "VatMonth" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VATRemittances_Status",
                table: "VATRemittances",
                column: "VATRemittanceStatus");

            migrationBuilder.CreateIndex(
                name: "IX_VATRemittances_TaxFilingCaseId",
                table: "VATRemittances",
                column: "TaxFilingCaseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VATRemittances");
        }
    }
}
