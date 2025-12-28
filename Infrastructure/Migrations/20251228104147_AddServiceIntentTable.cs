using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceIntentTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ServiceIntents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SelectedPackage = table.Column<int>(type: "int", nullable: false),
                    PlanType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConvertedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SubscriptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceIntents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntents_CreatedAt",
                table: "ServiceIntents",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntents_ExpiresAt",
                table: "ServiceIntents",
                column: "ExpiresAt",
                filter: "[ExpiresAt] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntents_ServiceType",
                table: "ServiceIntents",
                column: "ServiceType");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntents_Status",
                table: "ServiceIntents",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntents_UserId",
                table: "ServiceIntents",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceIntents_UserId_Status",
                table: "ServiceIntents",
                columns: new[] { "UserId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ServiceIntents");
        }
    }
}
