using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentMethodAndVendorToBookkeeping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PaymentMethod",
                table: "Bookkeepings",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Vendor",
                table: "Bookkeepings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_TaxFilingCases_FMTClasses_FMTClassId",
                table: "TaxFilingCases",
                column: "FMTClassId",
                principalTable: "FMTClasses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TaxFilingCases_Subscriptions_SubscriptionId",
                table: "TaxFilingCases",
                column: "SubscriptionId",
                principalTable: "Subscriptions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TaxFilingCases_FMTClasses_FMTClassId",
                table: "TaxFilingCases");

            migrationBuilder.DropForeignKey(
                name: "FK_TaxFilingCases_Subscriptions_SubscriptionId",
                table: "TaxFilingCases");

            migrationBuilder.DropColumn(
                name: "PaymentMethod",
                table: "Bookkeepings");

            migrationBuilder.DropColumn(
                name: "Vendor",
                table: "Bookkeepings");
        }
    }
}
