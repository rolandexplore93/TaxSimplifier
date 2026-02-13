using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenameCloudinaryPublicIdToCloudPublicId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CloudinaryPublicId",
                table: "Media",
                newName: "CloudPublicId");

            migrationBuilder.RenameColumn(
                name: "CloudinaryPublicId",
                table: "BankStatements",
                newName: "CloudPublicId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CloudPublicId",
                table: "Media",
                newName: "CloudinaryPublicId");

            migrationBuilder.RenameColumn(
                name: "CloudPublicId",
                table: "BankStatements",
                newName: "CloudinaryPublicId");
        }
    }
}
