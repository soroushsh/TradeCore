using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PaperDoubleEntryLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                  IF current_user <> 'tradecore_paper_ledger_owner' THEN
                    RAISE EXCEPTION 'paper migration requires the dedicated non-login ledger owner';
                  END IF;
                  IF EXISTS (SELECT 1 FROM public."PaperAccounts" WHERE "Balance" <> 0 OR "ReservedMargin" <> 0)
                     OR EXISTS (SELECT 1 FROM public."PaperBalanceEntries")
                     OR EXISTS (SELECT 1 FROM public."PaperOrders") OR EXISTS (SELECT 1 FROM public."PaperFills")
                     OR EXISTS (SELECT 1 FROM public."PaperPositions") OR EXISTS (SELECT 1 FROM public."PaperProtections")
                     OR EXISTS (SELECT 1 FROM public."PaperReceipts") THEN
                    RAISE EXCEPTION 'existing paper activity requires a separately reviewed historical migration';
                  END IF;
                END $$;
                """);
            migrationBuilder.AddColumn<decimal>(
                name: "Available",
                table: "PaperAccounts",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "DeficitLiability",
                table: "PaperAccounts",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<long>(
                name: "JournalSequence",
                table: "PaperAccounts",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<decimal>(
                name: "OrderReserved",
                table: "PaperAccounts",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PositionMargin",
                table: "PaperAccounts",
                type: "numeric(28,10)",
                precision: 28,
                scale: 10,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "PaperJournals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Sequence = table.Column<long>(type: "bigint", nullable: false),
                    TransactionId = table.Column<long>(type: "bigint", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaperJournals", x => x.Id);
                    table.UniqueConstraint("AK_PaperJournals_UserId_AccountId_Id", x => new { x.UserId, x.AccountId, x.Id });
                    table.UniqueConstraint("AK_PaperJournals_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_PaperJournals_Values", "length(trim(\"OperationKey\")) > 0 AND length(trim(\"Kind\")) > 0 AND \"Sequence\" > 0 AND \"TransactionId\" > 0");
                    table.ForeignKey(
                        name: "FK_PaperJournals_PaperAccounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "PaperAccounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperJournals_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaperFundingAudits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    JournalId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Action = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Reason = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaperFundingAudits", x => x.Id);
                    table.UniqueConstraint("AK_PaperFundingAudits_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_PaperFundingAudits_Values", "\"Action\" IN ('Funding','DeficitSettlement') AND \"Amount\" > 0 AND \"Amount\" <= 999999999999999999 AND length(trim(\"Reason\")) > 0 AND length(trim(\"IdempotencyKey\")) > 0");
                    table.ForeignKey(
                        name: "FK_PaperFundingAudits_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperFundingAudits_PaperAccounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "PaperAccounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperFundingAudits_PaperJournals_UserId_AccountId_JournalId",
                        columns: x => new { x.UserId, x.AccountId, x.JournalId },
                        principalTable: "PaperJournals",
                        principalColumns: new[] { "UserId", "AccountId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperFundingAudits_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaperJournalLines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    JournalId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineNumber = table.Column<int>(type: "integer", nullable: false),
                    LedgerAccount = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Side = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaperJournalLines", x => x.Id);
                    table.UniqueConstraint("AK_PaperJournalLines_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_PaperJournalLines_Values", "\"LineNumber\" > 0 AND \"Amount\" > 0 AND \"Amount\" <= 999999999999999999 AND \"Side\" IN ('Debit','Credit') AND \"LedgerAccount\" IN ('Available','OrderReserved','PositionMargin','DeficitLiability','SimulationFunding','FeeExpense','PnlClearing')");
                    table.ForeignKey(
                        name: "FK_PaperJournalLines_PaperAccounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "PaperAccounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperJournalLines_PaperJournals_UserId_AccountId_JournalId",
                        columns: x => new { x.UserId, x.AccountId, x.JournalId },
                        principalTable: "PaperJournals",
                        principalColumns: new[] { "UserId", "AccountId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperJournalLines_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaperPositions_UserId_AccountId_Symbol",
                table: "PaperPositions",
                columns: new[] { "UserId", "AccountId", "Symbol" },
                unique: true,
                filter: "\"IsOpen\" = TRUE");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaperAccounts_Projection",
                table: "PaperAccounts",
                sql: "\"Available\" >= 0 AND \"OrderReserved\" >= 0 AND \"PositionMargin\" >= 0 AND \"DeficitLiability\" >= 0 AND \"JournalSequence\" >= 0 AND \"ReservedMargin\" = \"OrderReserved\" + \"PositionMargin\" AND \"Balance\" = \"Available\" + \"ReservedMargin\"");

            migrationBuilder.CreateIndex(
                name: "IX_PaperFundingAudits_ActorId",
                table: "PaperFundingAudits",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_PaperFundingAudits_JournalId",
                table: "PaperFundingAudits",
                column: "JournalId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaperFundingAudits_UserId_AccountId_IdempotencyKey",
                table: "PaperFundingAudits",
                columns: new[] { "UserId", "AccountId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaperFundingAudits_UserId_AccountId_JournalId",
                table: "PaperFundingAudits",
                columns: new[] { "UserId", "AccountId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaperJournalLines_JournalId_LineNumber",
                table: "PaperJournalLines",
                columns: new[] { "JournalId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaperJournalLines_UserId_AccountId_JournalId",
                table: "PaperJournalLines",
                columns: new[] { "UserId", "AccountId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaperJournals_UserId_AccountId_OperationKey_Kind",
                table: "PaperJournals",
                columns: new[] { "UserId", "AccountId", "OperationKey", "Kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaperJournals_UserId_AccountId_Sequence",
                table: "PaperJournals",
                columns: new[] { "UserId", "AccountId", "Sequence" },
                unique: true);

            migrationBuilder.Sql(PaperLedgerSql.Install);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("Paper ledger history cannot be rolled back destructively.");
        }
    }
}
