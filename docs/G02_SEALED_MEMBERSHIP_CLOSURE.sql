-- Owner-authorized bounded local/synthetic G02 sealed-membership closure. Caller transaction.
DO $guard$ BEGIN
 IF current_database()<>'tradecore_paper_test' OR session_user<>'tradecore_paper_test_migrator'
    OR current_user<>'tradecore_paper_ledger_owner'
    OR (SELECT count(*) FROM tc_finance."__G02MigrationsHistory")<>1
    OR NOT EXISTS (SELECT 1 FROM tc_finance."__G02MigrationsHistory" WHERE "MigrationId"='20261203233133_G02FinancialFoundation')
    OR EXISTS (SELECT 1 FROM tc_finance."OperationSeals") THEN
  RAISE EXCEPTION 'G02 closure target or empty original seal history rejected';
 END IF;
END $guard$;
ALTER TABLE tc_finance."OperationSeals" ADD "CreatingTransaction" bigint NOT NULL DEFAULT (pg_catalog.pg_current_xact_id()::text::bigint);

ALTER TABLE tc_finance."UnitDefinitions" ADD CONSTRAINT "CK_T02_3" CHECK (pg_catalog.gcd("QuantumNumerator","QuantumDenominator")=1);

ALTER TABLE tc_finance."OperationSeals" ADD CONSTRAINT "CK_T21_2" CHECK ("CreatingTransaction">0);

ALTER TABLE tc_finance."FinancialOperationReceipts" ADD CONSTRAINT "CK_T19_3" CHECK (substring("CanonicalBytes" FROM 1 FOR 6)=decode('544357450001','hex'));

ALTER TABLE tc_finance."FinancialOperationReceipts" ADD CONSTRAINT "CK_T19_4" CHECK ("Digest"=pg_catalog.sha256(decode('5472616465436f72652e577269746572456e76656c6f70652e5348413235362e763100','hex')||"CanonicalBytes"));

CREATE FUNCTION tc_finance.stamp_seal_transaction() RETURNS trigger
LANGUAGE plpgsql SET search_path=pg_catalog,pg_temp AS $$
BEGIN NEW."CreatingTransaction":=pg_catalog.pg_current_xact_id()::text::bigint; RETURN NEW; END $$;
REVOKE ALL ON FUNCTION tc_finance.stamp_seal_transaction() FROM PUBLIC;
CREATE TRIGGER stamp_seal BEFORE INSERT ON tc_finance."OperationSeals"
FOR EACH ROW EXECUTE FUNCTION tc_finance.stamp_seal_transaction();

CREATE FUNCTION tc_finance.reject_late_member() RETURNS trigger
LANGUAGE plpgsql SET search_path=pg_catalog,pg_temp AS $$
DECLARE operation_id uuid; original_transaction bigint;
BEGIN
  IF TG_TABLE_NAME='ReservationEventAmounts' THEN
    SELECT e."OperationId" INTO operation_id FROM tc_finance."ReservationEvents" e
      WHERE e."UserId"=NEW."UserId" AND e."AccountId"=NEW."AccountId" AND e."VenueAccountId"=NEW."VenueAccountId"
        AND e."ReservationId"=NEW."ReservationId" AND e."EventVersion"=NEW."EventVersion";
  ELSIF TG_TABLE_NAME IN ('DependencyMembers','DependencyEdges','DependencyBuckets') THEN
    SELECT s."OperationId" INTO operation_id FROM tc_finance."DependencySnapshots" s
      WHERE s."UserId"=NEW."UserId" AND s."AccountId"=NEW."AccountId" AND s."VenueAccountId"=NEW."VenueAccountId"
        AND s."ReservationId"=NEW."ReservationId" AND s."DependencyVersion"=NEW."DependencyVersion";
  ELSE operation_id:=NEW."OperationId";
  END IF;
  IF operation_id IS NULL THEN RETURN NEW; END IF;
  SELECT s."CreatingTransaction" INTO original_transaction FROM tc_finance."OperationSeals" s
    WHERE s."UserId"=NEW."UserId" AND s."AccountId"=NEW."AccountId" AND s."VenueAccountId"=NEW."VenueAccountId"
      AND s."OperationId"=operation_id;
  IF FOUND AND original_transaction<>pg_catalog.pg_current_xact_id()::text::bigint THEN
    RAISE EXCEPTION USING ERRCODE='23514',MESSAGE='cannot append after original sealed transaction';
  END IF;
  RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION tc_finance.reject_late_member() FROM PUBLIC;

CREATE OR REPLACE FUNCTION tc_finance.validate_operation() RETURNS trigger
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
    OR (SELECT count(*) FROM tc_finance."ReservationEvents" e WHERE e."UserId"=r."UserId"
      AND e."AccountId"=r."AccountId" AND e."VenueAccountId"=r."VenueAccountId" AND e."OperationId"=r."OperationId")<>effect_count
    OR EXISTS (SELECT 1 FROM tc_finance."OperationEffects" f
      LEFT JOIN tc_finance."ReservationEvents" e ON e."UserId"=f."UserId" AND e."AccountId"=f."AccountId"
        AND e."VenueAccountId"=f."VenueAccountId" AND e."ReservationId"=f."ReservationId" AND e."EventVersion"=f."EventVersion"
        AND e."OperationId"=f."OperationId" AND e."EffectOrdinal"=f."EffectOrdinal"
        AND e."PreviousHead"=f."BeforeHead" AND e."Head"=f."AfterHead"
      WHERE f."UserId"=r."UserId" AND f."AccountId"=r."AccountId" AND f."VenueAccountId"=r."VenueAccountId"
        AND f."OperationId"=r."OperationId" AND (e."EventId" IS NULL OR
          (SELECT count(*) FROM tc_finance."ReservationEventAmounts" a WHERE a."UserId"=e."UserId"
            AND a."AccountId"=e."AccountId" AND a."VenueAccountId"=e."VenueAccountId"
            AND a."ReservationId"=e."ReservationId" AND a."EventVersion"=e."EventVersion")<>4))
    OR NOT EXISTS (SELECT 1 FROM tc_finance."OperationSeals" s WHERE s."UserId"=r."UserId"
      AND s."AccountId"=r."AccountId" AND s."VenueAccountId"=r."VenueAccountId" AND s."OperationId"=r."OperationId"
      AND s."EffectCount"=effect_count AND s."Digest"=pg_catalog.sha256(s."CanonicalWriteSet"))
    OR (SELECT count(*) FROM tc_finance."SecurityAuditEvents" a WHERE a."UserId"=r."UserId"
      AND a."AccountId"=r."AccountId" AND a."VenueAccountId"=r."VenueAccountId" AND a."OperationId"=r."OperationId" AND a."Kind"=1)<>1
    OR (SELECT count(*) FROM tc_finance."FinancialOutbox" o WHERE o."UserId"=r."UserId"
      AND o."AccountId"=r."AccountId" AND o."VenueAccountId"=r."VenueAccountId" AND o."OperationId"=r."OperationId")<>1 THEN
      RAISE EXCEPTION USING ERRCODE='23514',MESSAGE='incomplete or orphaned financial write set';
  END IF;
  RETURN NULL;
END $$;
CREATE CONSTRAINT TRIGGER finalize_ReservationEvents AFTER INSERT ON tc_finance."ReservationEvents"
DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_operation();

CREATE TRIGGER sealed_receipt BEFORE INSERT ON tc_finance."FinancialOperationReceipts" FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();
CREATE TRIGGER sealed_effect BEFORE INSERT ON tc_finance."OperationEffects" FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();
CREATE TRIGGER sealed_event BEFORE INSERT ON tc_finance."ReservationEvents" FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();
CREATE TRIGGER sealed_amount BEFORE INSERT ON tc_finance."ReservationEventAmounts" FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();
CREATE TRIGGER sealed_outbox BEFORE INSERT ON tc_finance."FinancialOutbox" FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();
CREATE TRIGGER sealed_audit BEFORE INSERT ON tc_finance."SecurityAuditEvents" FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();
CREATE TRIGGER sealed_snapshot BEFORE INSERT ON tc_finance."DependencySnapshots" FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();
CREATE TRIGGER sealed_dependency_member BEFORE INSERT ON tc_finance."DependencyMembers" FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();
CREATE TRIGGER sealed_dependency_edge BEFORE INSERT ON tc_finance."DependencyEdges" FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();
CREATE TRIGGER sealed_dependency_bucket BEFORE INSERT ON tc_finance."DependencyBuckets" FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();
CREATE TRIGGER sealed_observation BEFORE INSERT ON tc_finance."DependencyObservations" FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();
CREATE TRIGGER sealed_attribution BEFORE INSERT ON tc_finance."AttributionRecords" FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();
CREATE TRIGGER sealed_source_use BEFORE INSERT ON tc_finance."OperationSourceUses" FOR EACH ROW EXECUTE FUNCTION tc_finance.reject_late_member();

INSERT INTO tc_finance."__G02MigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261203235806_G02SealedMembershipClosure', '10.0.15');

