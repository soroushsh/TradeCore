using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeCore.Infrastructure.Persistence.G02.Migrations
{
    /// <inheritdoc />
    public partial class G02SealedMembershipClosure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "CreatingTransaction",
                schema: "tc_finance",
                table: "OperationSeals",
                type: "bigint",
                nullable: false,
                defaultValueSql: "pg_catalog.pg_current_xact_id()::text::bigint");

            migrationBuilder.AddCheckConstraint(
                name: "CK_T02_3",
                schema: "tc_finance",
                table: "UnitDefinitions",
                sql: "pg_catalog.gcd(\"QuantumNumerator\",\"QuantumDenominator\")=1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_T21_2",
                schema: "tc_finance",
                table: "OperationSeals",
                sql: "\"CreatingTransaction\">0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_T19_3",
                schema: "tc_finance",
                table: "FinancialOperationReceipts",
                sql: "substring(\"CanonicalBytes\" FROM 1 FOR 6)=decode('544357450001','hex')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_T19_4",
                schema: "tc_finance",
                table: "FinancialOperationReceipts",
                sql: "\"Digest\"=pg_catalog.sha256(decode('5472616465436f72652e577269746572456e76656c6f70652e5348413235362e763100','hex')||\"CanonicalBytes\")");
            migrationBuilder.Sql(G02SealedMembershipSql.Install);
            migrationBuilder.Sql(G02SealedMembershipSql.MembershipTriggers);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
            => throw new System.NotSupportedException("Sealed history cannot be destructively rolled back; inspect and forward-repair.");
    }
}
