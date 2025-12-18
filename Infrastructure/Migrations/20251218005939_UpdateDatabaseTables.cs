using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDatabaseTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "IPAddress",
                table: "Waitlists",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "Waitlists",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "UserRoles",
                table: "AuditLogs",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Severity",
                table: "AuditLogs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldMaxLength: 100);

            migrationBuilder.CreateTable(
                name: "ReferralAccounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PendingBalance = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValue: 0m),
                    AvailableBalance = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValue: 0m),
                    TotalEarned = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValue: 0m),
                    TotalWithdrawn = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValue: 0m),
                    TotalReferrals = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    ActiveReferrals = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    LastCreditedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastWithdrawalAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReferralAccounts", x => x.Id);
                    table.CheckConstraint("CK_ReferralAccounts_AvailableBalance_NonNegative", "AvailableBalance >= 0");
                    table.CheckConstraint("CK_ReferralAccounts_TotalEarned_Consistent", "TotalEarned >= TotalWithdrawn");
                    table.ForeignKey(
                        name: "FK_ReferralAccounts_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReferralCodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    UsageLimit = table.Column<int>(type: "int", nullable: true),
                    TimesUsed = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReferralCodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReferralCodes_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReferralRewardTiers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RewardAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReferralRewardTiers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReferralTrackings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReferralCodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReferrerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RefereeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReferralCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AccountActivatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FirstSubscriptionAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ActivationBonusCredited = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ActivationBonusAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    ActivationBonusCreditedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TotalBonusEarned = table.Column<decimal>(type: "decimal(18,2)", nullable: false, defaultValue: 0m),
                    TotalSubscriptionCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReferralTrackings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReferralTrackings_AspNetUsers_RefereeId",
                        column: x => x.RefereeId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReferralTrackings_AspNetUsers_ReferrerId",
                        column: x => x.ReferrerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReferralTrackings_ReferralCodes_ReferralCodeId",
                        column: x => x.ReferralCodeId,
                        principalTable: "ReferralCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReferralTransactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReferralTrackingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReferrerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RefereeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TransactionType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ServiceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SubscriptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreditedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReferralTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReferralTransactions_AspNetUsers_RefereeId",
                        column: x => x.RefereeId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReferralTransactions_AspNetUsers_ReferrerId",
                        column: x => x.ReferrerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReferralTransactions_ReferralTrackings_ReferralTrackingId",
                        column: x => x.ReferralTrackingId,
                        principalTable: "ReferralTrackings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ReferralRewardTiers",
                columns: new[] { "Id", "CreatedAt", "Description", "IsActive", "RewardAmount", "ServiceType", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("019b2ef8-3d3e-722a-96bc-8ce649bd2edf"), new DateTime(2025, 12, 18, 0, 59, 39, 198, DateTimeKind.Utc).AddTicks(6975), "Bonus for Tax Returns subscription", true, 2000.00m, "TaxReturns", null },
                    { new Guid("019b2ef8-3d3e-740d-981f-d2680c65222e"), new DateTime(2025, 12, 18, 0, 59, 39, 198, DateTimeKind.Utc).AddTicks(6967), "Bonus for TIN subscription", true, 100.00m, "TIN", null },
                    { new Guid("019b2ef8-3d3e-7785-a979-298736f505e2"), new DateTime(2025, 12, 18, 0, 59, 39, 198, DateTimeKind.Utc).AddTicks(6971), "Bonus for CAC subscription", true, 1000.00m, "CAC", null },
                    { new Guid("019b2ef8-3d3e-7927-ab3e-878af337fe51"), new DateTime(2025, 12, 18, 0, 59, 39, 198, DateTimeKind.Utc).AddTicks(6957), "Bonus for referee activation", true, 100.00m, "Activation", null },
                    { new Guid("019b2ef8-3d3e-7af1-9297-ae64730b05bd"), new DateTime(2025, 12, 18, 0, 59, 39, 198, DateTimeKind.Utc).AddTicks(6962), "Bonus for NIN subscription", true, 500.00m, "NIN", null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Waitlists_CreatedOn",
                table: "Waitlists",
                column: "CreatedOn");

            migrationBuilder.CreateIndex(
                name: "IX_Waitlists_Email",
                table: "Waitlists",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralAccounts_UserId",
                table: "ReferralAccounts",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReferralCodes_Code",
                table: "ReferralCodes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReferralCodes_IsActive",
                table: "ReferralCodes",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralCodes_UserId",
                table: "ReferralCodes",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralRewardTiers_IsActive",
                table: "ReferralRewardTiers",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralRewardTiers_ServiceType",
                table: "ReferralRewardTiers",
                column: "ServiceType");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTrackings_CreatedAt",
                table: "ReferralTrackings",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTrackings_RefereeId",
                table: "ReferralTrackings",
                column: "RefereeId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTrackings_ReferralCodeId",
                table: "ReferralTrackings",
                column: "ReferralCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTrackings_ReferrerId",
                table: "ReferralTrackings",
                column: "ReferrerId");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTransactions_CreatedAt",
                table: "ReferralTransactions",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTransactions_RefereeId",
                table: "ReferralTransactions",
                column: "RefereeId");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTransactions_ReferralTrackingId",
                table: "ReferralTransactions",
                column: "ReferralTrackingId");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTransactions_ReferrerId",
                table: "ReferralTransactions",
                column: "ReferrerId");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTransactions_Status",
                table: "ReferralTransactions",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReferralAccounts");

            migrationBuilder.DropTable(
                name: "ReferralRewardTiers");

            migrationBuilder.DropTable(
                name: "ReferralTransactions");

            migrationBuilder.DropTable(
                name: "ReferralTrackings");

            migrationBuilder.DropTable(
                name: "ReferralCodes");

            migrationBuilder.DropIndex(
                name: "IX_Waitlists_CreatedOn",
                table: "Waitlists");

            migrationBuilder.DropIndex(
                name: "IX_Waitlists_Email",
                table: "Waitlists");

            migrationBuilder.AlterColumn<string>(
                name: "IPAddress",
                table: "Waitlists",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "Waitlists",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(255)",
                oldMaxLength: 255);

            migrationBuilder.AlterColumn<string>(
                name: "UserRoles",
                table: "AuditLogs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Severity",
                table: "AuditLogs",
                type: "int",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);
        }
    }
}
