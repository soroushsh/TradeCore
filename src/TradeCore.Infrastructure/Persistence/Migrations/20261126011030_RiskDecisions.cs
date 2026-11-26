using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RiskDecisions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RiskDecisionRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RiskProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DecisionJson = table.Column<string>(type: "jsonb", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RiskDecisionRecords", x => x.Id);
                    table.UniqueConstraint("AK_RiskDecisionRecords_UserId_Id", x => new { x.UserId, x.Id });
                    table.ForeignKey(
                        name: "FK_RiskDecisionRecords_RiskProfiles_UserId_RiskProfileId",
                        columns: x => new { x.UserId, x.RiskProfileId },
                        principalTable: "RiskProfiles",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RiskDecisionRecords_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RiskDecisionRecords_UserId_CreatedAtUtc",
                table: "RiskDecisionRecords",
                columns: new[] { "UserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_RiskDecisionRecords_UserId_RiskProfileId",
                table: "RiskDecisionRecords",
                columns: new[] { "UserId", "RiskProfileId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RiskDecisionRecords");
        }
    }
}
