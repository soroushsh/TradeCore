namespace TradeCore.Infrastructure.Persistence.G02;

internal static class G02RetentionAdminObserverSql
{
    internal const string Anchors = """
        CREATE FUNCTION tc_finance.retention_admin_anchor_matches_v1(u uuid,a uuid,v uuid,operation uuid,
          envelope bytea,command bytea,proof bytea) RETURNS boolean
        LANGUAGE sql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
          SELECT EXISTS(SELECT 1 FROM tc_finance."FinancialOperationReceipts" r
            JOIN tc_finance."OperationSeals" s USING("UserId","AccountId","VenueAccountId","OperationId")
            JOIN tc_finance."RetainOperationEvidence" e USING("UserId","AccountId","VenueAccountId","OperationId")
            JOIN tc_finance."OperationControls" c USING("UserId","AccountId","VenueAccountId","OperationId")
            WHERE r."UserId"=u AND r."AccountId"=a AND r."VenueAccountId"=v AND r."OperationId"=operation
              AND r."CanonicalBytes"=envelope AND r."Namespace"=c."Namespace" AND r."OriginalKey"=c."OriginalKey"
              AND e."OriginalCommand"=command AND r."ResultBytes"=substring(proof FROM 151)
              AND s."Digest"=sha256(s."CanonicalWriteSet") AND s."CreatingTransaction"<>pg_current_xact_id()::text::bigint)
            AND NOT EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
              AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."FactOrdinal" BETWEEN 1 AND 8
              AND (f."Kind"=4 OR (f."Kind"=3 AND substring(f."Evidence" FROM 151) IS DISTINCT FROM substring(proof FROM 151))))
        $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_admin_anchor_matches_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea) FROM PUBLIC;
        """;

    internal const string Observer = """
        CREATE FUNCTION tc_finance.observe_retention_admin_aware_v1(u uuid,a uuid,v uuid,operation uuid,
          envelope bytea,original_start bytea,command bytea,observation bytea) RETURNS jsonb
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE authority jsonb; c tc_finance."OperationControls"%ROWTYPE; original tc_finance."OperationAttemptFacts"%ROWTYPE;
          old_o tc_finance."OperationAttemptFacts"%ROWTYPE; old_fact tc_finance."OperationAttemptFacts"%ROWTYPE;
          prior bytea; before_history jsonb; matches boolean; valid boolean; observation_id bytea; kind bigint; observed bigint; reason bigint;
          request text; stored record;
        BEGIN
          authority:=tc_finance.retention_attempt_authority_v1(u,a,v);
          SELECT * INTO c FROM tc_finance."OperationControls" h WHERE h."UserId"=u AND h."AccountId"=a
            AND h."VenueAccountId"=v AND h."OperationId"=operation FOR UPDATE;
          IF NOT FOUND OR c."Namespace"<>convert_to('g02.retain-protection.v1','UTF8') OR c."ChargedAttempts"<>1
            OR c."PolicyRevision"<>convert_to('g02.local.single-attempt.no-retry.v1','UTF8')
            OR c."CanonicalBytes" IS DISTINCT FROM envelope OR command IS NULL THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='exact original observation scope required';
          END IF;
          SELECT * INTO original FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
            AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."FactOrdinal"=0 AND f."AttemptNumber"=1 AND f."Kind"=1;
          IF NOT FOUND OR original."Evidence" IS DISTINCT FROM original_start THEN
            RAISE EXCEPTION USING ERRCODE='TC002',MESSAGE='exact original observation start required';
          END IF;
          IF (authority->>'authorizationExpiresUtc')::timestamptz<=clock_timestamp() THEN
            RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='observation authority expired during lock wait';
          END IF;
          before_history:=tc_finance.retention_admin_history_body_v1(u,a,v,operation);
          SELECT * INTO old_o FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
            AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."FactOrdinal"=10;
          IF NOT FOUND THEN
            IF observation IS NULL THEN request:='BeforeDecisionProbe';
            ELSE
              SELECT * INTO stored FROM tc_finance.observe_retention_attempt_v1(u,a,v,operation,original_start,command,observation);
              request:='BeforeDecision';
            END IF;
            matches:=false;
          ELSE
            prior:=tc_finance.retention_admin_audit_proof_v1(u,a,v,operation,original."AttemptToken",original_start,old_o."Evidence");
            matches:=tc_finance.retention_admin_anchor_matches_v1(u,a,v,operation,envelope,command,prior);
            IF NOT matches THEN
              PERFORM tc_finance.retention_admin_invalidate_v1(u,a,v,operation,original_start,original."AttemptToken");
            END IF;
            -- Malformed/unowned bytes never become proof. Current independently
            -- detected server contradiction has already taken its safety path.
            valid:=observation IS NOT NULL AND octet_length(observation) BETWEEN 150 AND 65536;
            IF valid THEN
              valid:=substring(observation FROM 1 FOR 6)=decode('54414f423100','hex')
                AND substring(observation FROM 7 FOR 80)=uuid_send(u)||uuid_send(a)||uuid_send(v)||uuid_send(operation)||uuid_send(original."AttemptToken")
                AND substring(observation FROM 87 FOR 16)<>decode(repeat('00',16),'hex')
                AND substring(observation FROM 115 FOR 32)=sha256(original_start);
            END IF;
            IF valid THEN
              kind:=tc_finance.attempt_u32_v1(observation,102);observed:=tc_finance.attempt_u32_v1(observation,106);reason:=tc_finance.attempt_u32_v1(observation,110);
              valid:=tc_finance.attempt_u32_v1(observation,146)=octet_length(observation)-150 AND
                ((kind=3 AND observed=0 AND reason=0 AND octet_length(observation)>150)
                 OR (kind=4 AND observed=1 AND reason=0 AND octet_length(observation)=150)
                 OR (kind=5 AND observed=2 AND reason BETWEEN 1 AND 6 AND octet_length(observation)=150));
            END IF;
            IF NOT valid THEN request:='MalformedObservation';
            ELSE
              observation_id:=substring(observation FROM 87 FOR 16);
              SELECT * INTO old_fact FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
                AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."FactOrdinal" BETWEEN 1 AND 10
                AND substring(f."Evidence" FROM CASE WHEN f."FactOrdinal"=9 THEN 39 ELSE 87 END FOR 16)=observation_id;
              IF FOUND THEN
                request:=CASE WHEN old_fact."Evidence"=observation THEN 'OldObservation' ELSE 'ObservationConflict' END;
              ELSIF kind=3 AND substring(observation FROM 151)=substring(prior FROM 151) THEN
                request:='NotStoredAfterDecision';
              ELSE
                request:='NewInvalidatingObservation';
                PERFORM tc_finance.retention_admin_invalidate_v1(u,a,v,operation,original_start,original."AttemptToken");
              END IF;
            END IF;
          END IF;
          RETURN jsonb_build_object('request',request,'authority',authority,'before',before_history,'anchorsMatching',matches,
            'history',tc_finance.retention_admin_history_body_v1(u,a,v,operation),'originalDeadline',c."DeadlineUtc",
            'originalStarted',c."StartedUtc",'originalCodec',c."CodecWork",'attempt',original."AttemptToken");
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.observe_retention_admin_aware_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,bytea) FROM PUBLIC;
        """;

    internal const string Dispatch = """
        CREATE FUNCTION tc_finance.retention_financial_dispatch_guard_v1() RETURNS trigger
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE c tc_finance."OperationControls"%ROWTYPE;
        BEGIN
          IF NEW."Namespace"<>convert_to('g02.retain-protection.v1','UTF8') THEN RETURN NEW; END IF;
          SELECT * INTO c FROM tc_finance."OperationControls" h WHERE h."UserId"=NEW."UserId" AND h."AccountId"=NEW."AccountId"
            AND h."VenueAccountId"=NEW."VenueAccountId" AND h."OperationId"=NEW."OperationId" FOR UPDATE;
          IF NOT FOUND OR c."Status"<>1 OR c."ChargedAttempts"<>1 OR c."CanonicalBytes" IS DISTINCT FROM NEW."CanonicalBytes"
            OR c."Namespace" IS DISTINCT FROM NEW."Namespace" OR c."OriginalKey" IS DISTINCT FROM NEW."OriginalKey"
            OR EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=NEW."UserId" AND f."AccountId"=NEW."AccountId"
              AND f."VenueAccountId"=NEW."VenueAccountId" AND f."OperationId"=NEW."OperationId" AND f."FactOrdinal"=10) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='only the sole charged original may dispatch finance';
          END IF;
          RETURN NEW;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_financial_dispatch_guard_v1() FROM PUBLIC;
        CREATE TRIGGER retention_financial_dispatch_v1 BEFORE INSERT ON tc_finance."FinancialOperationReceipts"
          FOR EACH ROW EXECUTE FUNCTION tc_finance.retention_financial_dispatch_guard_v1();
        """;
    internal static string Definitions=>string.Join("\n",Anchors,Observer,Dispatch);
}
