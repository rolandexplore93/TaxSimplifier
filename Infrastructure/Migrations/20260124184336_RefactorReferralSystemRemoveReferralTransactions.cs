using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RefactorReferralSystemRemoveReferralTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReferralTrackings_AspNetUsers_RefereeId",
                table: "ReferralTrackings");

            migrationBuilder.DropForeignKey(
                name: "FK_ReferralTrackings_AspNetUsers_ReferrerId",
                table: "ReferralTrackings");

            migrationBuilder.DropForeignKey(
                name: "FK_ReferralTrackings_ReferralCodes_ReferralCodeId",
                table: "ReferralTrackings");

            migrationBuilder.DropTable(
                name: "ReferralTransactions");

            migrationBuilder.DropIndex(
                name: "IX_ReferralTrackings_RefereeId",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "AccountActivatedAt",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "ActivationBonusAmount",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "ActivationBonusCredited",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "ActivationBonusCreditedAt",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "RefereeId",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "TotalBonusEarned",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "TotalSubscriptionCount",
                table: "ReferralTrackings");

            migrationBuilder.RenameColumn(
                name: "ReferrerId",
                table: "ReferralTrackings",
                newName: "UserId");

            migrationBuilder.RenameColumn(
                name: "ReferralCodeId",
                table: "ReferralTrackings",
                newName: "ReferThisUser");

            migrationBuilder.RenameColumn(
                name: "FirstSubscriptionAt",
                table: "ReferralTrackings",
                newName: "BonusCreditedAt");

            migrationBuilder.RenameIndex(
                name: "IX_ReferralTrackings_ReferrerId",
                table: "ReferralTrackings",
                newName: "IX_ReferralTrackings_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_ReferralTrackings_ReferralCodeId",
                table: "ReferralTrackings",
                newName: "IX_ReferralTrackings_ReferThisUser");

            migrationBuilder.AddColumn<decimal>(
                name: "BonusAmountEarned",
                table: "ReferralTrackings",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "ReferralTrackings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferralBonusType",
                table: "ReferralTrackings",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ServiceType",
                table: "ReferralTrackings",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "ReferralTrackings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "SubscriptionId",
                table: "ReferralTrackings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferralCode",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReferredBy",
                table: "AspNetUsers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTrackings_ReferralBonusType",
                table: "ReferralTrackings",
                column: "ReferralBonusType");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTrackings_Status",
                table: "ReferralTrackings",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTrackings_SubscriptionId",
                table: "ReferralTrackings",
                column: "SubscriptionId",
                filter: "[SubscriptionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTrackings_User_Referee_BonusType",
                table: "ReferralTrackings",
                columns: new[] { "UserId", "ReferThisUser", "ReferralBonusType" });

            migrationBuilder.AddForeignKey(
                name: "FK_ReferralTrackings_AspNetUsers_ReferThisUser",
                table: "ReferralTrackings",
                column: "ReferThisUser",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReferralTrackings_AspNetUsers_UserId",
                table: "ReferralTrackings",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReferralTrackings_AspNetUsers_ReferThisUser",
                table: "ReferralTrackings");

            migrationBuilder.DropForeignKey(
                name: "FK_ReferralTrackings_AspNetUsers_UserId",
                table: "ReferralTrackings");

            migrationBuilder.DropIndex(
                name: "IX_ReferralTrackings_ReferralBonusType",
                table: "ReferralTrackings");

            migrationBuilder.DropIndex(
                name: "IX_ReferralTrackings_Status",
                table: "ReferralTrackings");

            migrationBuilder.DropIndex(
                name: "IX_ReferralTrackings_SubscriptionId",
                table: "ReferralTrackings");

            migrationBuilder.DropIndex(
                name: "IX_ReferralTrackings_User_Referee_BonusType",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "BonusAmountEarned",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "ReferralBonusType",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "ServiceType",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "SubscriptionId",
                table: "ReferralTrackings");

            migrationBuilder.DropColumn(
                name: "ReferralCode",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ReferredBy",
                table: "AspNetUsers");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "ReferralTrackings",
                newName: "ReferrerId");

            migrationBuilder.RenameColumn(
                name: "ReferThisUser",
                table: "ReferralTrackings",
                newName: "ReferralCodeId");

            migrationBuilder.RenameColumn(
                name: "BonusCreditedAt",
                table: "ReferralTrackings",
                newName: "FirstSubscriptionAt");

            migrationBuilder.RenameIndex(
                name: "IX_ReferralTrackings_UserId",
                table: "ReferralTrackings",
                newName: "IX_ReferralTrackings_ReferrerId");

            migrationBuilder.RenameIndex(
                name: "IX_ReferralTrackings_ReferThisUser",
                table: "ReferralTrackings",
                newName: "IX_ReferralTrackings_ReferralCodeId");

            migrationBuilder.AddColumn<DateTime>(
                name: "AccountActivatedAt",
                table: "ReferralTrackings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ActivationBonusAmount",
                table: "ReferralTrackings",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ActivationBonusCredited",
                table: "ReferralTrackings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ActivationBonusCreditedAt",
                table: "ReferralTrackings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RefereeId",
                table: "ReferralTrackings",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<decimal>(
                name: "TotalBonusEarned",
                table: "ReferralTrackings",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "TotalSubscriptionCount",
                table: "ReferralTrackings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "ReferralTransactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreditedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RefereeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReferralTrackingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReferrerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SubscriptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TransactionType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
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

            migrationBuilder.CreateIndex(
                name: "IX_ReferralTrackings_RefereeId",
                table: "ReferralTrackings",
                column: "RefereeId",
                unique: true);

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

            migrationBuilder.AddForeignKey(
                name: "FK_ReferralTrackings_AspNetUsers_RefereeId",
                table: "ReferralTrackings",
                column: "RefereeId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReferralTrackings_AspNetUsers_ReferrerId",
                table: "ReferralTrackings",
                column: "ReferrerId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReferralTrackings_ReferralCodes_ReferralCodeId",
                table: "ReferralTrackings",
                column: "ReferralCodeId",
                principalTable: "ReferralCodes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
