using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RiskProfileAccountScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ExchangeAccountId",
                table: "RiskProfiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RiskProfiles_UserId_ExchangeAccountId",
                table: "RiskProfiles",
                columns: new[] { "UserId", "ExchangeAccountId" });

            migrationBuilder.AddForeignKey(
                name: "FK_RiskProfiles_ExchangeAccounts_UserId_ExchangeAccountId",
                table: "RiskProfiles",
                columns: new[] { "UserId", "ExchangeAccountId" },
                principalTable: "ExchangeAccounts",
                principalColumns: new[] { "UserId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RiskProfiles_ExchangeAccounts_UserId_ExchangeAccountId",
                table: "RiskProfiles");

            migrationBuilder.DropIndex(
                name: "IX_RiskProfiles_UserId_ExchangeAccountId",
                table: "RiskProfiles");

            migrationBuilder.DropColumn(
                name: "ExchangeAccountId",
                table: "RiskProfiles");
        }
    }
}
