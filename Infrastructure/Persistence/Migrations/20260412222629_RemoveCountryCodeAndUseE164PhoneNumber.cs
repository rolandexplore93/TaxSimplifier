using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveCountryCodeAndUseE164PhoneNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop index if it exists (defensive)
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AspNetUsers_PhoneNumber_CountryCode')
                BEGIN
                    DROP INDEX [IX_AspNetUsers_PhoneNumber_CountryCode] ON [AspNetUsers]
                END
            ");

            // Consolidate existing CountryCode + PhoneNumber into E.164 format
            // e.g., CountryCode="234", PhoneNumber="7037673423" → PhoneNumber="+2347037673423"
            migrationBuilder.Sql(@"UPDATE [AspNetUsers]
                SET [PhoneNumber] = '+' + [CountryCode] + [PhoneNumber]
                WHERE [CountryCode] IS NOT NULL
                  AND [PhoneNumber] IS NOT NULL
                  AND [PhoneNumber] NOT LIKE '+%'");

            migrationBuilder.DropColumn(
                name: "CountryCode",
                table: "AspNetUsers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CountryCode",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
