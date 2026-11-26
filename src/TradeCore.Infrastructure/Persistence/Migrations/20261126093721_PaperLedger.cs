using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeCore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PaperLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Fail before creating any paper object. Existing paper data requires its own reviewed conversion.
            migrationBuilder.Sql("""
                DO $$
                DECLARE name text; owner_role record;
                BEGIN
                  SELECT * INTO owner_role FROM pg_catalog.pg_roles WHERE rolname = 'tradecore_paper_ledger_owner';
                  IF NOT FOUND OR owner_role.rolcanlogin OR owner_role.rolsuper OR owner_role.rolcreatedb OR
                     owner_role.rolcreaterole OR owner_role.rolreplication OR owner_role.rolbypassrls OR
                     current_user <> 'tradecore_paper_ledger_owner' THEN
                    RAISE EXCEPTION 'paper migration requires the dedicated non-login ledger owner';
                  END IF;
                  FOREACH name IN ARRAY ARRAY['PaperAccounts','PaperOrders','PaperPositions','PaperFills',
                      'PaperProtections','PaperBalanceEntries','PaperReceipts','PaperJournals',
                      'PaperJournalLines','PaperJournalSeals','PaperFundingAudits'] LOOP
                    IF pg_catalog.to_regclass(pg_catalog.format('public.%I', name)) IS NOT NULL THEN
                      RAISE EXCEPTION 'existing paper schema requires a separately reviewed historical migration';
                    END IF;
                  END LOOP;
                END $$;
                """);
            migrationBuilder.CreateTable(
                name: "PaperAccounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Balance = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    ReservedMargin = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaperAccounts", x => x.Id);
                    table.UniqueConstraint("AK_PaperAccounts_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_PaperAccounts_Margin", "\"Balance\" >= 0 AND \"ReservedMargin\" >= 0 AND \"ReservedMargin\" <= \"Balance\"");
                    table.ForeignKey(
                        name: "FK_PaperAccounts_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaperPositions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Symbol = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Side = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    IsOpen = table.Column<bool>(type: "boolean", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    QuantityStep = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    PriceTick = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    AverageEntryPrice = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    Leverage = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    Multiplier = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    ReservedMargin = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    RealizedPnl = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaperPositions", x => x.Id);
                    table.UniqueConstraint("AK_PaperPositions_UserId_AccountId_Id", x => new { x.UserId, x.AccountId, x.Id });
                    table.UniqueConstraint("AK_PaperPositions_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_PaperPositions_Values", "\"Quantity\" >= 0 AND \"QuantityStep\" > 0 AND \"PriceTick\" > 0 AND \"ReservedMargin\" >= 0 AND \"Leverage\" > 0 AND \"Multiplier\" > 0 AND (\"IsOpen\" = (\"Quantity\" > 0))");
                    table.ForeignKey(
                        name: "FK_PaperPositions_PaperAccounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "PaperAccounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperPositions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaperReceipts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ResponseJson = table.Column<string>(type: "jsonb", maxLength: 256, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaperReceipts", x => x.Id);
                    table.UniqueConstraint("AK_PaperReceipts_UserId_Id", x => new { x.UserId, x.Id });
                    table.ForeignKey(
                        name: "FK_PaperReceipts_PaperAccounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "PaperAccounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperReceipts_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaperOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    PositionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClientOrderId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    RequestHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Symbol = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Side = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Kind = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Status = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    FilledQuantity = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    ReservedMargin = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    RiskDecisionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaperOrders", x => x.Id);
                    table.UniqueConstraint("AK_PaperOrders_UserId_AccountId_Id", x => new { x.UserId, x.AccountId, x.Id });
                    table.UniqueConstraint("AK_PaperOrders_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_PaperOrders_Values", "\"Quantity\" > 0 AND \"FilledQuantity\" >= 0 AND \"FilledQuantity\" <= \"Quantity\" AND \"ReservedMargin\" >= 0");
                    table.ForeignKey(
                        name: "FK_PaperOrders_PaperAccounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "PaperAccounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperOrders_PaperPositions_UserId_AccountId_PositionId",
                        columns: x => new { x.UserId, x.AccountId, x.PositionId },
                        principalTable: "PaperPositions",
                        principalColumns: new[] { "UserId", "AccountId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperOrders_RiskDecisionRecords_UserId_RiskDecisionId",
                        columns: x => new { x.UserId, x.RiskDecisionId },
                        principalTable: "RiskDecisionRecords",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperOrders_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaperProtections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    PositionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Side = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Status = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    TriggerPrice = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    Sequence = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaperProtections", x => x.Id);
                    table.UniqueConstraint("AK_PaperProtections_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_PaperProtections_Values", "\"TriggerPrice\" > 0 AND \"Quantity\" >= 0");
                    table.ForeignKey(
                        name: "FK_PaperProtections_PaperAccounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "PaperAccounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperProtections_PaperPositions_UserId_AccountId_PositionId",
                        columns: x => new { x.UserId, x.AccountId, x.PositionId },
                        principalTable: "PaperPositions",
                        principalColumns: new[] { "UserId", "AccountId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperProtections_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaperFills",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    PositionId = table.Column<Guid>(type: "uuid", nullable: false),
                    FillKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    Fee = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    RealizedPnl = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaperFills", x => x.Id);
                    table.UniqueConstraint("AK_PaperFills_UserId_AccountId_Id", x => new { x.UserId, x.AccountId, x.Id });
                    table.UniqueConstraint("AK_PaperFills_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_PaperFills_Values", "\"Quantity\" > 0 AND \"Price\" > 0 AND \"Fee\" >= 0");
                    table.ForeignKey(
                        name: "FK_PaperFills_PaperAccounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "PaperAccounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperFills_PaperOrders_UserId_AccountId_OrderId",
                        columns: x => new { x.UserId, x.AccountId, x.OrderId },
                        principalTable: "PaperOrders",
                        principalColumns: new[] { "UserId", "AccountId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperFills_PaperPositions_UserId_AccountId_PositionId",
                        columns: x => new { x.UserId, x.AccountId, x.PositionId },
                        principalTable: "PaperPositions",
                        principalColumns: new[] { "UserId", "AccountId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperFills_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaperBalanceEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    FillId = table.Column<Guid>(type: "uuid", nullable: true),
                    OperationKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    BalanceChange = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    MarginChange = table.Column<decimal>(type: "numeric(28,10)", precision: 28, scale: 10, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaperBalanceEntries", x => x.Id);
                    table.UniqueConstraint("AK_PaperBalanceEntries_UserId_Id", x => new { x.UserId, x.Id });
                    table.ForeignKey(
                        name: "FK_PaperBalanceEntries_PaperAccounts_UserId_AccountId",
                        columns: x => new { x.UserId, x.AccountId },
                        principalTable: "PaperAccounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperBalanceEntries_PaperFills_UserId_AccountId_FillId",
                        columns: x => new { x.UserId, x.AccountId, x.FillId },
                        principalTable: "PaperFills",
                        principalColumns: new[] { "UserId", "AccountId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaperBalanceEntries_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaperBalanceEntries_UserId_AccountId_FillId",
                table: "PaperBalanceEntries",
                columns: new[] { "UserId", "AccountId", "FillId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaperBalanceEntries_UserId_AccountId_OperationKey",
                table: "PaperBalanceEntries",
                columns: new[] { "UserId", "AccountId", "OperationKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaperFills_UserId_AccountId_OrderId_FillKey",
                table: "PaperFills",
                columns: new[] { "UserId", "AccountId", "OrderId", "FillKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaperFills_UserId_AccountId_PositionId",
                table: "PaperFills",
                columns: new[] { "UserId", "AccountId", "PositionId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaperOrders_UserId_AccountId_ClientOrderId",
                table: "PaperOrders",
                columns: new[] { "UserId", "AccountId", "ClientOrderId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaperOrders_UserId_AccountId_PositionId",
                table: "PaperOrders",
                columns: new[] { "UserId", "AccountId", "PositionId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaperOrders_UserId_RiskDecisionId",
                table: "PaperOrders",
                columns: new[] { "UserId", "RiskDecisionId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaperProtections_UserId_AccountId_PositionId_Sequence",
                table: "PaperProtections",
                columns: new[] { "UserId", "AccountId", "PositionId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaperReceipts_UserId_AccountId_IdempotencyKey",
                table: "PaperReceipts",
                columns: new[] { "UserId", "AccountId", "IdempotencyKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("Paper data cannot be rolled back destructively.");
        }
    }
}
