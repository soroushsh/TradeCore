namespace TradeCore.Infrastructure.Persistence.G02;

// Frozen SQL for g02-dev-1. Future catalog revisions must not alter this migration.
internal static class G02FoundationSql
{
    internal const string Functions = """
CREATE FUNCTION tc_finance.exact_integer(v numeric) RETURNS boolean
LANGUAGE sql IMMUTABLE STRICT PARALLEL SAFE SET search_path=pg_catalog,pg_temp AS $$
SELECT CASE WHEN v::text IN ('NaN','Infinity','-Infinity') THEN false
  ELSE v=pg_catalog.trunc(v) AND pg_catalog.abs(v)<pg_catalog.power(2::numeric,65536) END $$;
REVOKE ALL ON FUNCTION tc_finance.exact_integer(numeric) FROM PUBLIC;
CREATE FUNCTION tc_finance.reject_history_change() RETURNS trigger
LANGUAGE plpgsql SET search_path=pg_catalog,pg_temp AS $$
BEGIN RAISE EXCEPTION USING ERRCODE='23514', MESSAGE='immutable financial history'; END $$;
REVOKE ALL ON FUNCTION tc_finance.reject_history_change() FROM PUBLIC;
""";
    internal const string Finalize = """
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
""";
}
