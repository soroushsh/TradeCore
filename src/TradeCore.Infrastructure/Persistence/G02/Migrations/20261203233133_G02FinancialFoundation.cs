using System;
using System.Numerics;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TradeCore.Infrastructure.Persistence.G02.Migrations
{
    /// <inheritdoc />
    public partial class G02FinancialFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "tc_finance");

            migrationBuilder.Sql(G02FoundationSql.Functions);

            migrationBuilder.CreateTable(
                name: "CapacityProfileHistory",
                schema: "tc_finance",
                columns: table => new
                {
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProfileVersion = table.Column<long>(type: "bigint", nullable: false),
                    CanonicalBytes = table.Column<byte[]>(type: "bytea", nullable: false),
                    ProfileHash = table.Column<byte[]>(type: "bytea", nullable: false),
                    TextualId = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T03", x => new { x.ProfileId, x.ProfileVersion });
                    table.UniqueConstraint("AK_T03_0", x => new { x.TextualId, x.ProfileVersion });
                    table.UniqueConstraint("AK_T03_1", x => new { x.ProfileId, x.ProfileVersion, x.ProfileHash });
                    table.CheckConstraint("CK_T03_0", "\"ProfileVersion\" BETWEEN 1 AND 4294967295");
                    table.CheckConstraint("CK_T03_1", "octet_length(\"ProfileHash\")=32");
                    table.CheckConstraint("CK_T03_CanonicalBytes", "octet_length(\"CanonicalBytes\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T03_ProfileHash", "octet_length(\"ProfileHash\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T03_ProfileId", "\"ProfileId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T03_TextualId", "octet_length(\"TextualId\") BETWEEN 1 AND 256");
                });

            migrationBuilder.CreateTable(
                name: "GlobalAuthorityHeads",
                schema: "tc_finance",
                columns: table => new
                {
                    AuthorityKind = table.Column<int>(type: "integer", nullable: false),
                    AuthorityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Cause = table.Column<byte[]>(type: "bytea", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    Held = table.Column<bool>(type: "boolean", nullable: false),
                    ProducingOperation = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false),
                    WriterGrantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T06", x => new { x.AuthorityKind, x.AuthorityId });
                    table.CheckConstraint("CK_T06_AuthorityId", "\"AuthorityId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T06_Cause", "octet_length(\"Cause\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T06_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T06_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T06_ProducingOperation", "\"ProducingOperation\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T06_Version", "tc_finance.exact_integer(\"Version\")");
                    table.CheckConstraint("CK_T06_WriterGrantId", "\"WriterGrantId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                });

            migrationBuilder.CreateTable(
                name: "OwnedVenueBindings",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T01", x => new { x.UserId, x.AccountId, x.VenueAccountId });
                    table.UniqueConstraint("AK_T01_0", x => new { x.UserId, x.AccountId });
                    table.CheckConstraint("CK_T01_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T01_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T01_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T01_0",
                        column: x => x.UserId,
                        principalSchema: "public",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T01_1",
                        columns: x => new { x.UserId, x.AccountId },
                        principalSchema: "public",
                        principalTable: "PaperAccounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T01_2",
                        columns: x => new { x.UserId, x.VenueAccountId },
                        principalSchema: "public",
                        principalTable: "ExchangeAccounts",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecoveryGenerations",
                schema: "tc_finance",
                columns: table => new
                {
                    DeploymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorizerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExpectedReference = table.Column<byte[]>(type: "bytea", nullable: false),
                    IsolationEvidence = table.Column<byte[]>(type: "bytea", nullable: false),
                    PredecessorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T24", x => new { x.DeploymentId, x.GenerationId });
                    table.UniqueConstraint("AK_T24_0", x => x.GenerationId);
                    table.CheckConstraint("CK_T24_AuthorizerId", "\"AuthorizerId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T24_DeploymentId", "\"DeploymentId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T24_ExpectedReference", "octet_length(\"ExpectedReference\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T24_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T24_IsolationEvidence", "octet_length(\"IsolationEvidence\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T24_PredecessorId", "\"PredecessorId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T24_0",
                        columns: x => new { x.DeploymentId, x.PredecessorId },
                        principalSchema: "tc_finance",
                        principalTable: "RecoveryGenerations",
                        principalColumns: new[] { "DeploymentId", "GenerationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UnitDefinitions",
                schema: "tc_finance",
                columns: table => new
                {
                    UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitVersion = table.Column<long>(type: "bigint", nullable: false),
                    Asset = table.Column<byte[]>(type: "bytea", nullable: true),
                    Grammar = table.Column<byte[]>(type: "bytea", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    QuantumDenominator = table.Column<BigInteger>(type: "numeric", nullable: false),
                    QuantumNumerator = table.Column<BigInteger>(type: "numeric", nullable: false),
                    Scale = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T02", x => new { x.UnitId, x.UnitVersion });
                    table.CheckConstraint("CK_T02_0", "\"UnitVersion\">0");
                    table.CheckConstraint("CK_T02_1", "\"Scale\" IN (0,28,112)");
                    table.CheckConstraint("CK_T02_2", "\"QuantumNumerator\">0 AND \"QuantumDenominator\">0");
                    table.CheckConstraint("CK_T02_Asset", "octet_length(\"Asset\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T02_Grammar", "octet_length(\"Grammar\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T02_QuantumDenominator", "tc_finance.exact_integer(\"QuantumDenominator\")");
                    table.CheckConstraint("CK_T02_QuantumNumerator", "tc_finance.exact_integer(\"QuantumNumerator\")");
                    table.CheckConstraint("CK_T02_UnitId", "\"UnitId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                });

            migrationBuilder.CreateTable(
                name: "UserAuthorityHeads",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorityKind = table.Column<int>(type: "integer", nullable: false),
                    AuthorityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Cause = table.Column<byte[]>(type: "bytea", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    Held = table.Column<bool>(type: "boolean", nullable: false),
                    ProducingOperation = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false),
                    WriterGrantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T07", x => new { x.UserId, x.AuthorityKind, x.AuthorityId });
                    table.CheckConstraint("CK_T07_AuthorityId", "\"AuthorityId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T07_Cause", "octet_length(\"Cause\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T07_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T07_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T07_ProducingOperation", "\"ProducingOperation\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T07_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T07_Version", "tc_finance.exact_integer(\"Version\")");
                    table.CheckConstraint("CK_T07_WriterGrantId", "\"WriterGrantId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T07_0",
                        column: x => x.UserId,
                        principalSchema: "public",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AccountingDomains",
                schema: "tc_finance",
                columns: table => new
                {
                    DomainId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    ProfileHash = table.Column<byte[]>(type: "bytea", nullable: false),
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProfileVersion = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T04", x => x.DomainId);
                    table.UniqueConstraint("AK_T04_0", x => new { x.DomainId, x.ProfileId, x.ProfileVersion, x.ProfileHash });
                    table.CheckConstraint("CK_T04_DomainId", "\"DomainId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T04_ProfileHash", "octet_length(\"ProfileHash\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T04_ProfileId", "\"ProfileId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T04_0",
                        columns: x => new { x.ProfileId, x.ProfileVersion, x.ProfileHash },
                        principalSchema: "tc_finance",
                        principalTable: "CapacityProfileHistory",
                        principalColumns: new[] { "ProfileId", "ProfileVersion", "ProfileHash" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AccountAuthorityHeads",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Cause = table.Column<byte[]>(type: "bytea", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    Held = table.Column<bool>(type: "boolean", nullable: false),
                    ProducingOperation = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false),
                    WriterGrantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T08", x => new { x.UserId, x.AccountId, x.VenueAccountId });
                    table.CheckConstraint("CK_T08_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T08_Cause", "octet_length(\"Cause\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T08_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T08_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T08_ProducingOperation", "\"ProducingOperation\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T08_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T08_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T08_Version", "tc_finance.exact_integer(\"Version\")");
                    table.CheckConstraint("CK_T08_WriterGrantId", "\"WriterGrantId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T08_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuthorizationAuthorityHeads",
                schema: "tc_finance",
                columns: table => new
                {
                    PrincipalKind = table.Column<int>(type: "integer", nullable: false),
                    PrincipalId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScopeKind = table.Column<int>(type: "integer", nullable: false),
                    ScopeId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExpiresUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    PermissionRevision = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T42", x => new { x.PrincipalKind, x.PrincipalId, x.ScopeKind, x.ScopeId });
                    table.CheckConstraint("CK_T42_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T42_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T42_PermissionRevision", "\"PermissionRevision\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T42_PrincipalId", "\"PrincipalId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T42_ScopeId", "\"ScopeId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T42_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T42_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T42_Version", "tc_finance.exact_integer(\"Version\")");
                    table.ForeignKey(
                        name: "FK_T42_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinancialOperationReceipts",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<int>(type: "integer", nullable: false),
                    CanonicalBytes = table.Column<byte[]>(type: "bytea", nullable: false),
                    Digest = table.Column<byte[]>(type: "bytea", nullable: false),
                    EffectCount = table.Column<int>(type: "integer", nullable: false),
                    Grammar = table.Column<byte[]>(type: "bytea", nullable: false),
                    Namespace = table.Column<byte[]>(type: "bytea", nullable: false),
                    OriginalKey = table.Column<byte[]>(type: "bytea", nullable: false),
                    ProfileHash = table.Column<byte[]>(type: "bytea", nullable: false),
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProfileVersion = table.Column<long>(type: "bigint", nullable: false),
                    ResultBytes = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T19", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId });
                    table.UniqueConstraint("AK_T19_0", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.Namespace, x.OriginalKey });
                    table.CheckConstraint("CK_T19_0", "\"Action\" IN (1,2)");
                    table.CheckConstraint("CK_T19_1", "octet_length(\"Digest\")=32");
                    table.CheckConstraint("CK_T19_2", "\"EffectCount\" BETWEEN 0 AND 128");
                    table.CheckConstraint("CK_T19_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T19_CanonicalBytes", "octet_length(\"CanonicalBytes\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T19_Digest", "octet_length(\"Digest\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T19_Grammar", "octet_length(\"Grammar\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T19_Namespace", "octet_length(\"Namespace\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T19_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T19_OriginalKey", "octet_length(\"OriginalKey\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T19_ProfileHash", "octet_length(\"ProfileHash\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T19_ProfileId", "\"ProfileId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T19_ResultBytes", "octet_length(\"ResultBytes\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T19_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T19_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T19_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T19_1",
                        columns: x => new { x.ProfileId, x.ProfileVersion, x.ProfileHash },
                        principalSchema: "tc_finance",
                        principalTable: "CapacityProfileHistory",
                        principalColumns: new[] { "ProfileId", "ProfileVersion", "ProfileHash" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperationControls",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CanonicalBytes = table.Column<byte[]>(type: "bytea", nullable: false),
                    ChargedAttempts = table.Column<int>(type: "integer", nullable: false),
                    CodecWork = table.Column<long>(type: "bigint", nullable: false),
                    DeadlineUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Namespace = table.Column<byte[]>(type: "bytea", nullable: false),
                    OriginalKey = table.Column<byte[]>(type: "bytea", nullable: false),
                    PolicyRevision = table.Column<byte[]>(type: "bytea", nullable: false),
                    StartedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T31", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId });
                    table.UniqueConstraint("AK_T31_0", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.Namespace, x.OriginalKey });
                    table.CheckConstraint("CK_T31_0", "\"ChargedAttempts\"=1");
                    table.CheckConstraint("CK_T31_1", "\"Status\" IN (1,2,3,4)");
                    table.CheckConstraint("CK_T31_2", "\"DeadlineUtc\">=\"StartedUtc\"");
                    table.CheckConstraint("CK_T31_3", "\"CodecWork\">=0");
                    table.CheckConstraint("CK_T31_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T31_CanonicalBytes", "octet_length(\"CanonicalBytes\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T31_Namespace", "octet_length(\"Namespace\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T31_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T31_OriginalKey", "octet_length(\"OriginalKey\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T31_PolicyRevision", "octet_length(\"PolicyRevision\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T31_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T31_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T31_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecoveryAuthorityHead",
                schema: "tc_finance",
                columns: table => new
                {
                    DeploymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Held = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T25", x => x.DeploymentId);
                    table.CheckConstraint("CK_T25_DeploymentId", "\"DeploymentId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T25_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T25_Version", "tc_finance.exact_integer(\"Version\")");
                    table.ForeignKey(
                        name: "FK_T25_0",
                        columns: x => new { x.DeploymentId, x.GenerationId },
                        principalSchema: "tc_finance",
                        principalTable: "RecoveryGenerations",
                        principalColumns: new[] { "DeploymentId", "GenerationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecoveryManifests",
                schema: "tc_finance",
                columns: table => new
                {
                    DeploymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ManifestId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArchiveReferences = table.Column<byte[]>(type: "bytea", nullable: false),
                    CanonicalHeadVector = table.Column<byte[]>(type: "bytea", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Inventory = table.Column<byte[]>(type: "bytea", nullable: false),
                    PriorManifestId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T27", x => new { x.DeploymentId, x.ManifestId });
                    table.UniqueConstraint("AK_T27_0", x => x.ManifestId);
                    table.CheckConstraint("CK_T27_ArchiveReferences", "octet_length(\"ArchiveReferences\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T27_CanonicalHeadVector", "octet_length(\"CanonicalHeadVector\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T27_DeploymentId", "\"DeploymentId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T27_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T27_Inventory", "octet_length(\"Inventory\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T27_ManifestId", "\"ManifestId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T27_PriorManifestId", "\"PriorManifestId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T27_0",
                        columns: x => new { x.DeploymentId, x.GenerationId },
                        principalSchema: "tc_finance",
                        principalTable: "RecoveryGenerations",
                        principalColumns: new[] { "DeploymentId", "GenerationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T27_1",
                        columns: x => new { x.DeploymentId, x.PriorManifestId },
                        principalSchema: "tc_finance",
                        principalTable: "RecoveryManifests",
                        principalColumns: new[] { "DeploymentId", "ManifestId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WriterGrants",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    WriterGrantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Cause = table.Column<byte[]>(type: "bytea", nullable: false),
                    DeploymentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Fence = table.Column<BigInteger>(type: "numeric", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    WriterId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T22", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.WriterGrantId });
                    table.UniqueConstraint("AK_T22_0", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.GenerationId, x.Fence });
                    table.CheckConstraint("CK_T22_0", "\"Fence\">0");
                    table.CheckConstraint("CK_T22_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T22_Cause", "octet_length(\"Cause\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T22_DeploymentId", "\"DeploymentId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T22_Fence", "tc_finance.exact_integer(\"Fence\")");
                    table.CheckConstraint("CK_T22_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T22_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T22_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T22_WriterGrantId", "\"WriterGrantId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T22_WriterId", "\"WriterId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T22_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T22_1",
                        columns: x => new { x.DeploymentId, x.GenerationId },
                        principalSchema: "tc_finance",
                        principalTable: "RecoveryGenerations",
                        principalColumns: new[] { "DeploymentId", "GenerationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DomainDimensions",
                schema: "tc_finance",
                columns: table => new
                {
                    DomainId = table.Column<Guid>(type: "uuid", nullable: false),
                    DimensionCode = table.Column<int>(type: "integer", nullable: false),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitVersion = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T05", x => new { x.DomainId, x.DimensionCode });
                    table.UniqueConstraint("AK_T05_0", x => new { x.DomainId, x.DimensionCode, x.UnitId, x.UnitVersion });
                    table.CheckConstraint("CK_T05_0", "\"DimensionCode\" BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_T05_DomainId", "\"DomainId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T05_UnitId", "\"UnitId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T05_0",
                        column: x => x.DomainId,
                        principalSchema: "tc_finance",
                        principalTable: "AccountingDomains",
                        principalColumn: "DomainId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T05_1",
                        columns: x => new { x.UnitId, x.UnitVersion },
                        principalSchema: "tc_finance",
                        principalTable: "UnitDefinitions",
                        principalColumns: new[] { "UnitId", "UnitVersion" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ParentTradeIntents",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfigurationRevision = table.Column<Guid>(type: "uuid", nullable: false),
                    Direction = table.Column<int>(type: "integer", nullable: false),
                    DomainId = table.Column<Guid>(type: "uuid", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    InitialRisk = table.Column<BigInteger>(type: "numeric", nullable: false),
                    InstrumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    LegId = table.Column<Guid>(type: "uuid", nullable: true),
                    LifetimeGrantedRisk = table.Column<BigInteger>(type: "numeric", nullable: false),
                    Mode = table.Column<int>(type: "integer", nullable: false),
                    ProducingOperation = table.Column<Guid>(type: "uuid", nullable: false),
                    SignalId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false),
                    WriterGrantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T11", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ParentId });
                    table.UniqueConstraint("AK_T11_0", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.SourceId, x.SignalId });
                    table.UniqueConstraint("AK_T11_1", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ParentId, x.DomainId });
                    table.CheckConstraint("CK_T11_0", "\"Mode\"=1 AND \"LegId\" IS NULL");
                    table.CheckConstraint("CK_T11_1", "\"Direction\" IN (1,2)");
                    table.CheckConstraint("CK_T11_2", "\"InitialRisk\">=0 AND \"LifetimeGrantedRisk\">=0 AND \"LifetimeGrantedRisk\"<=\"InitialRisk\"");
                    table.CheckConstraint("CK_T11_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T11_ConfigurationRevision", "\"ConfigurationRevision\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T11_DomainId", "\"DomainId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T11_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T11_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T11_InitialRisk", "tc_finance.exact_integer(\"InitialRisk\")");
                    table.CheckConstraint("CK_T11_InstrumentId", "\"InstrumentId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T11_LegId", "\"LegId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T11_LifetimeGrantedRisk", "tc_finance.exact_integer(\"LifetimeGrantedRisk\")");
                    table.CheckConstraint("CK_T11_ParentId", "\"ParentId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T11_ProducingOperation", "\"ProducingOperation\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T11_SignalId", "\"SignalId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T11_SourceId", "\"SourceId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T11_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T11_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T11_Version", "tc_finance.exact_integer(\"Version\")");
                    table.CheckConstraint("CK_T11_WriterGrantId", "\"WriterGrantId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T11_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T11_1",
                        column: x => x.DomainId,
                        principalSchema: "tc_finance",
                        principalTable: "AccountingDomains",
                        principalColumn: "DomainId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuthorityEvents",
                schema: "tc_finance",
                columns: table => new
                {
                    AuthorityScope = table.Column<int>(type: "integer", nullable: false),
                    AuthorityKey = table.Column<Guid>(type: "uuid", nullable: false),
                    EventVersion = table.Column<BigInteger>(type: "numeric", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Cause = table.Column<byte[]>(type: "bytea", nullable: false),
                    Evidence = table.Column<byte[]>(type: "bytea", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: true),
                    PreviousHead = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T40", x => new { x.AuthorityScope, x.AuthorityKey, x.EventVersion });
                    table.CheckConstraint("CK_T40_0", "\"AuthorityScope\" BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_T40_1", "\"EventVersion\">0");
                    table.CheckConstraint("CK_T40_2", "\"AuthorityScope\"=3");
                    table.CheckConstraint("CK_T40_3", "\"AuthorityKey\"=\"AccountId\"");
                    table.CheckConstraint("CK_T40_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T40_ActorId", "\"ActorId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T40_AuthorityKey", "\"AuthorityKey\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T40_Cause", "octet_length(\"Cause\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T40_EventVersion", "tc_finance.exact_integer(\"EventVersion\")");
                    table.CheckConstraint("CK_T40_Evidence", "octet_length(\"Evidence\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T40_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T40_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T40_PreviousHead", "\"PreviousHead\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T40_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T40_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T40_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "AccountAuthorityHeads",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReservationPools",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    PoolId = table.Column<Guid>(type: "uuid", nullable: false),
                    BackingAuthorityId = table.Column<Guid>(type: "uuid", nullable: false),
                    DomainId = table.Column<Guid>(type: "uuid", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    ProducingOperation = table.Column<Guid>(type: "uuid", nullable: false),
                    Purpose = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false),
                    WriterGrantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T09", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.PoolId });
                    table.UniqueConstraint("AK_T09_0", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.DomainId, x.Purpose });
                    table.UniqueConstraint("AK_T09_1", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.PoolId, x.DomainId });
                    table.CheckConstraint("CK_T09_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T09_BackingAuthorityId", "\"BackingAuthorityId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T09_DomainId", "\"DomainId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T09_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T09_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T09_PoolId", "\"PoolId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T09_ProducingOperation", "\"ProducingOperation\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T09_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T09_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T09_Version", "tc_finance.exact_integer(\"Version\")");
                    table.CheckConstraint("CK_T09_WriterGrantId", "\"WriterGrantId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T09_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T09_1",
                        column: x => x.DomainId,
                        principalSchema: "tc_finance",
                        principalTable: "AccountingDomains",
                        principalColumn: "DomainId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T09_2",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "AccountAuthorityHeads",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinancialOutbox",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    MessageId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventKind = table.Column<int>(type: "integer", nullable: false),
                    EventOrdinal = table.Column<int>(type: "integer", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Payload = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T29", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.MessageId });
                    table.UniqueConstraint("AK_T29_0", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId, x.EventKind, x.EventOrdinal });
                    table.CheckConstraint("CK_T29_0", "\"EventOrdinal\">=0");
                    table.CheckConstraint("CK_T29_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T29_MessageId", "\"MessageId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T29_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T29_Payload", "octet_length(\"Payload\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T29_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T29_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T29_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T29_1",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId },
                        principalSchema: "tc_finance",
                        principalTable: "FinancialOperationReceipts",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperationSeals",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CanonicalWriteSet = table.Column<byte[]>(type: "bytea", nullable: false),
                    Digest = table.Column<byte[]>(type: "bytea", nullable: false),
                    EffectCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T21", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId });
                    table.CheckConstraint("CK_T21_0", "\"EffectCount\" BETWEEN 0 AND 128");
                    table.CheckConstraint("CK_T21_1", "octet_length(\"Digest\")=32");
                    table.CheckConstraint("CK_T21_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T21_CanonicalWriteSet", "octet_length(\"CanonicalWriteSet\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T21_Digest", "octet_length(\"Digest\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T21_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T21_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T21_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T21_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T21_1",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId },
                        principalSchema: "tc_finance",
                        principalTable: "FinancialOperationReceipts",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperationSourceUses",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceNamespace = table.Column<byte[]>(type: "bytea", nullable: false),
                    CanonicalSourceId = table.Column<byte[]>(type: "bytea", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginalEvidence = table.Column<byte[]>(type: "bytea", nullable: false),
                    OriginalRevision = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T39", x => new { x.UserId, x.VenueAccountId, x.SourceNamespace, x.CanonicalSourceId });
                    table.CheckConstraint("CK_T39_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T39_CanonicalSourceId", "octet_length(\"CanonicalSourceId\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T39_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T39_OriginalEvidence", "octet_length(\"OriginalEvidence\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T39_OriginalRevision", "octet_length(\"OriginalRevision\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T39_SourceNamespace", "octet_length(\"SourceNamespace\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T39_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T39_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T39_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T39_1",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId },
                        principalSchema: "tc_finance",
                        principalTable: "FinancialOperationReceipts",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SecurityAuditEvents",
                schema: "tc_finance",
                columns: table => new
                {
                    AuditEventId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorKind = table.Column<int>(type: "integer", nullable: false),
                    AttemptToken = table.Column<Guid>(type: "uuid", nullable: true),
                    Evidence = table.Column<byte[]>(type: "bytea", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    ObservedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T41", x => x.AuditEventId);
                    table.CheckConstraint("CK_T41_0", "\"OperationId\" IS NULL OR (\"UserId\" IS NOT NULL AND \"AccountId\" IS NOT NULL AND \"VenueAccountId\" IS NOT NULL)");
                    table.CheckConstraint("CK_T41_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T41_ActorId", "\"ActorId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T41_AttemptToken", "\"AttemptToken\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T41_AuditEventId", "\"AuditEventId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T41_Evidence", "octet_length(\"Evidence\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T41_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T41_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T41_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T41_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId },
                        principalSchema: "tc_finance",
                        principalTable: "FinancialOperationReceipts",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperationAttemptFacts",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptNumber = table.Column<int>(type: "integer", nullable: false),
                    FactOrdinal = table.Column<int>(type: "integer", nullable: false),
                    AttemptToken = table.Column<Guid>(type: "uuid", nullable: false),
                    Evidence = table.Column<byte[]>(type: "bytea", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    ObservedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T32", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId, x.AttemptNumber, x.FactOrdinal });
                    table.UniqueConstraint("AK_T32_0", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.AttemptToken, x.FactOrdinal });
                    table.CheckConstraint("CK_T32_0", "\"AttemptNumber\"=1");
                    table.CheckConstraint("CK_T32_1", "\"FactOrdinal\">=0");
                    table.CheckConstraint("CK_T32_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T32_AttemptToken", "\"AttemptToken\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T32_Evidence", "octet_length(\"Evidence\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T32_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T32_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T32_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T32_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T32_1",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId },
                        principalSchema: "tc_finance",
                        principalTable: "OperationControls",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WriterAuthorityHeads",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false),
                    WriterGrantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T23", x => new { x.UserId, x.AccountId, x.VenueAccountId });
                    table.CheckConstraint("CK_T23_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T23_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T23_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T23_Version", "tc_finance.exact_integer(\"Version\")");
                    table.CheckConstraint("CK_T23_WriterGrantId", "\"WriterGrantId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T23_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T23_1",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.WriterGrantId },
                        principalSchema: "tc_finance",
                        principalTable: "WriterGrants",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "WriterGrantId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EntryStages",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: false),
                    StageId = table.Column<Guid>(type: "uuid", nullable: false),
                    AllocationRevision = table.Column<Guid>(type: "uuid", nullable: false),
                    DeadlineUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FilledQuantity = table.Column<BigInteger>(type: "numeric", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    Ordinal = table.Column<int>(type: "integer", nullable: false),
                    PendingQuantity = table.Column<BigInteger>(type: "numeric", nullable: false),
                    PlannedQuantity = table.Column<BigInteger>(type: "numeric", nullable: false),
                    ProducingOperation = table.Column<Guid>(type: "uuid", nullable: false),
                    ReceivedUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ValidatedReceipt = table.Column<byte[]>(type: "bytea", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false),
                    WriterGrantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T12", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ParentId, x.StageId });
                    table.UniqueConstraint("AK_T12_0", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.StageId });
                    table.UniqueConstraint("AK_T12_1", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ParentId, x.Ordinal });
                    table.CheckConstraint("CK_T12_0", "\"Ordinal\">=0");
                    table.CheckConstraint("CK_T12_1", "\"FilledQuantity\">=0 AND \"PendingQuantity\">=0 AND \"PlannedQuantity\">=0");
                    table.CheckConstraint("CK_T12_2", "\"DeadlineUtc\">=\"ReceivedUtc\"");
                    table.CheckConstraint("CK_T12_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T12_AllocationRevision", "\"AllocationRevision\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T12_FilledQuantity", "tc_finance.exact_integer(\"FilledQuantity\")");
                    table.CheckConstraint("CK_T12_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T12_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T12_ParentId", "\"ParentId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T12_PendingQuantity", "tc_finance.exact_integer(\"PendingQuantity\")");
                    table.CheckConstraint("CK_T12_PlannedQuantity", "tc_finance.exact_integer(\"PlannedQuantity\")");
                    table.CheckConstraint("CK_T12_ProducingOperation", "\"ProducingOperation\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T12_StageId", "\"StageId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T12_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T12_ValidatedReceipt", "octet_length(\"ValidatedReceipt\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T12_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T12_Version", "tc_finance.exact_integer(\"Version\")");
                    table.CheckConstraint("CK_T12_WriterGrantId", "\"WriterGrantId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T12_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T12_1",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ParentId },
                        principalSchema: "tc_finance",
                        principalTable: "ParentTradeIntents",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ParentId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PoolBalances",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    PoolId = table.Column<Guid>(type: "uuid", nullable: false),
                    DimensionCode = table.Column<int>(type: "integer", nullable: false),
                    Available = table.Column<BigInteger>(type: "numeric", nullable: false),
                    Consumed = table.Column<BigInteger>(type: "numeric", nullable: false),
                    DomainId = table.Column<Guid>(type: "uuid", nullable: false),
                    Encumbered = table.Column<BigInteger>(type: "numeric", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    ProducingOperation = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitVersion = table.Column<long>(type: "bigint", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false),
                    WriterGrantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T10", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.PoolId, x.DimensionCode });
                    table.CheckConstraint("CK_T10_0", "\"Available\">=0 AND \"Encumbered\">=0 AND \"Consumed\">=0");
                    table.CheckConstraint("CK_T10_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T10_Available", "tc_finance.exact_integer(\"Available\")");
                    table.CheckConstraint("CK_T10_Consumed", "tc_finance.exact_integer(\"Consumed\")");
                    table.CheckConstraint("CK_T10_DomainId", "\"DomainId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T10_Encumbered", "tc_finance.exact_integer(\"Encumbered\")");
                    table.CheckConstraint("CK_T10_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T10_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T10_PoolId", "\"PoolId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T10_ProducingOperation", "\"ProducingOperation\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T10_UnitId", "\"UnitId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T10_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T10_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T10_Version", "tc_finance.exact_integer(\"Version\")");
                    table.CheckConstraint("CK_T10_WriterGrantId", "\"WriterGrantId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T10_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T10_1",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.PoolId, x.DomainId },
                        principalSchema: "tc_finance",
                        principalTable: "ReservationPools",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "PoolId", "DomainId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T10_2",
                        columns: x => new { x.DomainId, x.DimensionCode, x.UnitId, x.UnitVersion },
                        principalSchema: "tc_finance",
                        principalTable: "DomainDimensions",
                        principalColumns: new[] { "DomainId", "DimensionCode", "UnitId", "UnitVersion" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OutboxDeliveryState",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    MessageId = table.Column<Guid>(type: "uuid", nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    LeaseUntilUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    NextDueUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T30", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.MessageId });
                    table.CheckConstraint("CK_T30_0", "\"Attempts\">=0");
                    table.CheckConstraint("CK_T30_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T30_MessageId", "\"MessageId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T30_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T30_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T30_Version", "tc_finance.exact_integer(\"Version\")");
                    table.ForeignKey(
                        name: "FK_T30_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T30_1",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.MessageId },
                        principalSchema: "tc_finance",
                        principalTable: "FinancialOutbox",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "MessageId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttributionRecords",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttributionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<BigInteger>(type: "numeric", nullable: false),
                    Canonical = table.Column<bool>(type: "boolean", nullable: false),
                    EpochId = table.Column<Guid>(type: "uuid", nullable: false),
                    NonUseEvidenceId = table.Column<Guid>(type: "uuid", nullable: true),
                    ObservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PredecessorRevision = table.Column<BigInteger>(type: "numeric", nullable: true),
                    Quantity = table.Column<BigInteger>(type: "numeric", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceFillId = table.Column<Guid>(type: "uuid", nullable: true),
                    Vector = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T38", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.AttributionId, x.Revision });
                    table.CheckConstraint("CK_T38_0", "(\"SourceFillId\" IS NULL)<>(\"NonUseEvidenceId\" IS NULL)");
                    table.CheckConstraint("CK_T38_1", "\"Quantity\">=0 AND \"Revision\">0");
                    table.CheckConstraint("CK_T38_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T38_AttributionId", "\"AttributionId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T38_EpochId", "\"EpochId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T38_NonUseEvidenceId", "\"NonUseEvidenceId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T38_ObservationId", "\"ObservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T38_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T38_PredecessorRevision", "tc_finance.exact_integer(\"PredecessorRevision\")");
                    table.CheckConstraint("CK_T38_Quantity", "tc_finance.exact_integer(\"Quantity\")");
                    table.CheckConstraint("CK_T38_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T38_Revision", "tc_finance.exact_integer(\"Revision\")");
                    table.CheckConstraint("CK_T38_SourceFillId", "\"SourceFillId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T38_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T38_Vector", "octet_length(\"Vector\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T38_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T38_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T38_3",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.AttributionId, x.PredecessorRevision },
                        principalSchema: "tc_finance",
                        principalTable: "AttributionRecords",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "AttributionId", "Revision" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T38_4",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId },
                        principalSchema: "tc_finance",
                        principalTable: "FinancialOperationReceipts",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DependencyBuckets",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DependencyVersion = table.Column<long>(type: "bigint", nullable: false),
                    BucketId = table.Column<byte[]>(type: "bytea", nullable: false),
                    DimensionCode = table.Column<int>(type: "integer", nullable: false),
                    Amount = table.Column<BigInteger>(type: "numeric", nullable: false),
                    DomainId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitVersion = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T36", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.DependencyVersion, x.BucketId, x.DimensionCode });
                    table.CheckConstraint("CK_T36_0", "\"Amount\">=0");
                    table.CheckConstraint("CK_T36_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T36_Amount", "tc_finance.exact_integer(\"Amount\")");
                    table.CheckConstraint("CK_T36_BucketId", "octet_length(\"BucketId\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T36_DomainId", "\"DomainId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T36_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T36_UnitId", "\"UnitId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T36_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T36_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T36_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T36_2",
                        columns: x => new { x.DomainId, x.DimensionCode, x.UnitId, x.UnitVersion },
                        principalSchema: "tc_finance",
                        principalTable: "DomainDimensions",
                        principalColumns: new[] { "DomainId", "DimensionCode", "UnitId", "UnitVersion" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DependencyEdges",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DependencyVersion = table.Column<long>(type: "bigint", nullable: false),
                    EdgeOrdinal = table.Column<int>(type: "integer", nullable: false),
                    FromMemberId = table.Column<byte[]>(type: "bytea", nullable: false),
                    ToMemberId = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T35", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.DependencyVersion, x.EdgeOrdinal });
                    table.CheckConstraint("CK_T35_0", "\"EdgeOrdinal\" BETWEEN 0 AND 63");
                    table.CheckConstraint("CK_T35_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T35_FromMemberId", "octet_length(\"FromMemberId\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T35_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T35_ToMemberId", "octet_length(\"ToMemberId\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T35_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T35_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T35_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DependencyMembers",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DependencyVersion = table.Column<long>(type: "bigint", nullable: false),
                    MemberId = table.Column<byte[]>(type: "bytea", nullable: false),
                    CanonicalContent = table.Column<byte[]>(type: "bytea", nullable: false),
                    ObligationId = table.Column<Guid>(type: "uuid", nullable: true),
                    OrderGeneration = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    PositionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProtectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    Purpose = table.Column<int>(type: "integer", nullable: false),
                    State = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T34", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.DependencyVersion, x.MemberId });
                    table.CheckConstraint("CK_T34_0", "\"State\" BETWEEN 0 AND 4");
                    table.CheckConstraint("CK_T34_1", "\"Purpose\" BETWEEN 0 AND 4");
                    table.CheckConstraint("CK_T34_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T34_CanonicalContent", "octet_length(\"CanonicalContent\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T34_MemberId", "octet_length(\"MemberId\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T34_ObligationId", "\"ObligationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T34_OrderGeneration", "\"OrderGeneration\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T34_OrderId", "\"OrderId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T34_PositionId", "\"PositionId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T34_ProtectionId", "\"ProtectionId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T34_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T34_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T34_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T34_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T34_2",
                        columns: x => new { x.UserId, x.AccountId, x.PositionId },
                        principalSchema: "public",
                        principalTable: "PaperPositions",
                        principalColumns: new[] { "UserId", "AccountId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T34_3",
                        columns: x => new { x.UserId, x.ProtectionId },
                        principalSchema: "public",
                        principalTable: "PaperProtections",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T34_4",
                        columns: x => new { x.UserId, x.AccountId, x.OrderId },
                        principalSchema: "public",
                        principalTable: "PaperOrders",
                        principalColumns: new[] { "UserId", "AccountId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DependencyObservations",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DependencyVersion = table.Column<long>(type: "bigint", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginalBytes = table.Column<byte[]>(type: "bytea", nullable: false),
                    PredecessorId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<byte[]>(type: "bytea", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T37", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.ObservationId });
                    table.CheckConstraint("CK_T37_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T37_ObservationId", "\"ObservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T37_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T37_OriginalBytes", "octet_length(\"OriginalBytes\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T37_PredecessorId", "\"PredecessorId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T37_Reason", "octet_length(\"Reason\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T37_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T37_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T37_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T37_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T37_2",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.PredecessorId },
                        principalSchema: "tc_finance",
                        principalTable: "DependencyObservations",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "ObservationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T37_3",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId },
                        principalSchema: "tc_finance",
                        principalTable: "FinancialOperationReceipts",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DependencySnapshots",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    DependencyVersion = table.Column<long>(type: "bigint", nullable: false),
                    BoundaryUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CanonicalBytes = table.Column<byte[]>(type: "bytea", nullable: false),
                    Complete = table.Column<bool>(type: "boolean", nullable: false),
                    Digest = table.Column<byte[]>(type: "bytea", nullable: false),
                    DomainId = table.Column<Guid>(type: "uuid", nullable: false),
                    EdgeCount = table.Column<int>(type: "integer", nullable: false),
                    EpochId = table.Column<Guid>(type: "uuid", nullable: false),
                    LifecycleHead = table.Column<Guid>(type: "uuid", nullable: false),
                    NodeCount = table.Column<int>(type: "integer", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordCount = table.Column<int>(type: "integer", nullable: false),
                    WorkBytes = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T33", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.DependencyVersion });
                    table.UniqueConstraint("AK_T33_0", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.DependencyVersion, x.EpochId });
                    table.UniqueConstraint("AK_T33_1", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.DependencyVersion, x.DomainId });
                    table.CheckConstraint("CK_T33_0", "\"DependencyVersion\">0");
                    table.CheckConstraint("CK_T33_1", "\"NodeCount\" BETWEEN 0 AND 32");
                    table.CheckConstraint("CK_T33_2", "\"EdgeCount\" BETWEEN 0 AND 64");
                    table.CheckConstraint("CK_T33_3", "\"RecordCount\" BETWEEN 0 AND 128");
                    table.CheckConstraint("CK_T33_4", "octet_length(\"Digest\")=32");
                    table.CheckConstraint("CK_T33_5", "octet_length(\"CanonicalBytes\")<=65536");
                    table.CheckConstraint("CK_T33_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T33_CanonicalBytes", "octet_length(\"CanonicalBytes\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T33_Digest", "octet_length(\"Digest\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T33_DomainId", "\"DomainId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T33_EpochId", "\"EpochId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T33_LifecycleHead", "\"LifecycleHead\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T33_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T33_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T33_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T33_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T33_WorkBytes", "octet_length(\"WorkBytes\") BETWEEN 1 AND 1048576");
                    table.ForeignKey(
                        name: "FK_T33_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T33_2",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId },
                        principalSchema: "tc_finance",
                        principalTable: "FinancialOperationReceipts",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperationEffects",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectOrdinal = table.Column<int>(type: "integer", nullable: false),
                    AfterHead = table.Column<Guid>(type: "uuid", nullable: false),
                    BeforeHead = table.Column<Guid>(type: "uuid", nullable: false),
                    EventVersion = table.Column<BigInteger>(type: "numeric", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T20", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId, x.EffectOrdinal });
                    table.CheckConstraint("CK_T20_0", "\"EffectOrdinal\" BETWEEN 0 AND 127");
                    table.CheckConstraint("CK_T20_1", "\"Kind\"=1");
                    table.CheckConstraint("CK_T20_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T20_AfterHead", "\"AfterHead\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T20_BeforeHead", "\"BeforeHead\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T20_EventVersion", "tc_finance.exact_integer(\"EventVersion\")");
                    table.CheckConstraint("CK_T20_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T20_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T20_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T20_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T20_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T20_2",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId },
                        principalSchema: "tc_finance",
                        principalTable: "FinancialOperationReceipts",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProtectedCloseObligations",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObligationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Certificate = table.Column<byte[]>(type: "bytea", nullable: false),
                    DependencyId = table.Column<byte[]>(type: "bytea", nullable: false),
                    EpochId = table.Column<Guid>(type: "uuid", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: false),
                    PositionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProducingOperation = table.Column<Guid>(type: "uuid", nullable: false),
                    ProtectionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RetainedVector = table.Column<byte[]>(type: "bytea", nullable: false),
                    StageId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false),
                    WriterGrantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T16", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ObligationId });
                    table.UniqueConstraint("AK_T16_0", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.DependencyId });
                    table.CheckConstraint("CK_T16_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T16_Certificate", "octet_length(\"Certificate\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T16_DependencyId", "octet_length(\"DependencyId\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T16_EpochId", "\"EpochId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T16_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T16_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T16_ObligationId", "\"ObligationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T16_ParentId", "\"ParentId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T16_PositionId", "\"PositionId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T16_ProducingOperation", "\"ProducingOperation\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T16_ProtectionId", "\"ProtectionId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T16_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T16_RetainedVector", "octet_length(\"RetainedVector\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T16_StageId", "\"StageId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T16_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T16_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T16_Version", "tc_finance.exact_integer(\"Version\")");
                    table.CheckConstraint("CK_T16_WriterGrantId", "\"WriterGrantId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T16_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T16_2",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ParentId, x.StageId },
                        principalSchema: "tc_finance",
                        principalTable: "EntryStages",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ParentId", "StageId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T16_3",
                        columns: x => new { x.UserId, x.AccountId, x.PositionId },
                        principalSchema: "public",
                        principalTable: "PaperPositions",
                        principalColumns: new[] { "UserId", "AccountId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T16_4",
                        columns: x => new { x.UserId, x.ProtectionId },
                        principalSchema: "public",
                        principalTable: "PaperProtections",
                        principalColumns: new[] { "UserId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecoveryManifestMembers",
                schema: "tc_finance",
                columns: table => new
                {
                    ManifestId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberOrdinal = table.Column<int>(type: "integer", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CanonicalMembership = table.Column<byte[]>(type: "bytea", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T28", x => new { x.ManifestId, x.MemberOrdinal });
                    table.UniqueConstraint("AK_T28_0", x => new { x.ManifestId, x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.Version });
                    table.CheckConstraint("CK_T28_0", "\"MemberOrdinal\">=0");
                    table.CheckConstraint("CK_T28_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T28_CanonicalMembership", "octet_length(\"CanonicalMembership\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T28_ManifestId", "\"ManifestId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T28_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T28_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T28_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T28_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T28_Version", "tc_finance.exact_integer(\"Version\")");
                    table.ForeignKey(
                        name: "FK_T28_0",
                        column: x => x.ManifestId,
                        principalSchema: "tc_finance",
                        principalTable: "RecoveryManifests",
                        principalColumn: "ManifestId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReservationBalances",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    EpochId = table.Column<Guid>(type: "uuid", nullable: false),
                    DimensionCode = table.Column<int>(type: "integer", nullable: false),
                    Consumed = table.Column<BigInteger>(type: "numeric", nullable: false),
                    DomainId = table.Column<Guid>(type: "uuid", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Granted = table.Column<BigInteger>(type: "numeric", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    ProducingOperation = table.Column<Guid>(type: "uuid", nullable: false),
                    Released = table.Column<BigInteger>(type: "numeric", nullable: false),
                    Remaining = table.Column<BigInteger>(type: "numeric", nullable: false),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitVersion = table.Column<long>(type: "bigint", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false),
                    WriterGrantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T15", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.EpochId, x.DimensionCode });
                    table.CheckConstraint("CK_T15_0", "\"Granted\">=0 AND \"Remaining\">=0 AND \"Consumed\">=0 AND \"Released\">=0");
                    table.CheckConstraint("CK_T15_1", "\"Granted\"=\"Remaining\"+\"Consumed\"+\"Released\"");
                    table.CheckConstraint("CK_T15_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T15_Consumed", "tc_finance.exact_integer(\"Consumed\")");
                    table.CheckConstraint("CK_T15_DomainId", "\"DomainId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T15_EpochId", "\"EpochId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T15_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T15_Granted", "tc_finance.exact_integer(\"Granted\")");
                    table.CheckConstraint("CK_T15_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T15_ProducingOperation", "\"ProducingOperation\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T15_Released", "tc_finance.exact_integer(\"Released\")");
                    table.CheckConstraint("CK_T15_Remaining", "tc_finance.exact_integer(\"Remaining\")");
                    table.CheckConstraint("CK_T15_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T15_UnitId", "\"UnitId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T15_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T15_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T15_Version", "tc_finance.exact_integer(\"Version\")");
                    table.CheckConstraint("CK_T15_WriterGrantId", "\"WriterGrantId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T15_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T15_2",
                        columns: x => new { x.DomainId, x.DimensionCode, x.UnitId, x.UnitVersion },
                        principalSchema: "tc_finance",
                        principalTable: "DomainDimensions",
                        principalColumns: new[] { "DomainId", "DimensionCode", "UnitId", "UnitVersion" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReservationCheckpoints",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false),
                    CanonicalProjection = table.Column<byte[]>(type: "bytea", nullable: false),
                    EpochId = table.Column<Guid>(type: "uuid", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProfileHash = table.Column<byte[]>(type: "bytea", nullable: false),
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProfileVersion = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T26", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.Version });
                    table.CheckConstraint("CK_T26_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T26_CanonicalProjection", "octet_length(\"CanonicalProjection\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T26_EpochId", "\"EpochId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T26_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T26_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T26_ProfileHash", "octet_length(\"ProfileHash\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T26_ProfileId", "\"ProfileId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T26_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T26_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T26_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T26_Version", "tc_finance.exact_integer(\"Version\")");
                    table.ForeignKey(
                        name: "FK_T26_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T26_2",
                        columns: x => new { x.ProfileId, x.ProfileVersion, x.ProfileHash },
                        principalSchema: "tc_finance",
                        principalTable: "CapacityProfileHistory",
                        principalColumns: new[] { "ProfileId", "ProfileVersion", "ProfileHash" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T26_3",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId },
                        principalSchema: "tc_finance",
                        principalTable: "FinancialOperationReceipts",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReservationEpochs",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    EpochId = table.Column<Guid>(type: "uuid", nullable: false),
                    AdmissionOperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Certificate = table.Column<byte[]>(type: "bytea", nullable: false),
                    DomainId = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginalEnvelope = table.Column<byte[]>(type: "bytea", nullable: false),
                    PredecessorEpochId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProfileHash = table.Column<byte[]>(type: "bytea", nullable: false),
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProfileVersion = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T14", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.EpochId });
                    table.UniqueConstraint("AK_T14_0", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.EpochId, x.DomainId });
                    table.CheckConstraint("CK_T14_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T14_AdmissionOperationId", "\"AdmissionOperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T14_Certificate", "octet_length(\"Certificate\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T14_DomainId", "\"DomainId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T14_EpochId", "\"EpochId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T14_OriginalEnvelope", "octet_length(\"OriginalEnvelope\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T14_PredecessorEpochId", "\"PredecessorEpochId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T14_ProfileHash", "octet_length(\"ProfileHash\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T14_ProfileId", "\"ProfileId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T14_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T14_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T14_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T14_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T14_2",
                        columns: x => new { x.DomainId, x.ProfileId, x.ProfileVersion, x.ProfileHash },
                        principalSchema: "tc_finance",
                        principalTable: "AccountingDomains",
                        principalColumns: new[] { "DomainId", "ProfileId", "ProfileVersion", "ProfileHash" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T14_3",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.PredecessorEpochId },
                        principalSchema: "tc_finance",
                        principalTable: "ReservationEpochs",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T14_4",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.AdmissionOperationId },
                        principalSchema: "tc_finance",
                        principalTable: "FinancialOperationReceipts",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReservationEvents",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventVersion = table.Column<BigInteger>(type: "numeric", nullable: false),
                    CanonicalEvidence = table.Column<byte[]>(type: "bytea", nullable: false),
                    DomainId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectOrdinal = table.Column<int>(type: "integer", nullable: false),
                    EpochId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    Grammar = table.Column<byte[]>(type: "bytea", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PreviousHead = table.Column<Guid>(type: "uuid", nullable: false),
                    PreviousVersion = table.Column<BigInteger>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T17", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.EventVersion });
                    table.UniqueConstraint("AK_T17_0", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.EventId });
                    table.UniqueConstraint("AK_T17_1", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId, x.ReservationId, x.EffectOrdinal });
                    table.UniqueConstraint("AK_T17_2", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.EventVersion, x.DomainId });
                    table.CheckConstraint("CK_T17_0", "\"EventVersion\">0 AND \"PreviousVersion\"=\"EventVersion\"-1");
                    table.CheckConstraint("CK_T17_1", "\"EffectOrdinal\">=0");
                    table.CheckConstraint("CK_T17_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T17_CanonicalEvidence", "octet_length(\"CanonicalEvidence\") BETWEEN 1 AND 1048576");
                    table.CheckConstraint("CK_T17_DomainId", "\"DomainId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T17_EpochId", "\"EpochId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T17_EventId", "\"EventId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T17_EventVersion", "tc_finance.exact_integer(\"EventVersion\")");
                    table.CheckConstraint("CK_T17_Grammar", "octet_length(\"Grammar\") BETWEEN 1 AND 256");
                    table.CheckConstraint("CK_T17_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T17_OperationId", "\"OperationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T17_PreviousHead", "\"PreviousHead\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T17_PreviousVersion", "tc_finance.exact_integer(\"PreviousVersion\")");
                    table.CheckConstraint("CK_T17_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T17_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T17_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T17_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T17_1",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.EpochId },
                        principalSchema: "tc_finance",
                        principalTable: "ReservationEpochs",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T17_2",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.OperationId },
                        principalSchema: "tc_finance",
                        principalTable: "FinancialOperationReceipts",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T17_3",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.EpochId, x.DomainId },
                        principalSchema: "tc_finance",
                        principalTable: "ReservationEpochs",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Reservations",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActiveEpochId = table.Column<Guid>(type: "uuid", nullable: false),
                    DomainId = table.Column<Guid>(type: "uuid", nullable: false),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Head = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProducingOperation = table.Column<Guid>(type: "uuid", nullable: false),
                    Purpose = table.Column<int>(type: "integer", nullable: false),
                    StageId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<BigInteger>(type: "numeric", nullable: false),
                    WriterGrantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T13", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId });
                    table.UniqueConstraint("AK_T13_0", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.StageId, x.Purpose });
                    table.UniqueConstraint("AK_T13_1", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.DomainId });
                    table.CheckConstraint("CK_T13_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T13_ActiveEpochId", "\"ActiveEpochId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T13_DomainId", "\"DomainId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T13_GenerationId", "\"GenerationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T13_Head", "\"Head\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T13_ParentId", "\"ParentId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T13_ProducingOperation", "\"ProducingOperation\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T13_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T13_StageId", "\"StageId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T13_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T13_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T13_Version", "tc_finance.exact_integer(\"Version\")");
                    table.CheckConstraint("CK_T13_WriterGrantId", "\"WriterGrantId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T13_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T13_1",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ParentId, x.StageId },
                        principalSchema: "tc_finance",
                        principalTable: "EntryStages",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ParentId", "StageId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T13_2",
                        column: x => x.DomainId,
                        principalSchema: "tc_finance",
                        principalTable: "AccountingDomains",
                        principalColumn: "DomainId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T13_3",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.ActiveEpochId },
                        principalSchema: "tc_finance",
                        principalTable: "ReservationEpochs",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T13_4",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ParentId, x.DomainId },
                        principalSchema: "tc_finance",
                        principalTable: "ParentTradeIntents",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ParentId", "DomainId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReservationEventAmounts",
                schema: "tc_finance",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventVersion = table.Column<BigInteger>(type: "numeric", nullable: false),
                    DimensionCode = table.Column<int>(type: "integer", nullable: false),
                    ConsumedDelta = table.Column<BigInteger>(type: "numeric", nullable: false),
                    DomainId = table.Column<Guid>(type: "uuid", nullable: false),
                    GrantedDelta = table.Column<BigInteger>(type: "numeric", nullable: false),
                    ReleasedDelta = table.Column<BigInteger>(type: "numeric", nullable: false),
                    RemainingDelta = table.Column<BigInteger>(type: "numeric", nullable: false),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnitVersion = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_T18", x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.EventVersion, x.DimensionCode });
                    table.CheckConstraint("CK_T18_AccountId", "\"AccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T18_ConsumedDelta", "tc_finance.exact_integer(\"ConsumedDelta\")");
                    table.CheckConstraint("CK_T18_DomainId", "\"DomainId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T18_EventVersion", "tc_finance.exact_integer(\"EventVersion\")");
                    table.CheckConstraint("CK_T18_GrantedDelta", "tc_finance.exact_integer(\"GrantedDelta\")");
                    table.CheckConstraint("CK_T18_ReleasedDelta", "tc_finance.exact_integer(\"ReleasedDelta\")");
                    table.CheckConstraint("CK_T18_RemainingDelta", "tc_finance.exact_integer(\"RemainingDelta\")");
                    table.CheckConstraint("CK_T18_ReservationId", "\"ReservationId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T18_UnitId", "\"UnitId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T18_UserId", "\"UserId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.CheckConstraint("CK_T18_VenueAccountId", "\"VenueAccountId\"<>'00000000-0000-0000-0000-000000000000'::uuid");
                    table.ForeignKey(
                        name: "FK_T18_0",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId },
                        principalSchema: "tc_finance",
                        principalTable: "OwnedVenueBindings",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T18_1",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.EventVersion },
                        principalSchema: "tc_finance",
                        principalTable: "ReservationEvents",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T18_2",
                        columns: x => new { x.DomainId, x.DimensionCode, x.UnitId, x.UnitVersion },
                        principalSchema: "tc_finance",
                        principalTable: "DomainDimensions",
                        principalColumns: new[] { "DomainId", "DimensionCode", "UnitId", "UnitVersion" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_T18_3",
                        columns: x => new { x.UserId, x.AccountId, x.VenueAccountId, x.ReservationId, x.EventVersion, x.DomainId },
                        principalSchema: "tc_finance",
                        principalTable: "ReservationEvents",
                        principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion", "DomainId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountingDomains_ProfileId_ProfileVersion_ProfileHash",
                schema: "tc_finance",
                table: "AccountingDomains",
                columns: new[] { "ProfileId", "ProfileVersion", "ProfileHash" });

            migrationBuilder.CreateIndex(
                name: "IX_AttributionRecords_UserId_AccountId_VenueAccountId_Attribut~",
                schema: "tc_finance",
                table: "AttributionRecords",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "AttributionId", "PredecessorRevision" });

            migrationBuilder.CreateIndex(
                name: "IX_AttributionRecords_UserId_AccountId_VenueAccountId_Operatio~",
                schema: "tc_finance",
                table: "AttributionRecords",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" });

            migrationBuilder.CreateIndex(
                name: "IX_AttributionRecords_UserId_AccountId_VenueAccountId_Reserva~1",
                schema: "tc_finance",
                table: "AttributionRecords",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "ObservationId" });

            migrationBuilder.CreateIndex(
                name: "IX_AttributionRecords_UserId_AccountId_VenueAccountId_Reservat~",
                schema: "tc_finance",
                table: "AttributionRecords",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" });

            migrationBuilder.CreateIndex(
                name: "IX_AuthorityEvents_UserId_AccountId_VenueAccountId",
                schema: "tc_finance",
                table: "AuthorityEvents",
                columns: new[] { "UserId", "AccountId", "VenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_AuthorizationAuthorityHeads_UserId_AccountId_VenueAccountId",
                schema: "tc_finance",
                table: "AuthorizationAuthorityHeads",
                columns: new[] { "UserId", "AccountId", "VenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_DependencyBuckets_DomainId_DimensionCode_UnitId_UnitVersion",
                schema: "tc_finance",
                table: "DependencyBuckets",
                columns: new[] { "DomainId", "DimensionCode", "UnitId", "UnitVersion" });

            migrationBuilder.CreateIndex(
                name: "IX_DependencyBuckets_UserId_AccountId_VenueAccountId_Reservati~",
                schema: "tc_finance",
                table: "DependencyBuckets",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "DomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_DependencyEdges_UserId_AccountId_VenueAccountId_Reservatio~1",
                schema: "tc_finance",
                table: "DependencyEdges",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "ToMemberId" });

            migrationBuilder.CreateIndex(
                name: "IX_DependencyEdges_UserId_AccountId_VenueAccountId_Reservation~",
                schema: "tc_finance",
                table: "DependencyEdges",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "FromMemberId" });

            migrationBuilder.CreateIndex(
                name: "IX_DependencyMembers_UserId_AccountId_OrderId",
                schema: "tc_finance",
                table: "DependencyMembers",
                columns: new[] { "UserId", "AccountId", "OrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_DependencyMembers_UserId_AccountId_PositionId",
                schema: "tc_finance",
                table: "DependencyMembers",
                columns: new[] { "UserId", "AccountId", "PositionId" });

            migrationBuilder.CreateIndex(
                name: "IX_DependencyMembers_UserId_AccountId_VenueAccountId_Obligatio~",
                schema: "tc_finance",
                table: "DependencyMembers",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ObligationId" });

            migrationBuilder.CreateIndex(
                name: "IX_DependencyMembers_UserId_ProtectionId",
                schema: "tc_finance",
                table: "DependencyMembers",
                columns: new[] { "UserId", "ProtectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_DependencyObservations_UserId_AccountId_VenueAccountId_Oper~",
                schema: "tc_finance",
                table: "DependencyObservations",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" });

            migrationBuilder.CreateIndex(
                name: "IX_DependencyObservations_UserId_AccountId_VenueAccountId_Rese~",
                schema: "tc_finance",
                table: "DependencyObservations",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "PredecessorId" });

            migrationBuilder.CreateIndex(
                name: "IX_T37_0",
                schema: "tc_finance",
                table: "DependencyObservations",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion" });

            migrationBuilder.CreateIndex(
                name: "IX_DependencySnapshots_UserId_AccountId_VenueAccountId_Operati~",
                schema: "tc_finance",
                table: "DependencySnapshots",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" });

            migrationBuilder.CreateIndex(
                name: "IX_DependencySnapshots_UserId_AccountId_VenueAccountId_Reserva~",
                schema: "tc_finance",
                table: "DependencySnapshots",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_DomainDimensions_UnitId_UnitVersion",
                schema: "tc_finance",
                table: "DomainDimensions",
                columns: new[] { "UnitId", "UnitVersion" });

            migrationBuilder.CreateIndex(
                name: "IX_FinancialOperationReceipts_ProfileId_ProfileVersion_Profile~",
                schema: "tc_finance",
                table: "FinancialOperationReceipts",
                columns: new[] { "ProfileId", "ProfileVersion", "ProfileHash" });

            migrationBuilder.CreateIndex(
                name: "IX_OperationEffects_UserId_AccountId_VenueAccountId_Reservatio~",
                schema: "tc_finance",
                table: "OperationEffects",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion" });

            migrationBuilder.CreateIndex(
                name: "IX_OperationSourceUses_UserId_AccountId_VenueAccountId_Operati~",
                schema: "tc_finance",
                table: "OperationSourceUses",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" });

            migrationBuilder.CreateIndex(
                name: "IX_T30_0",
                schema: "tc_finance",
                table: "OutboxDeliveryState",
                columns: new[] { "Status", "NextDueUtc", "UserId", "AccountId", "VenueAccountId", "MessageId" });

            migrationBuilder.CreateIndex(
                name: "IX_T01_0",
                schema: "tc_finance",
                table: "OwnedVenueBindings",
                columns: new[] { "UserId", "VenueAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_ParentTradeIntents_DomainId",
                schema: "tc_finance",
                table: "ParentTradeIntents",
                column: "DomainId");

            migrationBuilder.CreateIndex(
                name: "IX_PoolBalances_DomainId_DimensionCode_UnitId_UnitVersion",
                schema: "tc_finance",
                table: "PoolBalances",
                columns: new[] { "DomainId", "DimensionCode", "UnitId", "UnitVersion" });

            migrationBuilder.CreateIndex(
                name: "IX_PoolBalances_UserId_AccountId_VenueAccountId_PoolId_DomainId",
                schema: "tc_finance",
                table: "PoolBalances",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "PoolId", "DomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProtectedCloseObligations_UserId_AccountId_PositionId",
                schema: "tc_finance",
                table: "ProtectedCloseObligations",
                columns: new[] { "UserId", "AccountId", "PositionId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProtectedCloseObligations_UserId_AccountId_VenueAccountId_P~",
                schema: "tc_finance",
                table: "ProtectedCloseObligations",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ParentId", "StageId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProtectedCloseObligations_UserId_AccountId_VenueAccountId_R~",
                schema: "tc_finance",
                table: "ProtectedCloseObligations",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProtectedCloseObligations_UserId_ProtectionId",
                schema: "tc_finance",
                table: "ProtectedCloseObligations",
                columns: new[] { "UserId", "ProtectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_RecoveryAuthorityHead_DeploymentId_GenerationId",
                schema: "tc_finance",
                table: "RecoveryAuthorityHead",
                columns: new[] { "DeploymentId", "GenerationId" });

            migrationBuilder.CreateIndex(
                name: "IX_RecoveryGenerations_DeploymentId_PredecessorId",
                schema: "tc_finance",
                table: "RecoveryGenerations",
                columns: new[] { "DeploymentId", "PredecessorId" });

            migrationBuilder.CreateIndex(
                name: "IX_RecoveryManifestMembers_UserId_AccountId_VenueAccountId_Res~",
                schema: "tc_finance",
                table: "RecoveryManifestMembers",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "Version" });

            migrationBuilder.CreateIndex(
                name: "IX_RecoveryManifests_DeploymentId_GenerationId",
                schema: "tc_finance",
                table: "RecoveryManifests",
                columns: new[] { "DeploymentId", "GenerationId" });

            migrationBuilder.CreateIndex(
                name: "IX_RecoveryManifests_DeploymentId_PriorManifestId",
                schema: "tc_finance",
                table: "RecoveryManifests",
                columns: new[] { "DeploymentId", "PriorManifestId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationBalances_DomainId_DimensionCode_UnitId_UnitVersi~",
                schema: "tc_finance",
                table: "ReservationBalances",
                columns: new[] { "DomainId", "DimensionCode", "UnitId", "UnitVersion" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationBalances_UserId_AccountId_VenueAccountId_Reserva~",
                schema: "tc_finance",
                table: "ReservationBalances",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationCheckpoints_ProfileId_ProfileVersion_ProfileHash",
                schema: "tc_finance",
                table: "ReservationCheckpoints",
                columns: new[] { "ProfileId", "ProfileVersion", "ProfileHash" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationCheckpoints_UserId_AccountId_VenueAccountId_Oper~",
                schema: "tc_finance",
                table: "ReservationCheckpoints",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationCheckpoints_UserId_AccountId_VenueAccountId_Rese~",
                schema: "tc_finance",
                table: "ReservationCheckpoints",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationEpochs_DomainId_ProfileId_ProfileVersion_Profile~",
                schema: "tc_finance",
                table: "ReservationEpochs",
                columns: new[] { "DomainId", "ProfileId", "ProfileVersion", "ProfileHash" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationEpochs_UserId_AccountId_VenueAccountId_Admission~",
                schema: "tc_finance",
                table: "ReservationEpochs",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "AdmissionOperationId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationEpochs_UserId_AccountId_VenueAccountId_Reservat~1",
                schema: "tc_finance",
                table: "ReservationEpochs",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "PredecessorEpochId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationEpochs_UserId_AccountId_VenueAccountId_Reservati~",
                schema: "tc_finance",
                table: "ReservationEpochs",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationEventAmounts_DomainId_DimensionCode_UnitId_UnitV~",
                schema: "tc_finance",
                table: "ReservationEventAmounts",
                columns: new[] { "DomainId", "DimensionCode", "UnitId", "UnitVersion" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationEventAmounts_UserId_AccountId_VenueAccountId_Res~",
                schema: "tc_finance",
                table: "ReservationEventAmounts",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion", "DomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationEvents_UserId_AccountId_VenueAccountId_Reservati~",
                schema: "tc_finance",
                table: "ReservationEvents",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReservationPools_DomainId",
                schema: "tc_finance",
                table: "ReservationPools",
                column: "DomainId");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_DomainId",
                schema: "tc_finance",
                table: "Reservations",
                column: "DomainId");

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_UserId_AccountId_VenueAccountId_ParentId_Domai~",
                schema: "tc_finance",
                table: "Reservations",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ParentId", "DomainId" });

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_UserId_AccountId_VenueAccountId_ParentId_Stage~",
                schema: "tc_finance",
                table: "Reservations",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ParentId", "StageId" });

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_UserId_AccountId_VenueAccountId_ReservationId_~",
                schema: "tc_finance",
                table: "Reservations",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "ActiveEpochId" });

            migrationBuilder.CreateIndex(
                name: "UX_T41_0",
                schema: "tc_finance",
                table: "SecurityAuditEvents",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "OperationId", "Kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WriterAuthorityHeads_UserId_AccountId_VenueAccountId_Writer~",
                schema: "tc_finance",
                table: "WriterAuthorityHeads",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "WriterGrantId" });

            migrationBuilder.CreateIndex(
                name: "IX_WriterGrants_DeploymentId_GenerationId",
                schema: "tc_finance",
                table: "WriterGrants",
                columns: new[] { "DeploymentId", "GenerationId" });

            migrationBuilder.AddForeignKey(
                name: "FK_T38_1",
                schema: "tc_finance",
                table: "AttributionRecords",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" },
                principalSchema: "tc_finance",
                principalTable: "ReservationEpochs",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T38_2",
                schema: "tc_finance",
                table: "AttributionRecords",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "ObservationId" },
                principalSchema: "tc_finance",
                principalTable: "DependencyObservations",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "ObservationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T36_1",
                schema: "tc_finance",
                table: "DependencyBuckets",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion" },
                principalSchema: "tc_finance",
                principalTable: "DependencySnapshots",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T36_3",
                schema: "tc_finance",
                table: "DependencyBuckets",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "DomainId" },
                principalSchema: "tc_finance",
                principalTable: "DependencySnapshots",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "DomainId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T35_1",
                schema: "tc_finance",
                table: "DependencyEdges",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "FromMemberId" },
                principalSchema: "tc_finance",
                principalTable: "DependencyMembers",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "MemberId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T35_2",
                schema: "tc_finance",
                table: "DependencyEdges",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "ToMemberId" },
                principalSchema: "tc_finance",
                principalTable: "DependencyMembers",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "MemberId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T34_1",
                schema: "tc_finance",
                table: "DependencyMembers",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion" },
                principalSchema: "tc_finance",
                principalTable: "DependencySnapshots",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T34_5",
                schema: "tc_finance",
                table: "DependencyMembers",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ObligationId" },
                principalSchema: "tc_finance",
                principalTable: "ProtectedCloseObligations",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ObligationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T37_1",
                schema: "tc_finance",
                table: "DependencyObservations",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion" },
                principalSchema: "tc_finance",
                principalTable: "DependencySnapshots",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T33_1",
                schema: "tc_finance",
                table: "DependencySnapshots",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" },
                principalSchema: "tc_finance",
                principalTable: "ReservationEpochs",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T33_3",
                schema: "tc_finance",
                table: "DependencySnapshots",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId" },
                principalSchema: "tc_finance",
                principalTable: "ReservationEpochs",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T20_1",
                schema: "tc_finance",
                table: "OperationEffects",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion" },
                principalSchema: "tc_finance",
                principalTable: "ReservationEvents",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T16_1",
                schema: "tc_finance",
                table: "ProtectedCloseObligations",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" },
                principalSchema: "tc_finance",
                principalTable: "ReservationEpochs",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T28_1",
                schema: "tc_finance",
                table: "RecoveryManifestMembers",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "Version" },
                principalSchema: "tc_finance",
                principalTable: "ReservationCheckpoints",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "Version" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T15_1",
                schema: "tc_finance",
                table: "ReservationBalances",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId" },
                principalSchema: "tc_finance",
                principalTable: "ReservationEpochs",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T26_1",
                schema: "tc_finance",
                table: "ReservationCheckpoints",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" },
                principalSchema: "tc_finance",
                principalTable: "ReservationEpochs",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_T14_1",
                schema: "tc_finance",
                table: "ReservationEpochs",
                columns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DomainId" },
                principalSchema: "tc_finance",
                principalTable: "Reservations",
                principalColumns: new[] { "UserId", "AccountId", "VenueAccountId", "ReservationId", "DomainId" },
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql(G02FoundationSql.Finalize);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
            => throw new NotSupportedException("Financial history cannot be destructively rolled back; inspect and forward-repair.");
    }
}
