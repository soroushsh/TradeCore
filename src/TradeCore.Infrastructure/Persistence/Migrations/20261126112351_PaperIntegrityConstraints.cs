using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PaperIntegrityConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                  IF current_user <> 'tradecore_paper_ledger_owner' OR NOT EXISTS (
                    SELECT 1 FROM pg_catalog.pg_roles WHERE rolname=current_user AND NOT rolcanlogin AND NOT rolsuper
                      AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolreplication AND NOT rolbypassrls) THEN
                    RAISE EXCEPTION 'paper migration requires the dedicated non-login ledger owner';
                  END IF;
                END $$;
                """);
            migrationBuilder.AddCheckConstraint(
                name: "CK_PaperProtections_Integrity",
                table: "PaperProtections",
                sql: "\"Kind\" IN ('StopLoss','TakeProfit') AND \"Side\" IN ('Buy','Sell') AND \"Status\" IN ('Active','Filled','Cancelled') AND (\"Status\" <> 'Active' OR \"Quantity\" > 0) AND \"Sequence\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaperPositions_Integrity",
                table: "PaperPositions",
                sql: "\"Side\" IN ('Long','Short') AND length(trim(\"Symbol\")) > 0 AND \"AverageEntryPrice\" > 0 AND CASE WHEN \"QuantityStep\" > 0 THEN mod(\"Quantity\", \"QuantityStep\") = 0 ELSE FALSE END");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaperOrders_Integrity",
                table: "PaperOrders",
                sql: "\"Side\" IN ('Long','Short') AND \"Kind\" IN ('Market','Limit') AND \"Status\" IN ('Pending','New','PartiallyFilled','Filled','Cancelled','Rejected','Expired') AND length(trim(\"Symbol\")) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaperJournals_AllowedKind",
                table: "PaperJournals",
                sql: "\"Kind\" IN ('Funding','DeficitSettlement')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new System.NotSupportedException("Paper ledger constraints cannot be removed by rollback.");
        }
    }
}
