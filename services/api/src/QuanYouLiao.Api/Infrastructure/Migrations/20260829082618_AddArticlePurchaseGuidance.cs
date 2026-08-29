using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanYouLiao.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddArticlePurchaseGuidance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PurchaseGuide",
                table: "Articles",
                type: "longtext",
                nullable: false);

            migrationBuilder.AddColumn<string>(
                name: "PurchaseNotice",
                table: "Articles",
                type: "longtext",
                nullable: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PurchaseGuide",
                table: "Articles");

            migrationBuilder.DropColumn(
                name: "PurchaseNotice",
                table: "Articles");
        }
    }
}
