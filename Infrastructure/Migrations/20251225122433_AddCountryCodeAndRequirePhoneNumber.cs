using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCountryCodeAndRequirePhoneNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add CountryCode column (required, max 5 chars)
            migrationBuilder.AddColumn<string>(
                name: "CountryCode",
                table: "AspNetUsers",
                type: "nvarchar(5)",
                maxLength: 5,
                nullable: false,
                defaultValue: "234"); // Default to Nigeria for existing users

            // Create unique index on PhoneNumber + CountryCode combination
            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_PhoneNumber_CountryCode",
                table: "AspNetUsers",
                columns: new[] { "PhoneNumber", "CountryCode" },
                unique: true,
                filter: "[PhoneNumber] IS NOT NULL"); // Only enforce uniqueness when phone is not null
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_PhoneNumber_CountryCode",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "CountryCode",
                table: "AspNetUsers");
        }
    }
}
