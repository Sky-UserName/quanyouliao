using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanYouLiao.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWithdrawalProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "QrCodeUrlSnapshot",
                table: "WithdrawalRequests",
                type: "longtext",
                nullable: false);

            migrationBuilder.AddColumn<string>(
                name: "RealNameSnapshot",
                table: "WithdrawalRequests",
                type: "longtext",
                nullable: false);

            migrationBuilder.CreateTable(
                name: "WithdrawalProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    UserId = table.Column<Guid>(type: "char(36)", nullable: false),
                    WechatRealName = table.Column<string>(type: "longtext", nullable: false),
                    WechatQrCodeUrl = table.Column<string>(type: "longtext", nullable: false),
                    AlipayRealName = table.Column<string>(type: "longtext", nullable: false),
                    AlipayQrCodeUrl = table.Column<string>(type: "longtext", nullable: false),
                    AlipayAccount = table.Column<string>(type: "longtext", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WithdrawalProfiles", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_WithdrawalProfiles_UserId",
                table: "WithdrawalProfiles",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WithdrawalProfiles");

            migrationBuilder.DropColumn(
                name: "QrCodeUrlSnapshot",
                table: "WithdrawalRequests");

            migrationBuilder.DropColumn(
                name: "RealNameSnapshot",
                table: "WithdrawalRequests");
        }
    }
}
