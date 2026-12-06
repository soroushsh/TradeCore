START TRANSACTION;
SET LOCAL ROLE tradecore_paper_ledger_owner;
SET LOCAL search_path=pg_catalog,pg_temp;
SET LOCAL lock_timeout='2s';
SET LOCAL statement_timeout='60s';
SELECT pg_catalog.pg_advisory_xact_lock(741620241204);
DO $guard$ BEGIN
 IF current_database()<>'tradecore_paper_test' OR session_user<>'tradecore_paper_test_migrator'
    OR current_user<>'tradecore_paper_ledger_owner' OR current_setting('transaction_read_only')<>'off'
    OR ARRAY(SELECT "MigrationId" FROM tc_finance."__G02MigrationsHistory" ORDER BY "MigrationId")
       <>ARRAY['20261203233133_G02FinancialFoundation','20261203235806_G02SealedMembershipClosure','20261204004832_G02OriginalMemberTransaction']::varchar(150)[]
    OR pg_catalog.to_regclass('tc_finance."ServiceAccountBindings"') IS NOT NULL
    OR pg_catalog.to_regclass('tc_finance."EntryLifecycleHeads"') IS NOT NULL
    OR pg_catalog.to_regclass('tc_finance."RetainOperationEvidence"') IS NOT NULL THEN
  RAISE EXCEPTION 'G02 retention companion target or prerequisite rejected';
 END IF;
END $guard$;
CREATE TABLE tc_finance."EntryLifecycleHeads" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "ReservationId" uuid NOT NULL,
    "CanonicalState" bytea NOT NULL,
    "DependencyHead" uuid NOT NULL,
    "DependencyVersion" bigint NOT NULL,
    "GenerationId" uuid NOT NULL,
    "Head" uuid NOT NULL,
    "OrderGeneration" uuid NOT NULL,
    "OrderId" uuid NOT NULL,
    "Version" numeric NOT NULL,
    "WriterGrantId" uuid NOT NULL,
    CONSTRAINT "PK_T44" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId"),
    CONSTRAINT "CK_T44_0" CHECK ("Version">=0),
    CONSTRAINT "CK_T44_1" CHECK ("DependencyVersion">0),
    CONSTRAINT "CK_T44_2" CHECK (substring("CanonicalState" FROM 1 FOR 6)=decode('54434c533100','hex')),
    CONSTRAINT "CK_T44_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T44_CanonicalState" CHECK (octet_length("CanonicalState") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T44_DependencyHead" CHECK ("DependencyHead"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T44_GenerationId" CHECK ("GenerationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T44_Head" CHECK ("Head"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T44_OrderGeneration" CHECK ("OrderGeneration"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T44_OrderId" CHECK ("OrderId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T44_ReservationId" CHECK ("ReservationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T44_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T44_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T44_Version" CHECK (tc_finance.exact_integer("Version")),
    CONSTRAINT "CK_T44_WriterGrantId" CHECK ("WriterGrantId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T44_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T44_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId") REFERENCES tc_finance."Reservations" ("UserId", "AccountId", "VenueAccountId", "ReservationId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T44_2" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion") REFERENCES tc_finance."DependencySnapshots" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."RetainOperationEvidence" (
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "OperationId" uuid NOT NULL,
    "AfterState" bytea NOT NULL,
    "BeforeState" bytea NOT NULL,
    "FinalWork" bytea NOT NULL,
    "OriginalCommand" bytea NOT NULL,
    CONSTRAINT "PK_T45" PRIMARY KEY ("UserId", "AccountId", "VenueAccountId", "OperationId"),
    CONSTRAINT "CK_T45_0" CHECK (octet_length("OriginalCommand") BETWEEN 7 AND 65536 AND substring("OriginalCommand" FROM 1 FOR 7)=decode('544c434d443100','hex')),
    CONSTRAINT "CK_T45_1" CHECK (substring("BeforeState" FROM 1 FOR 6)=decode('54434c533100','hex')),
    CONSTRAINT "CK_T45_2" CHECK (substring("AfterState" FROM 1 FOR 6)=decode('54434c533100','hex')),
    CONSTRAINT "CK_T45_3" CHECK (octet_length("FinalWork")=86 AND substring("FinalWork" FROM 1 FOR 6)=decode('5457524b3100','hex')),
    CONSTRAINT "CK_T45_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T45_AfterState" CHECK (octet_length("AfterState") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T45_BeforeState" CHECK (octet_length("BeforeState") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T45_FinalWork" CHECK (octet_length("FinalWork") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T45_OperationId" CHECK ("OperationId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T45_OriginalCommand" CHECK (octet_length("OriginalCommand") BETWEEN 1 AND 1048576),
    CONSTRAINT "CK_T45_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T45_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T45_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T45_1" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "OperationId") REFERENCES tc_finance."FinancialOperationReceipts" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT,
    CONSTRAINT "FK_T45_2" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId", "OperationId") REFERENCES tc_finance."OperationSeals" ("UserId", "AccountId", "VenueAccountId", "OperationId") ON DELETE RESTRICT
);

CREATE TABLE tc_finance."ServiceAccountBindings" (
    "DatabaseLogin" name NOT NULL,
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "VenueAccountId" uuid NOT NULL,
    "DeploymentId" uuid NOT NULL,
    "Enabled" boolean NOT NULL,
    "PrincipalId" uuid NOT NULL,
    "WriterId" uuid NOT NULL,
    CONSTRAINT "PK_T43" PRIMARY KEY ("DatabaseLogin", "UserId", "AccountId", "VenueAccountId"),
    CONSTRAINT "AK_T43_0" UNIQUE ("PrincipalId", "UserId", "AccountId", "VenueAccountId"),
    CONSTRAINT "CK_T43_AccountId" CHECK ("AccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T43_DatabaseLogin" CHECK (octet_length(convert_to("DatabaseLogin"::text,'UTF8')) BETWEEN 1 AND 63),
    CONSTRAINT "CK_T43_DeploymentId" CHECK ("DeploymentId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T43_PrincipalId" CHECK ("PrincipalId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T43_UserId" CHECK ("UserId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T43_VenueAccountId" CHECK ("VenueAccountId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "CK_T43_WriterId" CHECK ("WriterId"<>'00000000-0000-0000-0000-000000000000'::uuid),
    CONSTRAINT "FK_T43_0" FOREIGN KEY ("UserId", "AccountId", "VenueAccountId") REFERENCES tc_finance."OwnedVenueBindings" ("UserId", "AccountId", "VenueAccountId") ON DELETE RESTRICT
);

CREATE INDEX "IX_EntryLifecycleHeads_UserId_AccountId_VenueAccountId_Reserva~" ON tc_finance."EntryLifecycleHeads" ("UserId", "AccountId", "VenueAccountId", "ReservationId", "DependencyVersion");

CREATE INDEX "IX_ServiceAccountBindings_UserId_AccountId_VenueAccountId" ON tc_finance."ServiceAccountBindings" ("UserId", "AccountId", "VenueAccountId");

ALTER TABLE tc_finance."RetainOperationEvidence" ALTER CONSTRAINT "FK_T45_1" DEFERRABLE INITIALLY DEFERRED;
ALTER TABLE tc_finance."RetainOperationEvidence" ALTER CONSTRAINT "FK_T45_2" DEFERRABLE INITIALLY DEFERRED;
CREATE TRIGGER immutable_RetainOperationEvidence BEFORE UPDATE OR DELETE OR TRUNCATE
  ON tc_finance."RetainOperationEvidence" FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();
CREATE TRIGGER sealed_retention_evidence BEFORE INSERT ON tc_finance."RetainOperationEvidence"
  FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();
CREATE CONSTRAINT TRIGGER original_transaction_retention_evidence AFTER INSERT ON tc_finance."RetainOperationEvidence"
  DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
CREATE FUNCTION tc_finance.validate_retention_evidence() RETURNS trigger
LANGUAGE plpgsql SET search_path=pg_catalog,pg_temp AS $$
BEGIN
  IF NEW."Namespace"<>pg_catalog.convert_to('g02.retain-protection.v1','UTF8') THEN RETURN NULL; END IF;
  IF NEW."Action"<>2 OR NEW."EffectCount"<>1
    OR (SELECT count(*) FROM tc_finance."RetainOperationEvidence" e WHERE e."UserId"=NEW."UserId"
      AND e."AccountId"=NEW."AccountId" AND e."VenueAccountId"=NEW."VenueAccountId" AND e."OperationId"=NEW."OperationId")<>1
    OR (SELECT count(*) FROM tc_finance."DependencyObservations" d WHERE d."UserId"=NEW."UserId"
      AND d."AccountId"=NEW."AccountId" AND d."VenueAccountId"=NEW."VenueAccountId" AND d."OperationId"=NEW."OperationId")<>1
    OR EXISTS (SELECT 1 FROM tc_finance."ReservationEvents" e
      JOIN tc_finance."ReservationEventAmounts" a ON a."UserId"=e."UserId" AND a."AccountId"=e."AccountId"
        AND a."VenueAccountId"=e."VenueAccountId" AND a."ReservationId"=e."ReservationId" AND a."EventVersion"=e."EventVersion"
      WHERE e."UserId"=NEW."UserId" AND e."AccountId"=NEW."AccountId" AND e."VenueAccountId"=NEW."VenueAccountId"
        AND e."OperationId"=NEW."OperationId" AND (e."Grammar"<>pg_catalog.convert_to('retention-zero-v1','UTF8')
          OR a."GrantedDelta"<>0 OR a."RemainingDelta"<>0 OR a."ConsumedDelta"<>0 OR a."ReleasedDelta"<>0))
    OR EXISTS (SELECT 1 FROM tc_finance."AttributionRecords" a WHERE a."UserId"=NEW."UserId"
      AND a."AccountId"=NEW."AccountId" AND a."VenueAccountId"=NEW."VenueAccountId" AND a."OperationId"=NEW."OperationId")
    OR EXISTS (SELECT 1 FROM tc_finance."OperationSourceUses" s WHERE s."UserId"=NEW."UserId"
      AND s."AccountId"=NEW."AccountId" AND s."VenueAccountId"=NEW."VenueAccountId" AND s."OperationId"=NEW."OperationId") THEN
    RAISE EXCEPTION USING ERRCODE='23514',MESSAGE='incomplete or nonzero retention observation template';
  END IF;
  RETURN NULL;
END $$;
REVOKE ALL ON FUNCTION tc_finance.validate_retention_evidence() FROM PUBLIC;
CREATE CONSTRAINT TRIGGER finalize_retention_evidence AFTER INSERT ON tc_finance."FinancialOperationReceipts"
  DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_retention_evidence();

INSERT INTO tc_finance."__G02MigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261204015950_G02RetentionCompanions', '10.0.15');

COMMIT;

