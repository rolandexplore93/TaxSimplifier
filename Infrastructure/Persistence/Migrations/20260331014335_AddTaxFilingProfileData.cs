using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTaxFilingProfileData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TaxFilingProfileData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaxFilingCaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NIN = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    TIN = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CACRegistrationNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    State = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Country = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ZipCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxFilingProfileData", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingProfileData_TaxFilingCaseId_Unique",
                table: "TaxFilingProfileData",
                column: "TaxFilingCaseId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingProfileData_UserId",
                table: "TaxFilingProfileData",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TaxFilingProfileData");
        }
    }
}
