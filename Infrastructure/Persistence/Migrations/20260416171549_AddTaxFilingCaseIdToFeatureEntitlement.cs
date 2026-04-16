using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTaxFilingCaseIdToFeatureEntitlement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TaxFilingCaseId",
                table: "FeatureEntitlements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeatureEntitlements_TaxFilingCaseId",
                table: "FeatureEntitlements",
                column: "TaxFilingCaseId",
                filter: "[TaxFilingCaseId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FeatureEntitlements_TaxFilingCaseId",
                table: "FeatureEntitlements");

            migrationBuilder.DropColumn(
                name: "TaxFilingCaseId",
                table: "FeatureEntitlements");
        }
    }
}
