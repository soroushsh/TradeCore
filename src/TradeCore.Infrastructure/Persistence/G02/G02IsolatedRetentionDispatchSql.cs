namespace TradeCore.Infrastructure.Persistence.G02;

internal static class G02IsolatedRetentionDispatchSql
{
    internal const string Definition = """
        CREATE FUNCTION tc_finance.retention_require_original_dispatch_v1(u uuid,a uuid,v uuid,operation uuid,
          envelope bytea,original_start bytea,attempt uuid) RETURNS boolean
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE authority jsonb; c tc_finance."OperationControls"%ROWTYPE;
        BEGIN
          authority:=tc_finance.retention_attempt_authority_v1(u,a,v);
          SELECT * INTO c FROM tc_finance."OperationControls" h WHERE h."UserId"=u AND h."AccountId"=a
            AND h."VenueAccountId"=v AND h."OperationId"=operation FOR UPDATE;
          IF NOT FOUND OR c."Status"<>1 OR c."ChargedAttempts"<>1
            OR c."Namespace"<>convert_to('g02.retain-protection.v1','UTF8')
            OR c."PolicyRevision"<>convert_to('g02.local.single-attempt.no-retry.v1','UTF8')
            OR c."OriginalKey"<>convert_to(replace(operation::text,'-',''),'UTF8')
            OR c."CanonicalBytes" IS DISTINCT FROM envelope OR original_start IS NULL OR attempt IS NULL
            OR NOT EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
              AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."AttemptNumber"=1 AND f."FactOrdinal"=0
              AND f."Kind"=1 AND f."Evidence"=original_start AND f."AttemptToken"=attempt)
            OR EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
              AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."FactOrdinal"<>0)
            OR EXISTS(SELECT 1 FROM tc_finance."AccountAuthorityHeads" h WHERE h."UserId"=u AND h."AccountId"=a AND h."VenueAccountId"=v AND h."Held")
            OR EXISTS(SELECT 1 FROM tc_finance."FinancialOperationReceipts" r WHERE r."UserId"=u AND r."AccountId"=a AND r."VenueAccountId"=v
              AND (r."OperationId"=operation OR (r."Namespace"=c."Namespace" AND r."OriginalKey"=c."OriginalKey")))
            OR EXISTS(SELECT 1 FROM tc_finance."OperationSeals" s WHERE s."UserId"=u AND s."AccountId"=a AND s."VenueAccountId"=v AND s."OperationId"=operation)
            OR EXISTS(SELECT 1 FROM tc_finance."RetainOperationEvidence" e WHERE e."UserId"=u AND e."AccountId"=a AND e."VenueAccountId"=v AND e."OperationId"=operation) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='sole original dispatch requires charged-only history without prior finance';
          END IF;
          IF (authority->>'authorizationExpiresUtc')::timestamptz<=clock_timestamp() THEN
            RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='dispatch permission expired during lock wait';
          END IF;
          RETURN true;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_require_original_dispatch_v1(uuid,uuid,uuid,uuid,bytea,bytea,uuid) FROM PUBLIC;
        """;
}
