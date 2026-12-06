using System;
using System.Numerics;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeCore.Infrastructure.Persistence.G02.Migrations
{
    /// <inheritdoc />
    public partial class G02RetentionCompanions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EntryLifecycleHeads",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CanonicalState = table.Column<byte[]>(type: "bytea", nullable: false),
                    DependencyHead = table.Column<Guid>(type: "uuid", nullable: false),
                    DependencyVersion = table.Column<long>(type: "bigint", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderGeneration = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false),
                    WriterGrantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T44", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId });
                    table.CheckConstraint("CK_T44_0", "\"Version\">=0");
                    table.CheckConstraint("CK_T44_1", "\"DependencyVersion\">0");
                    table.CheckConstraint("CK_T44_2", "substring(\"CanonicalState\" FROM 1 FOR 6)=decode('54434c533100','hex')");
                    table.CheckConstraint("CK_T44_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T44_CanonicalState", "octet_length(\"CanonicalState\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T44_DependencyHead", "\"DependencyHead\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T44_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T44_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T44_OrderGeneration", "\"OrderGeneration\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T44_OrderId", "\"OrderId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T44_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T44_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T44_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T44_Version", "tc_finance.exact_integer(\"Version\")");
                    table.CheckConstraint("CK_T44_WriterGrantId", "\"WriterGrantId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T44_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T44_1",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId },
                        principalSchema: "tc_finance",
                        principalTable: "Reservations",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T44_2",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.DependencyVersion },
                        principalSchema: "tc_finance",
                        principalTable: "DependencySnapshots",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RetainOperationEvidence",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AfterState = table.Column<byte[]>(type: "bytea", nullable: false),
                    BeforeState = table.Column<byte[]>(type: "bytea", nullable: false),
                    FinalWork = table.Column<byte[]>(type: "bytea", nullable: false),
                    OriginalCommand = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T45", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId });
                    table.CheckConstraint("CK_T45_0", "octet_length(\"OriginalCommand\") BETWEEN 7 AND 65536 AND substring(\"OriginalCommand\" FROM 1 FOR 7)=decode('544c434d443100','hex')");
                    table.CheckConstraint("CK_T45_1", "substring(\"BeforeState\" FROM 1 FOR 6)=decode('54434c533100','hex')");
                    table.CheckConstraint("CK_T45_2", "substring(\"AfterState\" FROM 1 FOR 6)=decode('54434c533100','hex')");
                    table.CheckConstraint("CK_T45_3", "octet_length(\"FinalWork\")=86 AND substring(\"FinalWork\" FROM 1 FOR 6)=decode('5457524b3100','hex')");
                    table.CheckConstraint("CK_T45_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T45_AfterState", "octet_length(\"AfterState\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T45_BeforeState", "octet_length(\"BeforeState\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T45_FinalWork", "octet_length(\"FinalWork\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T45_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T45_OriginalCommand", "octet_length(\"OriginalCommand\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T45_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T45_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T45_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T45_1",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId },
                        principalSchema: "tc_finance",
                        principalTable: "FinancialOperationReceipts",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T45_2",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId },
                        principalSchema: "tc_finance",
                        principalTable: "OperationSeals",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ServiceAccountBindings",
                schema: "tc_finance",
                columns: table => new
                {
                    DatabaseLogin = table.Column<string>(type: "name", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    DeploymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    PrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                    WriterId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T43", x => new { x.DatabaseLogin, x.UserId, x.AccountId, x.VenueAccountId });
                    table.UniqueConstraint("AK_T43_0", x => new { x.PrincipalId, x.UserId, x.AccountId, x.VenueAccountId });
                    table.CheckConstraint("CK_T43_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T43_DatabaseLogin", "octet_length(convert_to(\"DatabaseLogin\"::text,'UTF8')) BETWEEN 1 AND 63");
                    table.CheckConstraint("CK_T43_DeploymentId", "\"DeploymentId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T43_PrincipalId", "\"PrincipalId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T43_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T43_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T43_WriterId", "\"WriterId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T43_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EntryLifecycleHeads_UserId_AccountId_VenueAccountId_Reserva~",
                schema: "tc_finance",
                table: "EntryLifecycleHeads",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion" });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceAccountBindings_UserId_AccountId_VenueAccountId",
                schema: "tc_finance",
                table: "ServiceAccountBindings",
                columns: new[] { "UserId", "AccountId", "VenueAccountId" });
            migrationBuilder.Sql(G02RetentionCompanionSql.Install);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
            => throw new System.NotSupportedException("Retention companions cannot be destructively rolled back.");
    }
}
