using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentSubscriptionAndTaxFilingEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FeatureEntitlements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubscriptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FeatureKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    UsageLimit = table.Column<int>(type: "int", nullable: true),
                    UsedCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    PeriodStarts = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PeriodEnd = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeatureEntitlements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PaymentSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentForService = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ServiceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ServiceIntentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SubscriptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PaymentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProviderChannel = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ProviderReference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PaymentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SubtotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    VATAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    VATRate = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    PaymentStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ErrorCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NameInitiatedWithPayment = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PaidAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentSessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SubscriptionBillings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubscriptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BillingPlan = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    AmountPaid = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    BalanceRemaining = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    NextPaymentDueAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastPaymentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BillingStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RefundedAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValue: 0m),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FreeTrialEndsAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AmountToRefund = table.Column<decimal>(type: "decimal(18,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubscriptionBillings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Subscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FMTClassId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PlanType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SubscriptionStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FreeTrialEndsAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TaxYear = table.Column<int>(type: "int", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PlanChangeFrom = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PlanChangeTo = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PlanChangeOn = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subscriptions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TaxFilingCases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InternalReferenceNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SubscriptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FMTClassId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirsReferenceNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SirsReferenceNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TaxYear = table.Column<int>(type: "int", nullable: false),
                    TaxFilingStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ClearedForTaxFiling = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TIN = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CACNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    NIN = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    BVN = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    AssignedTo = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AssignedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastUpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxFilingCases", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Transactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProviderReference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PaymentForService = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ServiceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SubscriptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ServiceIntentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TransactionType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SubtotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    VATAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PaidAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProviderPayload = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Transactions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeatureEntitlements_FeatureKey",
                table: "FeatureEntitlements",
                column: "FeatureKey");

            migrationBuilder.CreateIndex(
                name: "IX_FeatureEntitlements_IsEnabled",
                table: "FeatureEntitlements",
                column: "IsEnabled");

            migrationBuilder.CreateIndex(
                name: "IX_FeatureEntitlements_PeriodEnd",
                table: "FeatureEntitlements",
                column: "PeriodEnd",
                filter: "[PeriodEnd] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FeatureEntitlements_SubscriptionId",
                table: "FeatureEntitlements",
                column: "SubscriptionId");

            migrationBuilder.CreateIndex(
                name: "IX_FeatureEntitlements_SubscriptionId_FeatureKey_Unique",
                table: "FeatureEntitlements",
                columns: new[] { "SubscriptionId", "FeatureKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeatureEntitlements_UserId",
                table: "FeatureEntitlements",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_FeatureEntitlements_UserId_FeatureKey",
                table: "FeatureEntitlements",
                columns: new[] { "UserId", "FeatureKey" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSessions_CreatedAt",
                table: "PaymentSessions",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSessions_PaymentReference_Unique",
                table: "PaymentSessions",
                column: "PaymentReference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSessions_PaymentStatus",
                table: "PaymentSessions",
                column: "PaymentStatus");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSessions_ProviderReference",
                table: "PaymentSessions",
                column: "ProviderReference");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSessions_ServiceIntentId",
                table: "PaymentSessions",
                column: "ServiceIntentId",
                filter: "[ServiceIntentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSessions_SubscriptionId",
                table: "PaymentSessions",
                column: "SubscriptionId",
                filter: "[SubscriptionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSessions_UserId",
                table: "PaymentSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentSessions_UserId_PaymentStatus",
                table: "PaymentSessions",
                columns: new[] { "UserId", "PaymentStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionBillings_BillingStatus",
                table: "SubscriptionBillings",
                column: "BillingStatus");

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionBillings_NextPaymentDueAt",
                table: "SubscriptionBillings",
                column: "NextPaymentDueAt",
                filter: "[NextPaymentDueAt] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionBillings_SubscriptionId_Unique",
                table: "SubscriptionBillings",
                column: "SubscriptionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_EndsAt",
                table: "Subscriptions",
                column: "EndsAt");

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_FMTClassId",
                table: "Subscriptions",
                column: "FMTClassId");

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_SubscriptionStatus",
                table: "Subscriptions",
                column: "SubscriptionStatus");

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_TaxYear",
                table: "Subscriptions",
                column: "TaxYear");

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_UserId",
                table: "Subscriptions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_UserId_SubscriptionStatus",
                table: "Subscriptions",
                columns: new[] { "UserId", "SubscriptionStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_UserId_TaxYear",
                table: "Subscriptions",
                columns: new[] { "UserId", "TaxYear" });

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingCases_AssignedTo",
                table: "TaxFilingCases",
                column: "AssignedTo",
                filter: "[AssignedTo] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingCases_ClearedForTaxFiling",
                table: "TaxFilingCases",
                column: "ClearedForTaxFiling");

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingCases_FMTClassId",
                table: "TaxFilingCases",
                column: "FMTClassId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingCases_InternalReferenceNo_Unique",
                table: "TaxFilingCases",
                column: "InternalReferenceNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingCases_SubscriptionId",
                table: "TaxFilingCases",
                column: "SubscriptionId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingCases_TaxFilingStatus",
                table: "TaxFilingCases",
                column: "TaxFilingStatus");

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingCases_TaxYear",
                table: "TaxFilingCases",
                column: "TaxYear");

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingCases_TIN",
                table: "TaxFilingCases",
                column: "TIN");

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingCases_UserId",
                table: "TaxFilingCases",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingCases_UserId_TaxFilingStatus",
                table: "TaxFilingCases",
                columns: new[] { "UserId", "TaxFilingStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_TaxFilingCases_UserId_TaxYear",
                table: "TaxFilingCases",
                columns: new[] { "UserId", "TaxYear" });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_CreatedAt",
                table: "Transactions",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_PaymentSessionId",
                table: "Transactions",
                column: "PaymentSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_PaymentSessionId_TransactionType",
                table: "Transactions",
                columns: new[] { "PaymentSessionId", "TransactionType" });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_ProviderReference",
                table: "Transactions",
                column: "ProviderReference");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_ServiceIntentId",
                table: "Transactions",
                column: "ServiceIntentId",
                filter: "[ServiceIntentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_Status",
                table: "Transactions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_SubscriptionId",
                table: "Transactions",
                column: "SubscriptionId",
                filter: "[SubscriptionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_UserId",
                table: "Transactions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_UserId_Status",
                table: "Transactions",
                columns: new[] { "UserId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeatureEntitlements");

            migrationBuilder.DropTable(
                name: "PaymentSessions");

            migrationBuilder.DropTable(
                name: "SubscriptionBillings");

            migrationBuilder.DropTable(
                name: "Subscriptions");

            migrationBuilder.DropTable(
                name: "TaxFilingCases");

            migrationBuilder.DropTable(
                name: "Transactions");
        }
    }
}
