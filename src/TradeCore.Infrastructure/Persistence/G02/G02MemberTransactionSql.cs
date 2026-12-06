namespace TradeCore.Infrastructure.Persistence.G02;

// Forward-only remediation for G02-DB-IR-01. Deferred validation is required even
// when BEFORE INSERT saw no visible seal; absence cannot prove membership authority.
internal static class G02MemberTransactionSql
{
    internal const string Install = """
        CREATE FUNCTION tc_finance.validate_member_transaction() RETURNS trigger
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
          IF operation_id IS NULL THEN
            IF TG_TABLE_NAME='SecurityAuditEvents' THEN RETURN NULL; END IF;
            RAISE EXCEPTION USING ERRCODE='23514',MESSAGE='sealed member has no original operation';
          END IF;
          SELECT s."CreatingTransaction" INTO original_transaction FROM tc_finance."OperationSeals" s
            WHERE s."UserId"=NEW."UserId" AND s."AccountId"=NEW."AccountId" AND s."VenueAccountId"=NEW."VenueAccountId"
              AND s."OperationId"=operation_id;
          IF NOT FOUND OR original_transaction<>pg_catalog.pg_current_xact_id()::text::bigint THEN
            RAISE EXCEPTION USING ERRCODE='23514',MESSAGE='sealed member must commit in its original creating transaction';
          END IF;
          RETURN NULL;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.validate_member_transaction() FROM PUBLIC;
        CREATE CONSTRAINT TRIGGER original_transaction_receipt AFTER INSERT ON tc_finance."FinancialOperationReceipts" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        CREATE CONSTRAINT TRIGGER original_transaction_seal AFTER INSERT ON tc_finance."OperationSeals" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        CREATE CONSTRAINT TRIGGER original_transaction_effect AFTER INSERT ON tc_finance."OperationEffects" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        CREATE CONSTRAINT TRIGGER original_transaction_event AFTER INSERT ON tc_finance."ReservationEvents" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        CREATE CONSTRAINT TRIGGER original_transaction_amount AFTER INSERT ON tc_finance."ReservationEventAmounts" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        CREATE CONSTRAINT TRIGGER original_transaction_outbox AFTER INSERT ON tc_finance."FinancialOutbox" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        CREATE CONSTRAINT TRIGGER original_transaction_audit AFTER INSERT ON tc_finance."SecurityAuditEvents" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        CREATE CONSTRAINT TRIGGER original_transaction_snapshot AFTER INSERT ON tc_finance."DependencySnapshots" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        CREATE CONSTRAINT TRIGGER original_transaction_dependency_member AFTER INSERT ON tc_finance."DependencyMembers" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        CREATE CONSTRAINT TRIGGER original_transaction_dependency_edge AFTER INSERT ON tc_finance."DependencyEdges" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        CREATE CONSTRAINT TRIGGER original_transaction_dependency_bucket AFTER INSERT ON tc_finance."DependencyBuckets" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        CREATE CONSTRAINT TRIGGER original_transaction_observation AFTER INSERT ON tc_finance."DependencyObservations" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        CREATE CONSTRAINT TRIGGER original_transaction_attribution AFTER INSERT ON tc_finance."AttributionRecords" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        CREATE CONSTRAINT TRIGGER original_transaction_source AFTER INSERT ON tc_finance."OperationSourceUses" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.validate_member_transaction();
        """;
}
