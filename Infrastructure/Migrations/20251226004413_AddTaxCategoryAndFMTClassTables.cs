using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTaxCategoryAndFMTClassTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TaxCategories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AddedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LastUpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FMTClasses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaxCategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaxCategoryName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TaxCategoryDescription = table.Column<string>(type: "nvarchar(100)", maxLength: 255, nullable: true),
                    ClassName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PlanName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    GrossIncomeFrom = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    GrossIncomeTo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostForFourInstallment = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostForPayOnce = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxReturnsPackageKey = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AddedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LastUpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FMTClasses", x => x.Id);
                    table.CheckConstraint("CK_FMTClasses_Cost_Installment", "CostForFourInstallment >= CostForPayOnce");
                    table.CheckConstraint("CK_FMTClasses_Cost_Positive", "CostForFourInstallment >= 0 AND CostForPayOnce >= 0");
                    table.CheckConstraint("CK_FMTClasses_GrossIncome_Range", "GrossIncomeTo > GrossIncomeFrom");
                    table.ForeignKey(
                        name: "FK_FMTClasses_TaxCategories_TaxCategoryId",
                        column: x => x.TaxCategoryId,
                        principalTable: "TaxCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FMTClasses_Category_Income",
                table: "FMTClasses",
                columns: new[] { "TaxCategoryId", "GrossIncomeFrom" });

            migrationBuilder.CreateIndex(
                name: "IX_FMTClasses_CreatedAt",
                table: "FMTClasses",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_FMTClasses_TaxCategoryId",
                table: "FMTClasses",
                column: "TaxCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_FMTClasses_TaxReturnsPackageKey",
                table: "FMTClasses",
                column: "TaxReturnsPackageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxCategories_CategoryName",
                table: "TaxCategories",
                column: "CategoryName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxCategories_CreatedAt",
                table: "TaxCategories",
                column: "CreatedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FMTClasses");

            migrationBuilder.DropTable(
                name: "TaxCategories");
        }
    }
}
