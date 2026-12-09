namespace TradeCore.Infrastructure.Persistence.G02;

// A negative-only safety boundary. No caller assertion can certify P, restore T,
// create O, mint a permit or mutate financial evidence. Hosts establish P using
// the unchanged complete canonical verifier in their same SERIALIZABLE tx.
internal static class G02RetentionOriginalProofSql
{
    internal const string Signature="tc_finance.retention_original_unestablished_v2(uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid)";
    internal const string Definition="""
        CREATE FUNCTION tc_finance.retention_original_unestablished_v2(u uuid,a uuid,v uuid,operation uuid,
          envelope bytea,command bytea,original_start bytea,attempt uuid) RETURNS jsonb
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE authority jsonb; c tc_finance."OperationControls"%ROWTYPE;
        BEGIN
          IF session_user='tradecore_financial_test_operator' THEN
            authority:=tc_finance.retention_admin_application_authority_v1(u,a,v);
          ELSIF session_user='tradecore_financial_test_service' THEN
            authority:=tc_finance.retention_attempt_authority_v1(u,a,v);
          ELSE RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='authenticated owned safety boundary required';
          END IF;
          SELECT * INTO c FROM tc_finance."OperationControls" h WHERE h."UserId"=u AND h."AccountId"=a
            AND h."VenueAccountId"=v AND h."OperationId"=operation FOR UPDATE;
          IF NOT FOUND OR c."Status" NOT IN (2,4) OR c."ChargedAttempts"<>1
            OR c."Namespace"<>convert_to('g02.retain-protection.v1','UTF8')
            OR c."OriginalKey"<>convert_to(replace(operation::text,'-',''),'UTF8')
            OR c."PolicyRevision"<>convert_to('g02.local.single-attempt.no-retry.v1','UTF8')
            OR c."CanonicalBytes" IS DISTINCT FROM envelope OR command IS NULL
            OR NOT EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
              AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."AttemptNumber"=1 AND f."FactOrdinal"=0
              AND f."Kind"=1 AND f."Evidence"=original_start AND f."AttemptToken"=attempt)
            OR NOT EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
              AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."AttemptNumber"=1 AND f."FactOrdinal"=10 AND f."Kind"=8)
            OR NOT EXISTS(SELECT 1 FROM tc_finance."AccountAuthorityHeads" h WHERE h."UserId"=u AND h."AccountId"=a
              AND h."VenueAccountId"=v AND h."Held") THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='exact applied original and held account required';
          END IF;
          IF (authority->>'authorizationExpiresUtc')::timestamptz<=clock_timestamp() THEN
            RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='current safety authority expired during lock wait';
          END IF;
          PERFORM tc_finance.retention_admin_invalidate_v1(u,a,v,operation,original_start,attempt);
          RETURN tc_finance.retention_admin_history_body_v1(u,a,v,operation);
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_original_unestablished_v2(uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid) FROM PUBLIC;
        """;
}
