-- Owner-authorized bounded local/synthetic G02 foundation. Caller owns the transaction.
-- Generated EF body plus reviewed SQL-only deferred membership and immutability rules.
DO $guard$ BEGIN
 IF current_database()<>'tradecore_paper_test' OR session_user<>'tradecore_paper_test_migrator'
    OR current_user<>'tradecore_paper_ledger_owner'
    OR NOT pg_catalog.pg_has_role(session_user,current_user,'SET')
    OR (SELECT count(*) FROM public."__EFMigrationsHistory")<>11
    OR EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='tc_finance')
    OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname='tc_finance') THEN
  RAISE EXCEPTION 'G02 migration target identity or empty-schema guard rejected';
 END IF;
END $guard$;
DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'tc_finance') THEN
        CREATE SCHEMA tc_finance;
    END IF;
END $EF$;
CREATE TABLE IF NOT EXISTS tc_finance."__G02MigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___G02MigrationsHistory" PRIMARY KEY ("MigrationId")
);

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'tc_finance') THEN
        CREATE SCHEMA tc_finance;
    END IF;
END $EF$;

CREATE FUNCTION tc_finance.exact_integer(v numeric) RETURNS boolean
LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE SET search_path=pg_catalog,pg_temp AS $$
SELECT CASE WHEN v::text IN ('NaN','Infinity','-Infinity') THEN false
  ELSE v=pg_catalog.trunc(v) AND pg_catalog.abs(v)<pg_catalog.power(2::numeric,65536) END $$;
REVOKE ALL ON FUNCTION tc_finance.exact_integer(numeric) FROM PUBLIC;
CREATE FUNCTION tc_finance.reject_history_change() RETURNS trigger
LANGUAGE plpgsql SET search_path=pg_catalog,pg_temp AS $$
BEGIN RAISE EXCEPTION USING ERRCODE='23514', MESSAGE='immutable financial history'; END $$;
REVOKE ALL ON FUNCTION tc_finance.reject_history_change() FROM PUBLIC;

CREATE TABLE tc_finance."CapacityProfileHistory" (
    "ProfileId" uuid NOT NULL,
    "ProfileVersion" bigint NOT NULL,
    "CanonicalBytes" bytea NOT NULL,
    "ProfileHash" bytea NOT NULL,
    "TextualId" bytea NOT NULL,
    CONSTRAINT "PK_T03" PRIMARY KEY ("ProfileId", "ProfileVersion"),
    CONSTRAINT "AK_T03_0" UNIQUE ("TextualId", "ProfileVersion"),
    CONSTRAINT "AK_T03_1" UNIQUE ("ProfileId", "ProfileVersion", "ProfileHash"),
    CONSTRAINT "CK_T03_0" CHECK ("ProfileVersion" BETWEEN 1 AND 4294967295),
    CONSTRAINT "CK_T03_1" CHECK (octet_length("ProfileHash")=32),
    CONSTRAINT "CK_T03_CanonicalBytes" CHECK (octet_length("CanonicalBytes") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T03_ProfileHash" CHECK (octet_length("ProfileHash") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T03_ProfileId" CHECK ("ProfileId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T03_TextualId" CHECK (octet_length("TextualId") BETWEEN 1 AND 256)
);

CREATE TABLE tc_finance."GlobalAuthorityHeads" (
    "AuthorityKind" integer NOT NULL,
    "AuthorityId" uuid NOT NULL,
    "Cause" bytea NOT NULL,
    "GenerationId" uuid NOT NULL,
    "Head" uuid NOT NULL,
    "Held" boolean NOT NULL,
    "ProducingOperation" uuid NOT NULL,
    "Version" numeric NOT NULL,
    "WriterGrantId" uuid NOT NULL,
    CONSTRAINT "PK_T06" PRIMARY KEY ("AuthorityKind", "AuthorityId"),
    CONSTRAINT "CK_T06_AuthorityId" CHECK ("AuthorityId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T06_Cause" CHECK (octet_length("Cause") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T06_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T06_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T06_ProducingOperation" CHECK ("ProducingOperation"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T06_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "CK_T06_WriterGrantId" CHECK ("WriterGrantId"<>'00000000-0000-0000-0000-000000000000'::uuid)
);

CREATE TABLE tc_finance."OwnedVenueBindings" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    CONSTRAINT "PK_T01" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId"),
    CONSTRAINT "AK_T01_0" UNIQUE ("UserId", "AccountId"),
    CONSTRAINT "CK_T01_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T01_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T01_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T01_0" FOREIGN KEY ("UserId") REFERENCES public."Users" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_T01_1" FOREIGN KEY ("UserId", "AccountId") REFERENCES public."PaperAccounts" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_T01_2" FOREIGN KEY ("UserId", "VenueAccountId") REFERENCES public."ExchangeAccounts" ("UserId", "Id") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."RecoveryGenerations" (
    "DeploymentId" uuid NOT NULL,
    "GenerationId" uuid NOT NULL,
    "AuthorizerId" uuid NOT NULL,
    "ExpectedReference" bytea NOT NULL,
    "IsolationEvidence" bytea NOT NULL,
    "PredecessorId" uuid,
    CONSTRAINT "PK_T24" PRIMARY KEY ("DeploymentId", "GenerationId"),
    CONSTRAINT "AK_T24_0" UNIQUE ("GenerationId"),
    CONSTRAINT "CK_T24_AuthorizerId" CHECK ("AuthorizerId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T24_DeploymentId" CHECK ("DeploymentId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T24_ExpectedReference" CHECK (octet_length("ExpectedReference") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T24_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T24_IsolationEvidence" CHECK (octet_length("IsolationEvidence") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T24_PredecessorId" CHECK ("PredecessorId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T24_0" FOREIGN KEY ("DeploymentId", "PredecessorId") REFERENCES tc_finance."RecoveryGenerations" ("DeploymentId", "GenerationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."UnitDefinitions" (
    "UnitId" uuid NOT NULL,
    "UnitVersion" bigint NOT NULL,
    "Asset" bytea,
    "Grammar" bytea NOT NULL,
    "Kind" integer NOT NULL,
    "QuantumDenominator" numeric NOT NULL,
    "QuantumNumerator" numeric NOT NULL,
    "Scale" integer NOT NULL,
    CONSTRAINT "PK_T02" PRIMARY KEY ("UnitId", "UnitVersion"),
    CONSTRAINT "CK_T02_0" CHECK ("UnitVersion">0),
    CONSTRAINT "CK_T02_1" CHECK ("Scale" IN (0,28,112)),
    CONSTRAINT "CK_T02_2" CHECK ("QuantumNumerator">0 AND "QuantumDenominator">0),
    CONSTRAINT "CK_T02_Asset" CHECK (octet_length("Asset") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T02_Grammar" CHECK (octet_length("Grammar") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T02_QuantumDenominator" CHECK (tc_finance.exact_integer("QuantumDenominator")),
    CONSTRAINT "CK_T02_QuantumNumerator" CHECK (tc_finance.exact_integer("QuantumNumerator")),
    CONSTRAINT "CK_T02_UnitId" CHECK ("UnitId"<>'00000000-0000-0000-0000-000000000000'::uuid)
);

CREATE TABLE tc_finance."UserAuthorityHeads" (
    "UserId" uuid NOT NULL,
    "AuthorityKind" integer NOT NULL,
    "AuthorityId" uuid NOT NULL,
    "Cause" bytea NOT NULL,
    "GenerationId" uuid NOT NULL,
    "Head" uuid NOT NULL,
    "Held" boolean NOT NULL,
    "ProducingOperation" uuid NOT NULL,
    "Version" numeric NOT NULL,
    "WriterGrantId" uuid NOT NULL,
    CONSTRAINT "PK_T07" PRIMARY KEY ("UserId", "AuthorityKind", "AuthorityId"),
    CONSTRAINT "CK_T07_AuthorityId" CHECK ("AuthorityId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T07_Cause" CHECK (octet_length("Cause") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T07_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T07_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T07_ProducingOperation" CHECK ("ProducingOperation"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T07_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T07_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "CK_T07_WriterGrantId" CHECK ("WriterGrantId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T07_0" FOREIGN KEY ("UserId") REFERENCES public."Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."AccountingDomains" (
    "DomainId" uuid NOT NULL,
    "Kind" integer NOT NULL,
    "ProfileHash" bytea NOT NULL,
    "ProfileId" uuid NOT NULL,
    "ProfileVersion" bigint NOT NULL,
    CONSTRAINT "PK_T04" PRIMARY KEY ("DomainId"),
    CONSTRAINT "AK_T04_0" UNIQUE ("DomainId", "ProfileId", "ProfileVersion", "ProfileHash"),
    CONSTRAINT "CK_T04_DomainId" CHECK ("DomainId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T04_ProfileHash" CHECK (octet_length("ProfileHash") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T04_ProfileId" CHECK ("ProfileId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T04_0" FOREIGN KEY ("ProfileId", "ProfileVersion", "ProfileHash") REFERENCES tc_finance."CapacityProfileHistory" ("ProfileId", "ProfileVersion", "ProfileHash") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."AccountAuthorityHeads" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "Cause" bytea NOT NULL,
    "GenerationId" uuid NOT NULL,
    "Head" uuid NOT NULL,
    "Held" boolean NOT NULL,
    "ProducingOperation" uuid NOT NULL,
    "Version" numeric NOT NULL,
    "WriterGrantId" uuid NOT NULL,
    CONSTRAINT "PK_T08" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId"),
    CONSTRAINT "CK_T08_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T08_Cause" CHECK (octet_length("Cause") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T08_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T08_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T08_ProducingOperation" CHECK ("ProducingOperation"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T08_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T08_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T08_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "CK_T08_WriterGrantId" CHECK ("WriterGrantId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T08_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."AuthorizationAuthorityHeads" (
    "PrincipalKind" integer NOT NULL,
    "PrincipalId" uuid NOT NULL,
    "ScopeKind" integer NOT NULL,
    "ScopeId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "ExpiresUtc" timestamp with time zone NOT NULL,
    "Head" uuid NOT NULL,
    "PermissionRevision" uuid NOT NULL,
    "Status" integer NOT NULL,
    "UserId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "Version" numeric NOT NULL,
    CONSTRAINT "PK_T42" PRIMARY KEY ("PrincipalKind", "PrincipalId", "ScopeKind", "ScopeId"),
    CONSTRAINT "CK_T42_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T42_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T42_PermissionRevision" CHECK ("PermissionRevision"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T42_PrincipalId" CHECK ("PrincipalId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T42_ScopeId" CHECK ("ScopeId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T42_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T42_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T42_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "FK_T42_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."FinancialOperationReceipts" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "OperationId" uuid NOT NULL,
    "Action" integer NOT NULL,
    "CanonicalBytes" bytea NOT NULL,
    "Digest" bytea NOT NULL,
    "EffectCount" integer NOT NULL,
    "Grammar" bytea NOT NULL,
    "Namespace" bytea NOT NULL,
    "OriginalKey" bytea NOT NULL,
    "ProfileHash" bytea NOT NULL,
    "ProfileId" uuid NOT NULL,
    "ProfileVersion" bigint NOT NULL,
    "ResultBytes" bytea NOT NULL,
    CONSTRAINT "PK_T19" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "OperationId"),
    CONSTRAINT "AK_T19_0" UNIQUE ("UserId", "AccountId", "VenueAccountId", "Namespace", "OriginalKey"),
    CONSTRAINT "CK_T19_0" CHECK ("Action" IN (1,2)),
    CONSTRAINT "CK_T19_1" CHECK (octet_length("Digest")=32),
    CONSTRAINT "CK_T19_2" CHECK ("EffectCount" BETWEEN 0 AND 128),
    CONSTRAINT "CK_T19_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T19_CanonicalBytes" CHECK (octet_length("CanonicalBytes") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T19_Digest" CHECK (octet_length("Digest") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T19_Grammar" CHECK (octet_length("Grammar") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T19_Namespace" CHECK (octet_length("Namespace") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T19_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T19_OriginalKey" CHECK (octet_length("OriginalKey") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T19_ProfileHash" CHECK (octet_length("ProfileHash") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T19_ProfileId" CHECK ("ProfileId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T19_ResultBytes" CHECK (octet_length("ResultBytes") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T19_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T19_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T19_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T19_1" FOREIGN KEY ("ProfileId", "ProfileVersion", "ProfileHash") REFERENCES tc_finance."CapacityProfileHistory" ("ProfileId", "ProfileVersion", "ProfileHash") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."OperationControls" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "OperationId" uuid NOT NULL,
    "CanonicalBytes" bytea NOT NULL,
    "ChargedAttempts" integer NOT NULL,
    "CodecWork" bigint NOT NULL,
    "DeadlineUtc" timestamp with time zone NOT NULL,
    "Namespace" bytea NOT NULL,
    "OriginalKey" bytea NOT NULL,
    "PolicyRevision" bytea NOT NULL,
    "StartedUtc" timestamp with time zone NOT NULL,
    "Status" integer NOT NULL,
    CONSTRAINT "PK_T31" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "OperationId"),
    CONSTRAINT "AK_T31_0" UNIQUE ("UserId", "AccountId", "VenueAccountId", "Namespace", "OriginalKey"),
    CONSTRAINT "CK_T31_0" CHECK ("ChargedAttempts"=1),
    CONSTRAINT "CK_T31_1" CHECK ("Status" IN (1,2,3,4)),
    CONSTRAINT "CK_T31_2" CHECK ("DeadlineUtc">="StartedUtc"),
    CONSTRAINT "CK_T31_3" CHECK ("CodecWork">=0),
    CONSTRAINT "CK_T31_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T31_CanonicalBytes" CHECK (octet_length("CanonicalBytes") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T31_Namespace" CHECK (octet_length("Namespace") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T31_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T31_OriginalKey" CHECK (octet_length("OriginalKey") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T31_PolicyRevision" CHECK (octet_length("PolicyRevision") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T31_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T31_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T31_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."RecoveryAuthorityHead" (
    "DeploymentId" uuid NOT NULL,
    "GenerationId" uuid NOT NULL,
    "Held" boolean NOT NULL,
    "Version" numeric NOT NULL,
    CONSTRAINT "PK_T25" PRIMARY KEY ("DeploymentId"),
    CONSTRAINT "CK_T25_DeploymentId" CHECK ("DeploymentId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T25_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T25_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "FK_T25_0" FOREIGN KEY ("DeploymentId", "GenerationId") REFERENCES tc_finance."RecoveryGenerations" ("DeploymentId", "GenerationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."RecoveryManifests" (
    "DeploymentId" uuid NOT NULL,
    "ManifestId" uuid NOT NULL,
    "ArchiveReferences" bytea NOT NULL,
    "CanonicalHeadVector" bytea NOT NULL,
    "GenerationId" uuid NOT NULL,
    "Inventory" bytea NOT NULL,
    "PriorManifestId" uuid,
    CONSTRAINT "PK_T27" PRIMARY KEY ("DeploymentId", "ManifestId"),
    CONSTRAINT "AK_T27_0" UNIQUE ("ManifestId"),
    CONSTRAINT "CK_T27_ArchiveReferences" CHECK (octet_length("ArchiveReferences") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T27_CanonicalHeadVector" CHECK (octet_length("CanonicalHeadVector") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T27_DeploymentId" CHECK ("DeploymentId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T27_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T27_Inventory" CHECK (octet_length("Inventory") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T27_ManifestId" CHECK ("ManifestId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T27_PriorManifestId" CHECK ("PriorManifestId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T27_0" FOREIGN KEY ("DeploymentId", "GenerationId") REFERENCES tc_finance."RecoveryGenerations" ("DeploymentId", "GenerationId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T27_1" FOREIGN KEY ("DeploymentId", "PriorManifestId") REFERENCES tc_finance."RecoveryManifests" ("DeploymentId", "ManifestId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."WriterGrants" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "WriterGrantId" uuid NOT NULL,
    "Cause" bytea NOT NULL,
    "DeploymentId" uuid NOT NULL,
    "Fence" numeric NOT NULL,
    "GenerationId" uuid NOT NULL,
    "WriterId" uuid NOT NULL,
    CONSTRAINT "PK_T22" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "WriterGrantId"),
    CONSTRAINT "AK_T22_0" UNIQUE ("UserId", "AccountId", "VenueAccountId", "GenerationId", "Fence"),
    CONSTRAINT "CK_T22_0" CHECK ("Fence">0),
    CONSTRAINT "CK_T22_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T22_Cause" CHECK (octet_length("Cause") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T22_DeploymentId" CHECK ("DeploymentId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T22_Fence" CHECK (tc_finance.exact_integer("Fence")),
    CONSTRAINT "CK_T22_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T22_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T22_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T22_WriterGrantId" CHECK ("WriterGrantId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T22_WriterId" CHECK ("WriterId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T22_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T22_1" FOREIGN KEY ("DeploymentId", "GenerationId") REFERENCES tc_finance."RecoveryGenerations" ("DeploymentId", "GenerationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."DomainDimensions" (
    "DomainId" uuid NOT NULL,
    "DimensionCode" integer NOT NULL,
    "UnitId" uuid NOT NULL,
    "UnitVersion" bigint NOT NULL,
    CONSTRAINT "PK_T05" PRIMARY KEY ("DomainId", "DimensionCode"),
    CONSTRAINT "AK_T05_0" UNIQUE ("DomainId", "DimensionCode", "UnitId", "UnitVersion"),
    CONSTRAINT "CK_T05_0" CHECK ("DimensionCode" BETWEEN 1 AND 4),
    CONSTRAINT "CK_T05_DomainId" CHECK ("DomainId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T05_UnitId" CHECK ("UnitId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T05_0" FOREIGN KEY ("DomainId") REFERENCES tc_finance."AccountingDomains" ("DomainId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T05_1" FOREIGN KEY ("UnitId", "UnitVersion") REFERENCES tc_finance."UnitDefinitions" ("UnitId", "UnitVersion") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."ParentTradeIntents" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ParentId" uuid NOT NULL,
    "ConfigurationRevision" uuid NOT NULL,
    "Direction" integer NOT NULL,
    "DomainId" uuid NOT NULL,
    "GenerationId" uuid NOT NULL,
    "Head" uuid NOT NULL,
    "InitialRisk" numeric NOT NULL,
    "InstrumentId" uuid NOT NULL,
    "LegId" uuid,
    "LifetimeGrantedRisk" numeric NOT NULL,
    "Mode" integer NOT NULL,
    "ProducingOperation" uuid NOT NULL,
    "SignalId" uuid NOT NULL,
    "SourceId" uuid NOT NULL,
    "Version" numeric NOT NULL,
    "WriterGrantId" uuid NOT NULL,
    CONSTRAINT "PK_T11" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ParentId"),
    CONSTRAINT "AK_T11_0" UNIQUE ("UserId", "AccountId", "VenueAccountId", "SourceId", "SignalId"),
    CONSTRAINT "AK_T11_1" UNIQUE ("UserId", "AccountId", "VenueAccountId", "ParentId", "DomainId"),
    CONSTRAINT "CK_T11_0" CHECK ("Mode"=1 AND "LegId" IS NULL),
    CONSTRAINT "CK_T11_1" CHECK ("Direction" IN (1,2)),
    CONSTRAINT "CK_T11_2" CHECK ("InitialRisk">=0 AND "LifetimeGrantedRisk">=0 AND "LifetimeGrantedRisk"<="InitialRisk"),
    CONSTRAINT "CK_T11_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T11_ConfigurationRevision" CHECK ("ConfigurationRevision"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T11_DomainId" CHECK ("DomainId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T11_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T11_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T11_InitialRisk" CHECK (tc_finance.exact_integer("InitialRisk")),
    CONSTRAINT "CK_T11_InstrumentId" CHECK ("InstrumentId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T11_LegId" CHECK ("LegId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T11_LifetimeGrantedRisk" CHECK (tc_finance.exact_integer("LifetimeGrantedRisk")),
    CONSTRAINT "CK_T11_ParentId" CHECK ("ParentId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T11_ProducingOperation" CHECK ("ProducingOperation"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T11_SignalId" CHECK ("SignalId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T11_SourceId" CHECK ("SourceId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T11_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T11_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T11_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "CK_T11_WriterGrantId" CHECK ("WriterGrantId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T11_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T11_1" FOREIGN KEY ("DomainId") REFERENCES tc_finance."AccountingDomains" ("DomainId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."AuthorityEvents" (
    "AuthorityScope" integer NOT NULL,
    "AuthorityKey" uuid NOT NULL,
    "EventVersion" numeric NOT NULL,
    "AccountId" uuid NOT NULL,
    "ActorId" uuid NOT NULL,
    "Cause" bytea NOT NULL,
    "Evidence" bytea NOT NULL,
    "Head" uuid NOT NULL,
    "OperationId" uuid,
    "PreviousHead" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    CONSTRAINT "PK_T40" PRIMARY KEY ("AuthorityScope", "AuthorityKey", "EventVersion"),
    CONSTRAINT "CK_T40_0" CHECK ("AuthorityScope" BETWEEN 1 AND 4),
    CONSTRAINT "CK_T40_1" CHECK ("EventVersion">0),
    CONSTRAINT "CK_T40_2" CHECK ("AuthorityScope"=3),
    CONSTRAINT "CK_T40_3" CHECK ("AuthorityKey"="AccountId"),
    CONSTRAINT "CK_T40_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T40_ActorId" CHECK ("ActorId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T40_AuthorityKey" CHECK ("AuthorityKey"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T40_Cause" CHECK (octet_length("Cause") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T40_EventVersion" CHECK (tc_finance.exact_integer("EventVersion")),
    CONSTRAINT "CK_T40_Evidence" CHECK (octet_length("Evidence") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T40_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T40_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T40_PreviousHead" CHECK ("PreviousHead"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T40_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T40_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T40_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."AccountAuthorityHeads" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."ReservationPools" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "PoolId" uuid NOT NULL,
    "BackingAuthorityId" uuid NOT NULL,
    "DomainId" uuid NOT NULL,
    "GenerationId" uuid NOT NULL,
    "Head" uuid NOT NULL,
    "ProducingOperation" uuid NOT NULL,
    "Purpose" integer NOT NULL,
    "Version" numeric NOT NULL,
    "WriterGrantId" uuid NOT NULL,
    CONSTRAINT "PK_T09" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "PoolId"),
    CONSTRAINT "AK_T09_0" UNIQUE ("UserId", "AccountId", "VenueAccountId", "DomainId", "Purpose"),
    CONSTRAINT "AK_T09_1" UNIQUE ("UserId", "AccountId", "VenueAccountId", "PoolId", "DomainId"),
    CONSTRAINT "CK_T09_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T09_BackingAuthorityId" CHECK ("BackingAuthorityId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T09_DomainId" CHECK ("DomainId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T09_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T09_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T09_PoolId" CHECK ("PoolId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T09_ProducingOperation" CHECK ("ProducingOperation"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T09_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T09_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T09_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "CK_T09_WriterGrantId" CHECK ("WriterGrantId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T09_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T09_1" FOREIGN KEY ("DomainId") REFERENCES tc_finance."AccountingDomains" ("DomainId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T09_2" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."AccountAuthorityHeads" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."FinancialOutbox" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "MessageId" uuid NOT NULL,
    "EventKind" integer NOT NULL,
    "EventOrdinal" integer NOT NULL,
    "OperationId" uuid NOT NULL,
    "Payload" bytea NOT NULL,
    CONSTRAINT "PK_T29" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "MessageId"),
    CONSTRAINT "AK_T29_0" UNIQUE ("UserId", "AccountId", "VenueAccountId", "OperationId", "EventKind", "EventOrdinal"),
    CONSTRAINT "CK_T29_0" CHECK ("EventOrdinal">=0),
    CONSTRAINT "CK_T29_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T29_MessageId" CHECK ("MessageId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T29_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T29_Payload" CHECK (octet_length("Payload") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T29_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T29_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T29_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T29_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "OperationId") REFERENCES tc_finance."FinancialOperationReceipts" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."OperationSeals" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "OperationId" uuid NOT NULL,
    "CanonicalWriteSet" bytea NOT NULL,
    "Digest" bytea NOT NULL,
    "EffectCount" integer NOT NULL,
    CONSTRAINT "PK_T21" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "OperationId"),
    CONSTRAINT "CK_T21_0" CHECK ("EffectCount" BETWEEN 0 AND 128),
    CONSTRAINT "CK_T21_1" CHECK (octet_length("Digest")=32),
    CONSTRAINT "CK_T21_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T21_CanonicalWriteSet" CHECK (octet_length("CanonicalWriteSet") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T21_Digest" CHECK (octet_length("Digest") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T21_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T21_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T21_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T21_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T21_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "OperationId") REFERENCES tc_finance."FinancialOperationReceipts" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."OperationSourceUses" (
    "UserId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "SourceNamespace" bytea NOT NULL,
    "CanonicalSourceId" bytea NOT NULL,
    "AccountId" uuid NOT NULL,
    "OperationId" uuid NOT NULL,
    "OriginalEvidence" bytea NOT NULL,
    "OriginalRevision" bytea NOT NULL,
    CONSTRAINT "PK_T39" PRIMARY KEY ("UserId", "VenueAccountId", "SourceNamespace", "CanonicalSourceId"),
    CONSTRAINT "CK_T39_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T39_CanonicalSourceId" CHECK (octet_length("CanonicalSourceId") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T39_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T39_OriginalEvidence" CHECK (octet_length("OriginalEvidence") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T39_OriginalRevision" CHECK (octet_length("OriginalRevision") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T39_SourceNamespace" CHECK (octet_length("SourceNamespace") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T39_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T39_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T39_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T39_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "OperationId") REFERENCES tc_finance."FinancialOperationReceipts" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."SecurityAuditEvents" (
    "AuditEventId" uuid NOT NULL,
    "AccountId" uuid,
    "ActorId" uuid NOT NULL,
    "ActorKind" integer NOT NULL,
    "AttemptToken" uuid,
    "Evidence" bytea NOT NULL,
    "Kind" integer NOT NULL,
    "ObservedUtc" timestamp with time zone NOT NULL,
    "OperationId" uuid,
    "UserId" uuid,
    "VenueAccountId" uuid,
    CONSTRAINT "PK_T41" PRIMARY KEY ("AuditEventId"),
    CONSTRAINT "CK_T41_0" CHECK ("OperationId" IS NULL OR ("UserId" IS NOT NULL AND "AccountId" IS NOT NULL AND "VenueAccountId" IS NOT NULL)),
    CONSTRAINT "CK_T41_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T41_ActorId" CHECK ("ActorId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T41_AttemptToken" CHECK ("AttemptToken"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T41_AuditEventId" CHECK ("AuditEventId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T41_Evidence" CHECK (octet_length("Evidence") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T41_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T41_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T41_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T41_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "OperationId") REFERENCES tc_finance."FinancialOperationReceipts" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."OperationAttemptFacts" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "OperationId" uuid NOT NULL,
    "AttemptNumber" integer NOT NULL,
    "FactOrdinal" integer NOT NULL,
    "AttemptToken" uuid NOT NULL,
    "Evidence" bytea NOT NULL,
    "Kind" integer NOT NULL,
    "ObservedUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_T32" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "OperationId", "AttemptNumber", "FactOrdinal"),
    CONSTRAINT "AK_T32_0" UNIQUE ("UserId", "AccountId", "VenueAccountId", "AttemptToken", "FactOrdinal"),
    CONSTRAINT "CK_T32_0" CHECK ("AttemptNumber"=1),
    CONSTRAINT "CK_T32_1" CHECK ("FactOrdinal">=0),
    CONSTRAINT "CK_T32_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T32_AttemptToken" CHECK ("AttemptToken"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T32_Evidence" CHECK (octet_length("Evidence") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T32_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T32_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T32_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T32_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T32_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "OperationId") REFERENCES tc_finance."OperationControls" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."WriterAuthorityHeads" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "Version" numeric NOT NULL,
    "WriterGrantId" uuid NOT NULL,
    CONSTRAINT "PK_T23" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId"),
    CONSTRAINT "CK_T23_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T23_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T23_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T23_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "CK_T23_WriterGrantId" CHECK ("WriterGrantId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T23_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T23_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "WriterGrantId") REFERENCES tc_finance."WriterGrants" ("UserId", "AccountId", "VenueAccountId", "WriterGrantId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."EntryStages" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ParentId" uuid NOT NULL,
    "StageId" uuid NOT NULL,
    "AllocationRevision" uuid NOT NULL,
    "DeadlineUtc" timestamp with time zone NOT NULL,
    "FilledQuantity" numeric NOT NULL,
    "GenerationId" uuid NOT NULL,
    "Head" uuid NOT NULL,
    "Ordinal" integer NOT NULL,
    "PendingQuantity" numeric NOT NULL,
    "PlannedQuantity" numeric NOT NULL,
    "ProducingOperation" uuid NOT NULL,
    "ReceivedUtc" timestamp with time zone NOT NULL,
    "ValidatedReceipt" bytea NOT NULL,
    "Version" numeric NOT NULL,
    "WriterGrantId" uuid NOT NULL,
    CONSTRAINT "PK_T12" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ParentId", "StageId"),
    CONSTRAINT "AK_T12_0" UNIQUE ("UserId", "AccountId", "VenueAccountId", "StageId"),
    CONSTRAINT "AK_T12_1" UNIQUE ("UserId", "AccountId", "VenueAccountId", "ParentId", "Ordinal"),
    CONSTRAINT "CK_T12_0" CHECK ("Ordinal">=0),
    CONSTRAINT "CK_T12_1" CHECK ("FilledQuantity">=0 AND "PendingQuantity">=0 AND "PlannedQuantity">=0),
    CONSTRAINT "CK_T12_2" CHECK ("DeadlineUtc">="ReceivedUtc"),
    CONSTRAINT "CK_T12_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T12_AllocationRevision" CHECK ("AllocationRevision"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T12_FilledQuantity" CHECK (tc_finance.exact_integer("FilledQuantity")),
    CONSTRAINT "CK_T12_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T12_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T12_ParentId" CHECK ("ParentId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T12_PendingQuantity" CHECK (tc_finance.exact_integer("PendingQuantity")),
    CONSTRAINT "CK_T12_PlannedQuantity" CHECK (tc_finance.exact_integer("PlannedQuantity")),
    CONSTRAINT "CK_T12_ProducingOperation" CHECK ("ProducingOperation"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T12_StageId" CHECK ("StageId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T12_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T12_ValidatedReceipt" CHECK (octet_length("ValidatedReceipt") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T12_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T12_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "CK_T12_WriterGrantId" CHECK ("WriterGrantId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T12_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T12_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ParentId") REFERENCES tc_finance."ParentTradeIntents" ("UserId", "AccountId", "VenueAccountId", "ParentId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."PoolBalances" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "PoolId" uuid NOT NULL,
    "DimensionCode" integer NOT NULL,
    "Available" numeric NOT NULL,
    "Consumed" numeric NOT NULL,
    "DomainId" uuid NOT NULL,
    "Encumbered" numeric NOT NULL,
    "GenerationId" uuid NOT NULL,
    "Head" uuid NOT NULL,
    "ProducingOperation" uuid NOT NULL,
    "UnitId" uuid NOT NULL,
    "UnitVersion" bigint NOT NULL,
    "Version" numeric NOT NULL,
    "WriterGrantId" uuid NOT NULL,
    CONSTRAINT "PK_T10" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "PoolId", "DimensionCode"),
    CONSTRAINT "CK_T10_0" CHECK ("Available">=0 AND "Encumbered">=0 AND "Consumed">=0),
    CONSTRAINT "CK_T10_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T10_Available" CHECK (tc_finance.exact_integer("Available")),
    CONSTRAINT "CK_T10_Consumed" CHECK (tc_finance.exact_integer("Consumed")),
    CONSTRAINT "CK_T10_DomainId" CHECK ("DomainId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T10_Encumbered" CHECK (tc_finance.exact_integer("Encumbered")),
    CONSTRAINT "CK_T10_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T10_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T10_PoolId" CHECK ("PoolId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T10_ProducingOperation" CHECK ("ProducingOperation"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T10_UnitId" CHECK ("UnitId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T10_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T10_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T10_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "CK_T10_WriterGrantId" CHECK ("WriterGrantId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T10_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T10_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "PoolId", "DomainId") REFERENCES tc_finance."ReservationPools" ("UserId", "AccountId", "VenueAccountId", "PoolId", "DomainId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T10_2" FOREIGN KEY ("DomainId", "DimensionCode", "UnitId", "UnitVersion") REFERENCES tc_finance."DomainDimensions" ("DomainId", "DimensionCode", "UnitId", "UnitVersion") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."OutboxDeliveryState" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "MessageId" uuid NOT NULL,
    "Attempts" integer NOT NULL,
    "LeaseUntilUtc" timestamp with time zone,
    "NextDueUtc" timestamp with time zone NOT NULL,
    "Status" integer NOT NULL,
    "Version" numeric NOT NULL,
    CONSTRAINT "PK_T30" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "MessageId"),
    CONSTRAINT "CK_T30_0" CHECK ("Attempts">=0),
    CONSTRAINT "CK_T30_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T30_MessageId" CHECK ("MessageId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T30_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T30_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T30_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "FK_T30_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T30_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "MessageId") REFERENCES tc_finance."FinancialOutbox" ("UserId", "AccountId", "VenueAccountId", "MessageId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."AttributionRecords" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "AttributionId" uuid NOT NULL,
    "Revision" numeric NOT NULL,
    "Canonical" boolean NOT NULL,
    "EpochId" uuid NOT NULL,
    "NonUseEvidenceId" uuid,
    "ObservationId" uuid NOT NULL,
    "OperationId" uuid NOT NULL,
    "PredecessorRevision" numeric,
    "Quantity" numeric NOT NULL,
    "ReservationId" uuid NOT NULL,
    "SourceFillId" uuid,
    "Vector" bytea NOT NULL,
    CONSTRAINT "PK_T38" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "AttributionId", "Revision"),
    CONSTRAINT "CK_T38_0" CHECK (("SourceFillId" IS NULL)<>("NonUseEvidenceId" IS NULL)),
    CONSTRAINT "CK_T38_1" CHECK ("Quantity">=0 AND "Revision">0),
    CONSTRAINT "CK_T38_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T38_AttributionId" CHECK ("AttributionId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T38_EpochId" CHECK ("EpochId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T38_NonUseEvidenceId" CHECK ("NonUseEvidenceId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T38_ObservationId" CHECK ("ObservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T38_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T38_PredecessorRevision" CHECK (tc_finance.exact_integer("PredecessorRevision")),
    CONSTRAINT "CK_T38_Quantity" CHECK (tc_finance.exact_integer("Quantity")),
    CONSTRAINT "CK_T38_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T38_Revision" CHECK (tc_finance.exact_integer("Revision")),
    CONSTRAINT "CK_T38_SourceFillId" CHECK ("SourceFillId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T38_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T38_Vector" CHECK (octet_length("Vector") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T38_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T38_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T38_3" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "AttributionId", "PredecessorRevision") REFERENCES tc_finance."AttributionRecords" ("UserId", "AccountId", "VenueAccountId", "AttributionId", "Revision") ON DELETE RESTRICT,
    CONSTRAINT "FK_T38_4" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "OperationId") REFERENCES tc_finance."FinancialOperationReceipts" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."DependencyBuckets" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ReservationId" uuid NOT NULL,
    "DependencyVersion" bigint NOT NULL,
    "BucketId" bytea NOT NULL,
    "DimensionCode" integer NOT NULL,
    "Amount" numeric NOT NULL,
    "DomainId" uuid NOT NULL,
    "UnitId" uuid NOT NULL,
    "UnitVersion" bigint NOT NULL,
    CONSTRAINT "PK_T36" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "BucketId", "DimensionCode"),
    CONSTRAINT "CK_T36_0" CHECK ("Amount">=0),
    CONSTRAINT "CK_T36_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T36_Amount" CHECK (tc_finance.exact_integer("Amount")),
    CONSTRAINT "CK_T36_BucketId" CHECK (octet_length("BucketId") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T36_DomainId" CHECK ("DomainId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T36_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T36_UnitId" CHECK ("UnitId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T36_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T36_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T36_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T36_2" FOREIGN KEY ("DomainId", "DimensionCode", "UnitId", "UnitVersion") REFERENCES tc_finance."DomainDimensions" ("DomainId", "DimensionCode", "UnitId", "UnitVersion") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."DependencyEdges" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ReservationId" uuid NOT NULL,
    "DependencyVersion" bigint NOT NULL,
    "EdgeOrdinal" integer NOT NULL,
    "FromMemberId" bytea NOT NULL,
    "ToMemberId" bytea NOT NULL,
    CONSTRAINT "PK_T35" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "EdgeOrdinal"),
    CONSTRAINT "CK_T35_0" CHECK ("EdgeOrdinal" BETWEEN 0 AND 63),
    CONSTRAINT "CK_T35_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T35_FromMemberId" CHECK (octet_length("FromMemberId") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T35_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T35_ToMemberId" CHECK (octet_length("ToMemberId") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T35_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T35_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T35_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."DependencyMembers" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ReservationId" uuid NOT NULL,
    "DependencyVersion" bigint NOT NULL,
    "MemberId" bytea NOT NULL,
    "CanonicalContent" bytea NOT NULL,
    "ObligationId" uuid,
    "OrderGeneration" uuid NOT NULL,
    "OrderId" uuid NOT NULL,
    "PositionId" uuid,
    "ProtectionId" uuid,
    "Purpose" integer NOT NULL,
    "State" integer NOT NULL,
    CONSTRAINT "PK_T34" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "MemberId"),
    CONSTRAINT "CK_T34_0" CHECK ("State" BETWEEN 0 AND 4),
    CONSTRAINT "CK_T34_1" CHECK ("Purpose" BETWEEN 0 AND 4),
    CONSTRAINT "CK_T34_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T34_CanonicalContent" CHECK (octet_length("CanonicalContent") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T34_MemberId" CHECK (octet_length("MemberId") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T34_ObligationId" CHECK ("ObligationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T34_OrderGeneration" CHECK ("OrderGeneration"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T34_OrderId" CHECK ("OrderId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T34_PositionId" CHECK ("PositionId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T34_ProtectionId" CHECK ("ProtectionId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T34_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T34_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T34_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T34_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T34_2" FOREIGN KEY ("UserId", "AccountId", "PositionId") REFERENCES public."PaperPositions" ("UserId", "AccountId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_T34_3" FOREIGN KEY ("UserId", "ProtectionId") REFERENCES public."PaperProtections" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_T34_4" FOREIGN KEY ("UserId", "AccountId", "OrderId") REFERENCES public."PaperOrders" ("UserId", "AccountId", "Id") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."DependencyObservations" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ReservationId" uuid NOT NULL,
    "ObservationId" uuid NOT NULL,
    "DependencyVersion" bigint NOT NULL,
    "OperationId" uuid NOT NULL,
    "OriginalBytes" bytea NOT NULL,
    "PredecessorId" uuid,
    "Reason" bytea NOT NULL,
    "Status" integer NOT NULL,
    CONSTRAINT "PK_T37" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "ObservationId"),
    CONSTRAINT "CK_T37_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T37_ObservationId" CHECK ("ObservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T37_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T37_OriginalBytes" CHECK (octet_length("OriginalBytes") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T37_PredecessorId" CHECK ("PredecessorId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T37_Reason" CHECK (octet_length("Reason") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T37_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T37_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T37_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T37_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T37_2" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "PredecessorId") REFERENCES tc_finance."DependencyObservations" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "ObservationId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T37_3" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "OperationId") REFERENCES tc_finance."FinancialOperationReceipts" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."DependencySnapshots" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ReservationId" uuid NOT NULL,
    "DependencyVersion" bigint NOT NULL,
    "BoundaryUtc" timestamp with time zone NOT NULL,
    "CanonicalBytes" bytea NOT NULL,
    "Complete" boolean NOT NULL,
    "Digest" bytea NOT NULL,
    "DomainId" uuid NOT NULL,
    "EdgeCount" integer NOT NULL,
    "EpochId" uuid NOT NULL,
    "LifecycleHead" uuid NOT NULL,
    "NodeCount" integer NOT NULL,
    "OperationId" uuid NOT NULL,
    "RecordCount" integer NOT NULL,
    "WorkBytes" bytea NOT NULL,
    CONSTRAINT "PK_T33" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion"),
    CONSTRAINT "AK_T33_0" UNIQUE ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "EpochId"),
    CONSTRAINT "AK_T33_1" UNIQUE ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "DomainId"),
    CONSTRAINT "CK_T33_0" CHECK ("DependencyVersion">0),
    CONSTRAINT "CK_T33_1" CHECK ("NodeCount" BETWEEN 0 AND 32),
    CONSTRAINT "CK_T33_2" CHECK ("EdgeCount" BETWEEN 0 AND 64),
    CONSTRAINT "CK_T33_3" CHECK ("RecordCount" BETWEEN 0 AND 128),
    CONSTRAINT "CK_T33_4" CHECK (octet_length("Digest")=32),
    CONSTRAINT "CK_T33_5" CHECK (octet_length("CanonicalBytes")<=65536),
    CONSTRAINT "CK_T33_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T33_CanonicalBytes" CHECK (octet_length("CanonicalBytes") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T33_Digest" CHECK (octet_length("Digest") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T33_DomainId" CHECK ("DomainId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T33_EpochId" CHECK ("EpochId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T33_LifecycleHead" CHECK ("LifecycleHead"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T33_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T33_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T33_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T33_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T33_WorkBytes" CHECK (octet_length("WorkBytes") BETWEEN 1 AND 1048576),
    CONSTRAINT "FK_T33_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T33_2" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "OperationId") REFERENCES tc_finance."FinancialOperationReceipts" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."OperationEffects" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "OperationId" uuid NOT NULL,
    "EffectOrdinal" integer NOT NULL,
    "AfterHead" uuid NOT NULL,
    "BeforeHead" uuid NOT NULL,
    "EventVersion" numeric NOT NULL,
    "Kind" integer NOT NULL,
    "ReservationId" uuid NOT NULL,
    CONSTRAINT "PK_T20" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "OperationId", "EffectOrdinal"),
    CONSTRAINT "CK_T20_0" CHECK ("EffectOrdinal" BETWEEN 0 AND 127),
    CONSTRAINT "CK_T20_1" CHECK ("Kind"=1),
    CONSTRAINT "CK_T20_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T20_AfterHead" CHECK ("AfterHead"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T20_BeforeHead" CHECK ("BeforeHead"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T20_EventVersion" CHECK (tc_finance.exact_integer("EventVersion")),
    CONSTRAINT "CK_T20_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T20_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T20_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T20_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T20_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T20_2" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "OperationId") REFERENCES tc_finance."FinancialOperationReceipts" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."ProtectedCloseObligations" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ObligationId" uuid NOT NULL,
    "Certificate" bytea NOT NULL,
    "DependencyId" bytea NOT NULL,
    "EpochId" uuid NOT NULL,
    "GenerationId" uuid NOT NULL,
    "Head" uuid NOT NULL,
    "ParentId" uuid NOT NULL,
    "PositionId" uuid,
    "ProducingOperation" uuid NOT NULL,
    "ProtectionId" uuid,
    "ReservationId" uuid NOT NULL,
    "RetainedVector" bytea NOT NULL,
    "StageId" uuid NOT NULL,
    "Status" integer NOT NULL,
    "Version" numeric NOT NULL,
    "WriterGrantId" uuid NOT NULL,
    CONSTRAINT "PK_T16" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ObligationId"),
    CONSTRAINT "AK_T16_0" UNIQUE ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyId"),
    CONSTRAINT "CK_T16_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T16_Certificate" CHECK (octet_length("Certificate") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T16_DependencyId" CHECK (octet_length("DependencyId") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T16_EpochId" CHECK ("EpochId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T16_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T16_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T16_ObligationId" CHECK ("ObligationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T16_ParentId" CHECK ("ParentId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T16_PositionId" CHECK ("PositionId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T16_ProducingOperation" CHECK ("ProducingOperation"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T16_ProtectionId" CHECK ("ProtectionId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T16_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T16_RetainedVector" CHECK (octet_length("RetainedVector") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T16_StageId" CHECK ("StageId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T16_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T16_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T16_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "CK_T16_WriterGrantId" CHECK ("WriterGrantId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T16_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T16_2" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ParentId", "StageId") REFERENCES tc_finance."EntryStages" ("UserId", "AccountId", "VenueAccountId", "ParentId", "StageId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T16_3" FOREIGN KEY ("UserId", "AccountId", "PositionId") REFERENCES public."PaperPositions" ("UserId", "AccountId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_T16_4" FOREIGN KEY ("UserId", "ProtectionId") REFERENCES public."PaperProtections" ("UserId", "Id") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."RecoveryManifestMembers" (
    "ManifestId" uuid NOT NULL,
    "MemberOrdinal" integer NOT NULL,
    "AccountId" uuid NOT NULL,
    "CanonicalMembership" bytea NOT NULL,
    "OperationId" uuid NOT NULL,
    "ReservationId" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "Version" numeric NOT NULL,
    CONSTRAINT "PK_T28" PRIMARY KEY ("ManifestId", "MemberOrdinal"),
    CONSTRAINT "AK_T28_0" UNIQUE ("ManifestId", "UserId", "AccountId", "VenueAccountId", "ReservationId", "Version"),
    CONSTRAINT "CK_T28_0" CHECK ("MemberOrdinal">=0),
    CONSTRAINT "CK_T28_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T28_CanonicalMembership" CHECK (octet_length("CanonicalMembership") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T28_ManifestId" CHECK ("ManifestId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T28_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T28_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T28_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T28_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T28_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "FK_T28_0" FOREIGN KEY ("ManifestId") REFERENCES tc_finance."RecoveryManifests" ("ManifestId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."ReservationBalances" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ReservationId" uuid NOT NULL,
    "EpochId" uuid NOT NULL,
    "DimensionCode" integer NOT NULL,
    "Consumed" numeric NOT NULL,
    "DomainId" uuid NOT NULL,
    "GenerationId" uuid NOT NULL,
    "Granted" numeric NOT NULL,
    "Head" uuid NOT NULL,
    "ProducingOperation" uuid NOT NULL,
    "Released" numeric NOT NULL,
    "Remaining" numeric NOT NULL,
    "UnitId" uuid NOT NULL,
    "UnitVersion" bigint NOT NULL,
    "Version" numeric NOT NULL,
    "WriterGrantId" uuid NOT NULL,
    CONSTRAINT "PK_T15" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DimensionCode"),
    CONSTRAINT "CK_T15_0" CHECK ("Granted">=0 AND "Remaining">=0 AND "Consumed">=0 AND "Released">=0),
    CONSTRAINT "CK_T15_1" CHECK ("Granted"="Remaining"+"Consumed"+"Released"),
    CONSTRAINT "CK_T15_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T15_Consumed" CHECK (tc_finance.exact_integer("Consumed")),
    CONSTRAINT "CK_T15_DomainId" CHECK ("DomainId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T15_EpochId" CHECK ("EpochId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T15_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T15_Granted" CHECK (tc_finance.exact_integer("Granted")),
    CONSTRAINT "CK_T15_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T15_ProducingOperation" CHECK ("ProducingOperation"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T15_Released" CHECK (tc_finance.exact_integer("Released")),
    CONSTRAINT "CK_T15_Remaining" CHECK (tc_finance.exact_integer("Remaining")),
    CONSTRAINT "CK_T15_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T15_UnitId" CHECK ("UnitId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T15_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T15_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T15_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "CK_T15_WriterGrantId" CHECK ("WriterGrantId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T15_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T15_2" FOREIGN KEY ("DomainId", "DimensionCode", "UnitId", "UnitVersion") REFERENCES tc_finance."DomainDimensions" ("DomainId", "DimensionCode", "UnitId", "UnitVersion") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."ReservationCheckpoints" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ReservationId" uuid NOT NULL,
    "Version" numeric NOT NULL,
    "CanonicalProjection" bytea NOT NULL,
    "EpochId" uuid NOT NULL,
    "Head" uuid NOT NULL,
    "OperationId" uuid NOT NULL,
    "ProfileHash" bytea NOT NULL,
    "ProfileId" uuid NOT NULL,
    "ProfileVersion" bigint NOT NULL,
    CONSTRAINT "PK_T26" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "Version"),
    CONSTRAINT "CK_T26_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T26_CanonicalProjection" CHECK (octet_length("CanonicalProjection") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T26_EpochId" CHECK ("EpochId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T26_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T26_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T26_ProfileHash" CHECK (octet_length("ProfileHash") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T26_ProfileId" CHECK ("ProfileId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T26_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T26_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T26_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T26_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "FK_T26_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T26_2" FOREIGN KEY ("ProfileId", "ProfileVersion", "ProfileHash") REFERENCES tc_finance."CapacityProfileHistory" ("ProfileId", "ProfileVersion", "ProfileHash") ON DELETE RESTRICT,
    CONSTRAINT "FK_T26_3" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "OperationId") REFERENCES tc_finance."FinancialOperationReceipts" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."ReservationEpochs" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ReservationId" uuid NOT NULL,
    "EpochId" uuid NOT NULL,
    "AdmissionOperationId" uuid NOT NULL,
    "Certificate" bytea NOT NULL,
    "DomainId" uuid NOT NULL,
    "OriginalEnvelope" bytea NOT NULL,
    "PredecessorEpochId" uuid,
    "ProfileHash" bytea NOT NULL,
    "ProfileId" uuid NOT NULL,
    "ProfileVersion" bigint NOT NULL,
    CONSTRAINT "PK_T14" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId"),
    CONSTRAINT "AK_T14_0" UNIQUE ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId"),
    CONSTRAINT "CK_T14_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T14_AdmissionOperationId" CHECK ("AdmissionOperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T14_Certificate" CHECK (octet_length("Certificate") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T14_DomainId" CHECK ("DomainId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T14_EpochId" CHECK ("EpochId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T14_OriginalEnvelope" CHECK (octet_length("OriginalEnvelope") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T14_PredecessorEpochId" CHECK ("PredecessorEpochId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T14_ProfileHash" CHECK (octet_length("ProfileHash") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T14_ProfileId" CHECK ("ProfileId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T14_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T14_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T14_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T14_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T14_2" FOREIGN KEY ("DomainId", "ProfileId", "ProfileVersion", "ProfileHash") REFERENCES tc_finance."AccountingDomains" ("DomainId", "ProfileId", "ProfileVersion", "ProfileHash") ON DELETE RESTRICT,
    CONSTRAINT "FK_T14_3" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "PredecessorEpochId") REFERENCES tc_finance."ReservationEpochs" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T14_4" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "AdmissionOperationId") REFERENCES tc_finance."FinancialOperationReceipts" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."ReservationEvents" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ReservationId" uuid NOT NULL,
    "EventVersion" numeric NOT NULL,
    "CanonicalEvidence" bytea NOT NULL,
    "DomainId" uuid NOT NULL,
    "EffectOrdinal" integer NOT NULL,
    "EpochId" uuid NOT NULL,
    "EventId" uuid NOT NULL,
    "Grammar" bytea NOT NULL,
    "Head" uuid NOT NULL,
    "OperationId" uuid NOT NULL,
    "PreviousHead" uuid NOT NULL,
    "PreviousVersion" numeric NOT NULL,
    CONSTRAINT "PK_T17" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion"),
    CONSTRAINT "AK_T17_0" UNIQUE ("UserId", "AccountId", "VenueAccountId", "EventId"),
    CONSTRAINT "AK_T17_1" UNIQUE ("UserId", "AccountId", "VenueAccountId", "OperationId", "ReservationId", "EffectOrdinal"),
    CONSTRAINT "AK_T17_2" UNIQUE ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion", "DomainId"),
    CONSTRAINT "CK_T17_0" CHECK ("EventVersion">0 AND "PreviousVersion"="EventVersion"-1),
    CONSTRAINT "CK_T17_1" CHECK ("EffectOrdinal">=0),
    CONSTRAINT "CK_T17_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T17_CanonicalEvidence" CHECK (octet_length("CanonicalEvidence") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T17_DomainId" CHECK ("DomainId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T17_EpochId" CHECK ("EpochId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T17_EventId" CHECK ("EventId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T17_EventVersion" CHECK (tc_finance.exact_integer("EventVersion")),
    CONSTRAINT "CK_T17_Grammar" CHECK (octet_length("Grammar") BETWEEN 1 AND 256),
    CONSTRAINT "CK_T17_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T17_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T17_PreviousHead" CHECK ("PreviousHead"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T17_PreviousVersion" CHECK (tc_finance.exact_integer("PreviousVersion")),
    CONSTRAINT "CK_T17_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T17_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T17_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T17_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T17_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId") REFERENCES tc_finance."ReservationEpochs" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T17_2" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "OperationId") REFERENCES tc_finance."FinancialOperationReceipts" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T17_3" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId") REFERENCES tc_finance."ReservationEpochs" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."Reservations" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ReservationId" uuid NOT NULL,
    "ActiveEpochId" uuid NOT NULL,
    "DomainId" uuid NOT NULL,
    "GenerationId" uuid NOT NULL,
    "Head" uuid NOT NULL,
    "ParentId" uuid NOT NULL,
    "ProducingOperation" uuid NOT NULL,
    "Purpose" integer NOT NULL,
    "StageId" uuid NOT NULL,
    "Version" numeric NOT NULL,
    "WriterGrantId" uuid NOT NULL,
    CONSTRAINT "PK_T13" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId"),
    CONSTRAINT "AK_T13_0" UNIQUE ("UserId", "AccountId", "VenueAccountId", "StageId", "Purpose"),
    CONSTRAINT "AK_T13_1" UNIQUE ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DomainId"),
    CONSTRAINT "CK_T13_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T13_ActiveEpochId" CHECK ("ActiveEpochId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T13_DomainId" CHECK ("DomainId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T13_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T13_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T13_ParentId" CHECK ("ParentId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T13_ProducingOperation" CHECK ("ProducingOperation"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T13_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T13_StageId" CHECK ("StageId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T13_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T13_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T13_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "CK_T13_WriterGrantId" CHECK ("WriterGrantId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T13_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T13_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ParentId", "StageId") REFERENCES tc_finance."EntryStages" ("UserId", "AccountId", "VenueAccountId", "ParentId", "StageId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T13_2" FOREIGN KEY ("DomainId") REFERENCES tc_finance."AccountingDomains" ("DomainId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T13_3" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "ActiveEpochId") REFERENCES tc_finance."ReservationEpochs" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T13_4" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ParentId", "DomainId") REFERENCES tc_finance."ParentTradeIntents" ("UserId", "AccountId", "VenueAccountId", "ParentId", "DomainId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."ReservationEventAmounts" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ReservationId" uuid NOT NULL,
    "EventVersion" numeric NOT NULL,
    "DimensionCode" integer NOT NULL,
    "ConsumedDelta" numeric NOT NULL,
    "DomainId" uuid NOT NULL,
    "GrantedDelta" numeric NOT NULL,
    "ReleasedDelta" numeric NOT NULL,
    "RemainingDelta" numeric NOT NULL,
    "UnitId" uuid NOT NULL,
    "UnitVersion" bigint NOT NULL,
    CONSTRAINT "PK_T18" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion", "DimensionCode"),
    CONSTRAINT "CK_T18_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T18_ConsumedDelta" CHECK (tc_finance.exact_integer("ConsumedDelta")),
    CONSTRAINT "CK_T18_DomainId" CHECK ("DomainId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T18_EventVersion" CHECK (tc_finance.exact_integer("EventVersion")),
    CONSTRAINT "CK_T18_GrantedDelta" CHECK (tc_finance.exact_integer("GrantedDelta")),
    CONSTRAINT "CK_T18_ReleasedDelta" CHECK (tc_finance.exact_integer("ReleasedDelta")),
    CONSTRAINT "CK_T18_RemainingDelta" CHECK (tc_finance.exact_integer("RemainingDelta")),
    CONSTRAINT "CK_T18_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T18_UnitId" CHECK ("UnitId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T18_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T18_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T18_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T18_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion") REFERENCES tc_finance."ReservationEvents" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion") ON DELETE RESTRICT,
    CONSTRAINT "FK_T18_2" FOREIGN KEY ("DomainId", "DimensionCode", "UnitId", "UnitVersion") REFERENCES tc_finance."DomainDimensions" ("DomainId", "DimensionCode", "UnitId", "UnitVersion") ON DELETE RESTRICT,
    CONSTRAINT "FK_T18_3" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion", "DomainId") REFERENCES tc_finance."ReservationEvents" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion", "DomainId") ON DELETE RESTRICT
);

CREATE INDEX "IX_AccountingDomains_ProfileId_ProfileVersion_ProfileHash" ON tc_finance."AccountingDomains" ("ProfileId", "ProfileVersion", "ProfileHash");

CREATE INDEX "IX_AttributionRecords_UserId_AccountId_VenueAccountId_Attribut~" ON tc_finance."AttributionRecords" ("UserId", "AccountId", "VenueAccountId", "AttributionId", "PredecessorRevision");

CREATE INDEX "IX_AttributionRecords_UserId_AccountId_VenueAccountId_Operatio~" ON tc_finance."AttributionRecords" ("UserId", "AccountId", "VenueAccountId", "OperationId");

CREATE INDEX "IX_AttributionRecords_UserId_AccountId_VenueAccountId_Reserva~1" ON tc_finance."AttributionRecords" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "ObservationId");

CREATE INDEX "IX_AttributionRecords_UserId_AccountId_VenueAccountId_Reservat~" ON tc_finance."AttributionRecords" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId");

CREATE INDEX "IX_AuthorityEvents_UserId_AccountId_VenueAccountId" ON tc_finance."AuthorityEvents" ("UserId", "AccountId", "VenueAccountId");

CREATE INDEX "IX_AuthorizationAuthorityHeads_UserId_AccountId_VenueAccountId" ON tc_finance."AuthorizationAuthorityHeads" ("UserId", "AccountId", "VenueAccountId");

CREATE INDEX "IX_DependencyBuckets_DomainId_DimensionCode_UnitId_UnitVersion" ON tc_finance."DependencyBuckets" ("DomainId", "DimensionCode", "UnitId", "UnitVersion");

CREATE INDEX "IX_DependencyBuckets_UserId_AccountId_VenueAccountId_Reservati~" ON tc_finance."DependencyBuckets" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "DomainId");

CREATE INDEX "IX_DependencyEdges_UserId_AccountId_VenueAccountId_Reservatio~1" ON tc_finance."DependencyEdges" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "ToMemberId");

CREATE INDEX "IX_DependencyEdges_UserId_AccountId_VenueAccountId_Reservation~" ON tc_finance."DependencyEdges" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "FromMemberId");

CREATE INDEX "IX_DependencyMembers_UserId_AccountId_OrderId" ON tc_finance."DependencyMembers" ("UserId", "AccountId", "OrderId");

CREATE INDEX "IX_DependencyMembers_UserId_AccountId_PositionId" ON tc_finance."DependencyMembers" ("UserId", "AccountId", "PositionId");

CREATE INDEX "IX_DependencyMembers_UserId_AccountId_VenueAccountId_Obligatio~" ON tc_finance."DependencyMembers" ("UserId", "AccountId", "VenueAccountId", "ObligationId");

CREATE INDEX "IX_DependencyMembers_UserId_ProtectionId" ON tc_finance."DependencyMembers" ("UserId", "ProtectionId");

CREATE INDEX "IX_DependencyObservations_UserId_AccountId_VenueAccountId_Oper~" ON tc_finance."DependencyObservations" ("UserId", "AccountId", "VenueAccountId", "OperationId");

CREATE INDEX "IX_DependencyObservations_UserId_AccountId_VenueAccountId_Rese~" ON tc_finance."DependencyObservations" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "PredecessorId");

CREATE INDEX "IX_T37_0" ON tc_finance."DependencyObservations" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion");

CREATE INDEX "IX_DependencySnapshots_UserId_AccountId_VenueAccountId_Operati~" ON tc_finance."DependencySnapshots" ("UserId", "AccountId", "VenueAccountId", "OperationId");

CREATE INDEX "IX_DependencySnapshots_UserId_AccountId_VenueAccountId_Reserva~" ON tc_finance."DependencySnapshots" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId");

CREATE INDEX "IX_DomainDimensions_UnitId_UnitVersion" ON tc_finance."DomainDimensions" ("UnitId", "UnitVersion");

CREATE INDEX "IX_FinancialOperationReceipts_ProfileId_ProfileVersion_Profile~" ON tc_finance."FinancialOperationReceipts" ("ProfileId", "ProfileVersion", "ProfileHash");

CREATE INDEX "IX_OperationEffects_UserId_AccountId_VenueAccountId_Reservatio~" ON tc_finance."OperationEffects" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion");

CREATE INDEX "IX_OperationSourceUses_UserId_AccountId_VenueAccountId_Operati~" ON tc_finance."OperationSourceUses" ("UserId", "AccountId", "VenueAccountId", "OperationId");

CREATE INDEX "IX_T30_0" ON tc_finance."OutboxDeliveryState" ("Status", "NextDueUtc", "UserId", "AccountId", "VenueAccountId", "MessageId");

CREATE INDEX "IX_T01_0" ON tc_finance."OwnedVenueBindings" ("UserId", "VenueAccountId");

CREATE INDEX "IX_ParentTradeIntents_DomainId" ON tc_finance."ParentTradeIntents" ("DomainId");

CREATE INDEX "IX_PoolBalances_DomainId_DimensionCode_UnitId_UnitVersion" ON tc_finance."PoolBalances" ("DomainId", "DimensionCode", "UnitId", "UnitVersion");

CREATE INDEX "IX_PoolBalances_UserId_AccountId_VenueAccountId_PoolId_DomainId" ON tc_finance."PoolBalances" ("UserId", "AccountId", "VenueAccountId", "PoolId", "DomainId");

CREATE INDEX "IX_ProtectedCloseObligations_UserId_AccountId_PositionId" ON tc_finance."ProtectedCloseObligations" ("UserId", "AccountId", "PositionId");

CREATE INDEX "IX_ProtectedCloseObligations_UserId_AccountId_VenueAccountId_P~" ON tc_finance."ProtectedCloseObligations" ("UserId", "AccountId", "VenueAccountId", "ParentId", "StageId");

CREATE INDEX "IX_ProtectedCloseObligations_UserId_AccountId_VenueAccountId_R~" ON tc_finance."ProtectedCloseObligations" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId");

CREATE INDEX "IX_ProtectedCloseObligations_UserId_ProtectionId" ON tc_finance."ProtectedCloseObligations" ("UserId", "ProtectionId");

CREATE INDEX "IX_RecoveryAuthorityHead_DeploymentId_GenerationId" ON tc_finance."RecoveryAuthorityHead" ("DeploymentId", "GenerationId");

CREATE INDEX "IX_RecoveryGenerations_DeploymentId_PredecessorId" ON tc_finance."RecoveryGenerations" ("DeploymentId", "PredecessorId");

CREATE INDEX "IX_RecoveryManifestMembers_UserId_AccountId_VenueAccountId_Res~" ON tc_finance."RecoveryManifestMembers" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "Version");

CREATE INDEX "IX_RecoveryManifests_DeploymentId_GenerationId" ON tc_finance."RecoveryManifests" ("DeploymentId", "GenerationId");

CREATE INDEX "IX_RecoveryManifests_DeploymentId_PriorManifestId" ON tc_finance."RecoveryManifests" ("DeploymentId", "PriorManifestId");

CREATE INDEX "IX_ReservationBalances_DomainId_DimensionCode_UnitId_UnitVersi~" ON tc_finance."ReservationBalances" ("DomainId", "DimensionCode", "UnitId", "UnitVersion");

CREATE INDEX "IX_ReservationBalances_UserId_AccountId_VenueAccountId_Reserva~" ON tc_finance."ReservationBalances" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId");

CREATE INDEX "IX_ReservationCheckpoints_ProfileId_ProfileVersion_ProfileHash" ON tc_finance."ReservationCheckpoints" ("ProfileId", "ProfileVersion", "ProfileHash");

CREATE INDEX "IX_ReservationCheckpoints_UserId_AccountId_VenueAccountId_Oper~" ON tc_finance."ReservationCheckpoints" ("UserId", "AccountId", "VenueAccountId", "OperationId");

CREATE INDEX "IX_ReservationCheckpoints_UserId_AccountId_VenueAccountId_Rese~" ON tc_finance."ReservationCheckpoints" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId");

CREATE INDEX "IX_ReservationEpochs_DomainId_ProfileId_ProfileVersion_Profile~" ON tc_finance."ReservationEpochs" ("DomainId", "ProfileId", "ProfileVersion", "ProfileHash");

CREATE INDEX "IX_ReservationEpochs_UserId_AccountId_VenueAccountId_Admission~" ON tc_finance."ReservationEpochs" ("UserId", "AccountId", "VenueAccountId", "AdmissionOperationId");

CREATE INDEX "IX_ReservationEpochs_UserId_AccountId_VenueAccountId_Reservat~1" ON tc_finance."ReservationEpochs" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "PredecessorEpochId");

CREATE INDEX "IX_ReservationEpochs_UserId_AccountId_VenueAccountId_Reservati~" ON tc_finance."ReservationEpochs" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DomainId");

CREATE INDEX "IX_ReservationEventAmounts_DomainId_DimensionCode_UnitId_UnitV~" ON tc_finance."ReservationEventAmounts" ("DomainId", "DimensionCode", "UnitId", "UnitVersion");

CREATE INDEX "IX_ReservationEventAmounts_UserId_AccountId_VenueAccountId_Res~" ON tc_finance."ReservationEventAmounts" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion", "DomainId");

CREATE INDEX "IX_ReservationEvents_UserId_AccountId_VenueAccountId_Reservati~" ON tc_finance."ReservationEvents" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId");

CREATE INDEX "IX_ReservationPools_DomainId" ON tc_finance."ReservationPools" ("DomainId");

CREATE INDEX "IX_Reservations_DomainId" ON tc_finance."Reservations" ("DomainId");

CREATE INDEX "IX_Reservations_UserId_AccountId_VenueAccountId_ParentId_Domai~" ON tc_finance."Reservations" ("UserId", "AccountId", "VenueAccountId", "ParentId", "DomainId");

CREATE INDEX "IX_Reservations_UserId_AccountId_VenueAccountId_ParentId_Stage~" ON tc_finance."Reservations" ("UserId", "AccountId", "VenueAccountId", "ParentId", "StageId");

CREATE INDEX "IX_Reservations_UserId_AccountId_VenueAccountId_ReservationId_~" ON tc_finance."Reservations" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "ActiveEpochId");

CREATE UNIQUE INDEX "UX_T41_0" ON tc_finance."SecurityAuditEvents" ("UserId", "AccountId", "VenueAccountId", "OperationId", "Kind");

CREATE INDEX "IX_WriterAuthorityHeads_UserId_AccountId_VenueAccountId_Writer~" ON tc_finance."WriterAuthorityHeads" ("UserId", "AccountId", "VenueAccountId", "WriterGrantId");

CREATE INDEX "IX_WriterGrants_DeploymentId_GenerationId" ON tc_finance."WriterGrants" ("DeploymentId", "GenerationId");

ALTER TABLE tc_finance."AttributionRecords" ADD CONSTRAINT "FK_T38_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId") REFERENCES tc_finance."ReservationEpochs" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId") ON DELETE RESTRICT;

ALTER TABLE tc_finance."AttributionRecords" ADD CONSTRAINT "FK_T38_2" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "ObservationId") REFERENCES tc_finance."DependencyObservations" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "ObservationId") ON DELETE RESTRICT;

ALTER TABLE tc_finance."DependencyBuckets" ADD CONSTRAINT "FK_T36_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion") REFERENCES tc_finance."DependencySnapshots" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion") ON DELETE RESTRICT;

ALTER TABLE tc_finance."DependencyBuckets" ADD CONSTRAINT "FK_T36_3" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "DomainId") REFERENCES tc_finance."DependencySnapshots" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "DomainId") ON DELETE RESTRICT;

ALTER TABLE tc_finance."DependencyEdges" ADD CONSTRAINT "FK_T35_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "FromMemberId") REFERENCES tc_finance."DependencyMembers" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "MemberId") ON DELETE RESTRICT;

ALTER TABLE tc_finance."DependencyEdges" ADD CONSTRAINT "FK_T35_2" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "ToMemberId") REFERENCES tc_finance."DependencyMembers" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion", "MemberId") ON DELETE RESTRICT;

ALTER TABLE tc_finance."DependencyMembers" ADD CONSTRAINT "FK_T34_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion") REFERENCES tc_finance."DependencySnapshots" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion") ON DELETE RESTRICT;

ALTER TABLE tc_finance."DependencyMembers" ADD CONSTRAINT "FK_T34_5" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ObligationId") REFERENCES tc_finance."ProtectedCloseObligations" ("UserId", "AccountId", "VenueAccountId", "ObligationId") ON DELETE RESTRICT;

ALTER TABLE tc_finance."DependencyObservations" ADD CONSTRAINT "FK_T37_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion") REFERENCES tc_finance."DependencySnapshots" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion") ON DELETE RESTRICT;

ALTER TABLE tc_finance."DependencySnapshots" ADD CONSTRAINT "FK_T33_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId") REFERENCES tc_finance."ReservationEpochs" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId") ON DELETE RESTRICT;

ALTER TABLE tc_finance."DependencySnapshots" ADD CONSTRAINT "FK_T33_3" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId") REFERENCES tc_finance."ReservationEpochs" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId") ON DELETE RESTRICT;

ALTER TABLE tc_finance."OperationEffects" ADD CONSTRAINT "FK_T20_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion") REFERENCES tc_finance."ReservationEvents" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EventVersion") ON DELETE RESTRICT;

ALTER TABLE tc_finance."ProtectedCloseObligations" ADD CONSTRAINT "FK_T16_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId") REFERENCES tc_finance."ReservationEpochs" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId") ON DELETE RESTRICT;

ALTER TABLE tc_finance."RecoveryManifestMembers" ADD CONSTRAINT "FK_T28_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "Version") REFERENCES tc_finance."ReservationCheckpoints" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "Version") ON DELETE RESTRICT;

ALTER TABLE tc_finance."ReservationBalances" ADD CONSTRAINT "FK_T15_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId") REFERENCES tc_finance."ReservationEpochs" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId", "DomainId") ON DELETE RESTRICT;

ALTER TABLE tc_finance."ReservationCheckpoints" ADD CONSTRAINT "FK_T26_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId") REFERENCES tc_finance."ReservationEpochs" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "EpochId") ON DELETE RESTRICT;

ALTER TABLE tc_finance."ReservationEpochs" ADD CONSTRAINT "FK_T14_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DomainId") REFERENCES tc_finance."Reservations" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DomainId") ON DELETE RESTRICT;

CREATE TRIGGER "immutable_T01" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."OwnedVenueBindings" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T02" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."UnitDefinitions" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T03" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."CapacityProfileHistory" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T04" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."AccountingDomains" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T05" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."DomainDimensions" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
ALTER TABLE tc_finance."Reservations" ALTER CONSTRAINT "FK_T13_3" DEFERRABLE INITIALLY DEFERRED;
ALTER TABLE tc_finance."ReservationEpochs" ALTER CONSTRAINT "FK_T14_4" DEFERRABLE INITIALLY DEFERRED;
CREATE TRIGGER "immutable_T14" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."ReservationEpochs" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
ALTER TABLE tc_finance."ReservationEvents" ALTER CONSTRAINT "FK_T17_2" DEFERRABLE INITIALLY DEFERRED;
CREATE TRIGGER "immutable_T17" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."ReservationEvents" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T18" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."ReservationEventAmounts" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
ALTER TABLE tc_finance."FinancialOperationReceipts" ADD CONSTRAINT "FK_T19_seal" FOREIGN KEY ("UserId","AccountId","VenueAccountId","OperationId") REFERENCES tc_finance."OperationSeals" ("UserId","AccountId","VenueAccountId","OperationId") ON DELETE RESTRICT DEFERRABLE INITIALLY DEFERRED;
CREATE TRIGGER "immutable_T19" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."FinancialOperationReceipts" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
ALTER TABLE tc_finance."OperationEffects" ALTER CONSTRAINT "FK_T20_2" DEFERRABLE INITIALLY DEFERRED;
CREATE TRIGGER "immutable_T20" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."OperationEffects" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
ALTER TABLE tc_finance."OperationSeals" ALTER CONSTRAINT "FK_T21_1" DEFERRABLE INITIALLY DEFERRED;
CREATE TRIGGER "immutable_T21" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."OperationSeals" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T22" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."WriterGrants" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T24" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."RecoveryGenerations" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
ALTER TABLE tc_finance."ReservationCheckpoints" ALTER CONSTRAINT "FK_T26_3" DEFERRABLE INITIALLY DEFERRED;
CREATE TRIGGER "immutable_T26" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."ReservationCheckpoints" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T27" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."RecoveryManifests" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T28" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."RecoveryManifestMembers" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
ALTER TABLE tc_finance."FinancialOutbox" ALTER CONSTRAINT "FK_T29_1" DEFERRABLE INITIALLY DEFERRED;
CREATE TRIGGER "immutable_T29" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."FinancialOutbox" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T32" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."OperationAttemptFacts" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
ALTER TABLE tc_finance."DependencySnapshots" ALTER CONSTRAINT "FK_T33_2" DEFERRABLE INITIALLY DEFERRED;
CREATE TRIGGER "immutable_T33" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."DependencySnapshots" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T34" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."DependencyMembers" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T35" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."DependencyEdges" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T36" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."DependencyBuckets" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
ALTER TABLE tc_finance."DependencyObservations" ALTER CONSTRAINT "FK_T37_3" DEFERRABLE INITIALLY DEFERRED;
CREATE TRIGGER "immutable_T37" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."DependencyObservations" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
ALTER TABLE tc_finance."AttributionRecords" ALTER CONSTRAINT "FK_T38_4" DEFERRABLE INITIALLY DEFERRED;
CREATE TRIGGER "immutable_T38" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."AttributionRecords" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
ALTER TABLE tc_finance."OperationSourceUses" ALTER CONSTRAINT "FK_T39_1" DEFERRABLE INITIALLY DEFERRED;
CREATE TRIGGER "immutable_T39" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."OperationSourceUses" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER "immutable_T40" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."AuthorityEvents" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
ALTER TABLE tc_finance."SecurityAuditEvents" ALTER CONSTRAINT "FK_T41_0" DEFERRABLE INITIALLY DEFERRED;
CREATE TRIGGER "immutable_T41" BEFORE UPDATE OR DELETE OR TRUNCATE ON tc_finance."SecurityAuditEvents" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE FUNCTION tc_finance.validate_operation() RETURNS trigger
LANGUAGE plpgsql SET search_path=pg_catalog,pg_temp AS $$
DECLARE r record; effect_count integer; low_ordinal integer; high_ordinal integer;
BEGIN
 IF NEW."OperationId" IS NULL THEN RETURN NULL; END IF;
 SELECT * INTO r FROM tc_finance."FinancialOperationReceipts" WHERE "UserId"=NEW."UserId"
   AND "AccountId"=NEW."AccountId" AND "VenueAccountId"=NEW."VenueAccountId" AND "OperationId"=NEW."OperationId";
 IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='23514',MESSAGE='missing receipt'; END IF;
 SELECT count(*),min("EffectOrdinal"),max("EffectOrdinal") INTO effect_count,low_ordinal,high_ordinal
 FROM tc_finance."OperationEffects" WHERE "UserId"=r."UserId" AND "AccountId"=r."AccountId"
   AND "VenueAccountId"=r."VenueAccountId" AND "OperationId"=r."OperationId";
 IF effect_count<>r."EffectCount" OR (effect_count>0 AND (low_ordinal<>0 OR high_ordinal<>effect_count-1))
  OR NOT EXISTS (SELECT 1 FROM tc_finance."OperationSeals" s WHERE s."UserId"=r."UserId"
    AND s."AccountId"=r."AccountId" AND s."VenueAccountId"=r."VenueAccountId" AND s."OperationId"=r."OperationId"
    AND s."EffectCount"=effect_count AND s."Digest"=pg_catalog.sha256(s."CanonicalWriteSet"))
  OR NOT EXISTS (SELECT 1 FROM tc_finance."SecurityAuditEvents" a WHERE a."UserId"=r."UserId"
    AND a."AccountId"=r."AccountId" AND a."VenueAccountId"=r."VenueAccountId" AND a."OperationId"=r."OperationId" AND a."Kind"=1)
  OR NOT EXISTS (SELECT 1 FROM tc_finance."FinancialOutbox" o WHERE o."UserId"=r."UserId"
    AND o."AccountId"=r."AccountId" AND o."VenueAccountId"=r."VenueAccountId" AND o."OperationId"=r."OperationId") THEN
   RAISE EXCEPTION USING ERRCODE='23514',MESSAGE='incomplete financial write set';
 END IF;
 RETURN NULL;
END $$;
REVOKE ALL ON FUNCTION tc_finance.validate_operation() FROM PUBLIC;
CREATE CONSTRAINT TRIGGER "finalize_FinancialOperationReceipts" AFTER INSERT ON tc_finance."FinancialOperationReceipts" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_operation();
CREATE CONSTRAINT TRIGGER "finalize_OperationEffects" AFTER INSERT ON tc_finance."OperationEffects" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_operation();
CREATE CONSTRAINT TRIGGER "finalize_OperationSeals" AFTER INSERT ON tc_finance."OperationSeals" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_operation();
CREATE CONSTRAINT TRIGGER "finalize_SecurityAuditEvents" AFTER INSERT ON tc_finance."SecurityAuditEvents" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_operation();
CREATE CONSTRAINT TRIGGER "finalize_FinancialOutbox" AFTER INSERT ON tc_finance."FinancialOutbox" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_operation();
CREATE FUNCTION tc_finance.validate_epoch() RETURNS trigger
LANGUAGE plpgsql SET search_path=pg_catalog,pg_temp AS $$
BEGIN
 IF (SELECT count(*) FROM tc_finance."ReservationBalances" b WHERE b."UserId"=NEW."UserId"
   AND b."AccountId"=NEW."AccountId" AND b."VenueAccountId"=NEW."VenueAccountId"
   AND b."ReservationId"=NEW."ReservationId" AND b."EpochId"=NEW."EpochId")<>4 THEN
   RAISE EXCEPTION USING ERRCODE='23514',MESSAGE='epoch requires four exact dimensions';
 END IF;
 RETURN NULL;
END $$;
REVOKE ALL ON FUNCTION tc_finance.validate_epoch() FROM PUBLIC;
CREATE CONSTRAINT TRIGGER four_dimensions AFTER INSERT ON tc_finance."ReservationEpochs"
DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_epoch();

INSERT INTO tc_finance."__G02MigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261203233133_G02FinancialFoundation', '10.0.15');


GRANT SELECT ON tc_finance."__G02MigrationsHistory" TO tradecore_paper_test_migrator;
DO $post$ BEGIN
 IF (SELECT count(*) FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
    WHERE n.nspname='tc_finance' AND c.relkind='r' AND c.relname<>'__G02MigrationsHistory')<>42
    OR EXISTS (SELECT 1 FROM pg_catalog.pg_constraint c JOIN pg_catalog.pg_namespace n ON n.oid=c.connamespace
      WHERE n.nspname='tc_finance' AND NOT c.convalidated) THEN
  RAISE EXCEPTION 'G02 schema installation postcondition failed';
 END IF;
END $post$;
