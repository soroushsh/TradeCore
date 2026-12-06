namespace TradeCore.Infrastructure.Persistence.G02;

internal static class G02RetentionCompanionSql
{
    internal const string Install = """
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
        """;
}
