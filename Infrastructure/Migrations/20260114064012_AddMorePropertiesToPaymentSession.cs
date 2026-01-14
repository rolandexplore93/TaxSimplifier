using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMorePropertiesToPaymentSession : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TotalAmount",
                table: "PaymentSessions",
                newName: "FinalAmount");

            migrationBuilder.AddColumn<string>(
                name: "CouponCode",
                table: "PaymentSessions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountAmount",
                table: "PaymentSessions",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ExpectedAmount",
                table: "PaymentSessions",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "InstallmentNumber",
                table: "PaymentSessions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSessions_CouponCode",
                table: "PaymentSessions",
                column: "CouponCode",
                filter: "[CouponCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSessions_SubscriptionId_InstallmentNumber",
                table: "PaymentSessions",
                columns: new[] { "SubscriptionId", "InstallmentNumber" },
                filter: "[SubscriptionId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PaymentSessions_CouponCode",
                table: "PaymentSessions");

            migrationBuilder.DropIndex(
                name: "IX_PaymentSessions_SubscriptionId_InstallmentNumber",
                table: "PaymentSessions");

            migrationBuilder.DropColumn(
                name: "CouponCode",
                table: "PaymentSessions");

            migrationBuilder.DropColumn(
                name: "DiscountAmount",
                table: "PaymentSessions");

            migrationBuilder.DropColumn(
                name: "ExpectedAmount",
                table: "PaymentSessions");

            migrationBuilder.DropColumn(
                name: "InstallmentNumber",
                table: "PaymentSessions");

            migrationBuilder.RenameColumn(
                name: "FinalAmount",
                table: "PaymentSessions",
                newName: "TotalAmount");
        }
    }
}
