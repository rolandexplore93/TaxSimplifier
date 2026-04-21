using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveTinCaCNinBvnFieldsFromTaxFilingCase : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TaxFilingCases_TIN",
                table: "TaxFilingCases");

            migrationBuilder.DropColumn(
                name: "BVN",
                table: "TaxFilingCases");

            migrationBuilder.DropColumn(
                name: "CACNo",
                table: "TaxFilingCases");

            migrationBuilder.DropColumn(
                name: "NIN",
                table: "TaxFilingCases");

            migrationBuilder.DropColumn(
                name: "TIN",
                table: "TaxFilingCases");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BVN",
                table: "TaxFilingCases",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CACNo",
                table: "TaxFilingCases",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NIN",
                table: "TaxFilingCases",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TIN",
                table: "TaxFilingCases",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingCases_TIN",
                table: "TaxFilingCases",
                column: "TIN");
        }
    }
}
