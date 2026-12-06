namespace TradeCore.Infrastructure.Persistence.G02;

// Prospective rollback-only component. Trusted service is the accepted boundary;
// a serialized TAOB1 record is data, never a host execution/observation capability.
internal static class G02RetentionOutcomeSql
{
    internal const string Install="""
        CREATE FUNCTION tc_finance.attempt_u32_v1(b bytea,p integer) RETURNS bigint
        LANGUAGE sql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
          SELECT get_byte(b,p)::bigint+get_byte(b,p+1)::bigint*256+get_byte(b,p+2)::bigint*65536+get_byte(b,p+3)::bigint*16777216
        $$;
        REVOKE ALL ON FUNCTION tc_finance.attempt_u32_v1(bytea,integer) FROM PUBLIC;

        CREATE FUNCTION tc_finance.observe_retention_attempt_v1(u uuid,a uuid,v uuid,operation uuid,
          original_start bytea,original_command bytea,observation bytea)
          RETURNS TABLE(operation_status integer,fact_ordinal integer,stored_evidence bytea,safety_stop boolean,
            principal uuid,deployment uuid,writer uuid,original_deadline timestamptz,original_started timestamptz,original_codec bigint,original_attempt uuid)
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE authority jsonb; control tc_finance."OperationControls"%ROWTYPE;
          start_fact tc_finance."OperationAttemptFacts"%ROWTYPE; old_fact tc_finance."OperationAttemptFacts"%ROWTYPE;
          receipt tc_finance."FinancialOperationReceipts"%ROWTYPE; seal tc_finance."OperationSeals"%ROWTYPE;
          retained tc_finance."RetainOperationEvidence"%ROWTYPE; observation_id bytea; kind integer; observed integer; reason integer;
          next_status integer; ordinal integer; fact_kind integer; fact_bytes bytea; exhausted boolean:=false; present boolean;
          terminal_contradiction boolean:=false;
        BEGIN
          authority:=tc_finance.retention_attempt_authority_v1(u,a,v);
          SELECT * INTO control FROM tc_finance."OperationControls" c
            WHERE c."UserId"=u AND c."AccountId"=a AND c."VenueAccountId"=v AND c."OperationId"=operation FOR UPDATE;
          IF NOT FOUND OR control."Namespace"<>convert_to('g02.retain-protection.v1','UTF8')
            OR control."PolicyRevision"<>convert_to('g02.local.single-attempt.no-retry.v1','UTF8') OR control."ChargedAttempts"<>1 THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='original retention control absent or inconsistent';
          END IF;
          IF (authority->>'authorizationExpiresUtc')::timestamptz<=clock_timestamp() THEN
            RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='attempt permission expired during outcome lock acquisition';
          END IF;
          SELECT * INTO start_fact FROM tc_finance."OperationAttemptFacts" f
            WHERE f."UserId"=u AND f."AccountId"=a AND f."VenueAccountId"=v AND f."OperationId"=operation
              AND f."AttemptNumber"=1 AND f."FactOrdinal"=0 AND f."Kind"=1;
          IF NOT FOUND OR original_start IS DISTINCT FROM start_fact."Evidence" OR original_command IS NULL
            OR octet_length(original_command) NOT BETWEEN 200 AND 65536 THEN
            RAISE EXCEPTION USING ERRCODE='TC002',MESSAGE='original attempt evidence conflicts';
          END IF;
          IF observation IS NULL OR octet_length(observation) NOT BETWEEN 150 AND 65536
            OR substring(observation FROM 1 FOR 6)<>decode('54414f423100','hex') THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='bounded outcome record required';
          END IF;
          observation_id:=substring(observation FROM 87 FOR 16);
          kind:=tc_finance.attempt_u32_v1(observation,102)::integer;
          observed:=tc_finance.attempt_u32_v1(observation,106)::integer;
          reason:=tc_finance.attempt_u32_v1(observation,110)::integer;
          IF encode(substring(observation FROM 7 FOR 16),'hex')::uuid<>u
            OR encode(substring(observation FROM 23 FOR 16),'hex')::uuid<>a
            OR encode(substring(observation FROM 39 FOR 16),'hex')::uuid<>v
            OR encode(substring(observation FROM 55 FOR 16),'hex')::uuid<>operation
            OR encode(substring(observation FROM 71 FOR 16),'hex')::uuid<>start_fact."AttemptToken"
            OR observation_id=decode(repeat('00',16),'hex')
            OR substring(observation FROM 115 FOR 32)<>sha256(original_start)
            OR tc_finance.attempt_u32_v1(observation,146)<>octet_length(observation)-150
            OR NOT ((kind=3 AND observed=0 AND reason=0 AND octet_length(observation)>150)
              OR (kind=4 AND observed=1 AND reason=0 AND octet_length(observation)=150)
              OR (kind=5 AND observed=2 AND reason BETWEEN 1 AND 6 AND octet_length(observation)=150)) THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='owned original outcome rejected';
          END IF;
          SELECT * INTO receipt FROM tc_finance."FinancialOperationReceipts" r
            WHERE r."UserId"=u AND r."AccountId"=a AND r."VenueAccountId"=v AND r."OperationId"=operation;
          SELECT * INTO seal FROM tc_finance."OperationSeals" s
            WHERE s."UserId"=u AND s."AccountId"=a AND s."VenueAccountId"=v AND s."OperationId"=operation;
          SELECT * INTO retained FROM tc_finance."RetainOperationEvidence" e
            WHERE e."UserId"=u AND e."AccountId"=a AND e."VenueAccountId"=v AND e."OperationId"=operation;
          SELECT EXISTS(SELECT 1 FROM tc_finance."FinancialOperationReceipts" r
            WHERE r."UserId"=u AND r."AccountId"=a AND r."VenueAccountId"=v
              AND (r."OperationId"=operation OR (r."Namespace"=control."Namespace" AND r."OriginalKey"=control."OriginalKey")))
            OR seal."OperationId" IS NOT NULL OR retained."OperationId" IS NOT NULL INTO present;
          -- Even an exact duplicate must not assert a contradicted terminal state.
          -- Reserved safety slot 9 is shared by contradiction and exhaustion.
          IF (control."Status"=3 AND present) OR (control."Status"=2 AND
            (receipt."OperationId" IS NULL OR seal."OperationId" IS NULL OR retained."OperationId" IS NULL
             OR receipt."Namespace"<>control."Namespace" OR receipt."OriginalKey"<>control."OriginalKey"
             OR receipt."CanonicalBytes"<>control."CanonicalBytes" OR retained."OriginalCommand"<>original_command
             OR seal."Digest"<>sha256(seal."CanonicalWriteSet") OR seal."CreatingTransaction"=pg_current_xact_id()::text::bigint
             -- A terminal result is anchored to the immutable verified observation,
             -- not whichever receipt bytes happen to be visible on a later read.
             -- Recheck before the exact-observation duplicate branch can return.
             OR NOT EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f
               WHERE f."UserId"=u AND f."AccountId"=a AND f."VenueAccountId"=v AND f."OperationId"=operation
                 AND f."AttemptNumber"=1 AND f."FactOrdinal" BETWEEN 1 AND 8 AND f."Kind"=3
                 AND substring(f."Evidence" FROM 151)=receipt."ResultBytes")
             OR EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f
               WHERE f."UserId"=u AND f."AccountId"=a AND f."VenueAccountId"=v AND f."OperationId"=operation
                 AND f."AttemptNumber"=1 AND f."FactOrdinal" BETWEEN 1 AND 8 AND f."Kind"=3
                 AND substring(f."Evidence" FROM 151) IS DISTINCT FROM receipt."ResultBytes"))) THEN
            INSERT INTO tc_finance."OperationAttemptFacts"("UserId","AccountId","VenueAccountId","OperationId","AttemptNumber",
              "FactOrdinal","AttemptToken","Kind","Evidence","ObservedUtc")
            VALUES(u,a,v,operation,1,9,start_fact."AttemptToken",6,
              decode('5441434e3100','hex')||sha256(original_start)||observation_id||sha256(observation),clock_timestamp())
              ON CONFLICT ("UserId","AccountId","VenueAccountId","OperationId","AttemptNumber","FactOrdinal") DO NOTHING;
            UPDATE tc_finance."OperationControls" c SET "Status"=4
              WHERE c."UserId"=u AND c."AccountId"=a AND c."VenueAccountId"=v AND c."OperationId"=operation;
            UPDATE tc_finance."AccountAuthorityHeads" h
              SET "Cause"=CASE WHEN h."Held" THEN h."Cause" ELSE convert_to('attempt-unknown','UTF8') END,"Held"=true
              WHERE h."UserId"=u AND h."AccountId"=a AND h."VenueAccountId"=v;
            control."Status":=4;
            terminal_contradiction:=true;
          END IF;
          -- Stable observation identity is idempotent over exact canonical bytes.
          SELECT * INTO old_fact FROM tc_finance."OperationAttemptFacts" f
            WHERE f."UserId"=u AND f."AccountId"=a AND f."VenueAccountId"=v AND f."OperationId"=operation
              AND f."FactOrdinal" BETWEEN 1 AND 8 AND substring(f."Evidence" FROM 87 FOR 16)=observation_id;
          IF FOUND THEN
            IF old_fact."Evidence"<>observation THEN
              IF terminal_contradiction THEN
                -- Report safety, not acceptance of these conflicting request
                -- bytes. An exception here would roll back the independently
                -- detected contradiction's new audit/UNKNOWN/account hold.
                SELECT * INTO old_fact FROM tc_finance."OperationAttemptFacts" f
                  WHERE f."UserId"=u AND f."AccountId"=a AND f."VenueAccountId"=v AND f."OperationId"=operation
                    AND f."AttemptNumber"=1 AND f."FactOrdinal"=9;
                IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='original contradiction safety record absent'; END IF;
                RETURN QUERY SELECT 4,9,old_fact."Evidence",true,
                  (authority->>'principal')::uuid,(authority->>'deployment')::uuid,(authority->>'writer')::uuid,
                  control."DeadlineUtc",control."StartedUtc",control."CodecWork",start_fact."AttemptToken"; RETURN;
              END IF;
              RAISE EXCEPTION USING ERRCODE='TC002',MESSAGE='observation identity conflict';
            END IF;
            RETURN QUERY SELECT control."Status",old_fact."FactOrdinal",old_fact."Evidence",false,
              (authority->>'principal')::uuid,(authority->>'deployment')::uuid,(authority->>'writer')::uuid,control."DeadlineUtc",control."StartedUtc",control."CodecWork",start_fact."AttemptToken"; RETURN;
          END IF;
          SELECT * INTO old_fact FROM tc_finance."OperationAttemptFacts" f
            WHERE f."UserId"=u AND f."AccountId"=a AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."FactOrdinal"=9;
          IF FOUND THEN
            RETURN QUERY SELECT control."Status",9,old_fact."Evidence",true,
              (authority->>'principal')::uuid,(authority->>'deployment')::uuid,(authority->>'writer')::uuid,control."DeadlineUtc",control."StartedUtc",control."CodecWork",start_fact."AttemptToken"; RETURN;
          END IF;
          SELECT coalesce(max(f."FactOrdinal"),0)+1 INTO ordinal FROM tc_finance."OperationAttemptFacts" f
            WHERE f."UserId"=u AND f."AccountId"=a AND f."VenueAccountId"=v AND f."OperationId"=operation;
          next_status:=control."Status"; fact_kind:=kind; fact_bytes:=observation;
          IF ordinal>8 THEN
            -- Reserved safety slot: overflow commits UNKNOWN+hold, never throws
            -- after saturation and never permits unbounded append/retry growth.
            ordinal:=9; fact_kind:=7; exhausted:=true; next_status:=4;
            fact_bytes:=decode('544145583100','hex')||sha256(original_start)||observation_id||sha256(observation);
          ELSE
            -- Presence of ANY original financial evidence prevents Aborted.
            IF kind=3 THEN
              IF receipt."OperationId" IS NULL OR seal."OperationId" IS NULL OR retained."OperationId" IS NULL
                OR receipt."Namespace"<>control."Namespace" OR receipt."OriginalKey"<>control."OriginalKey"
                OR receipt."CanonicalBytes"<>control."CanonicalBytes" OR retained."OriginalCommand"<>original_command
                OR receipt."ResultBytes"<>substring(observation FROM 151)
                OR seal."Digest"<>sha256(seal."CanonicalWriteSet") OR seal."CreatingTransaction"=pg_current_xact_id()::text::bigint THEN
                next_status:=4;
              ELSIF next_status=1 THEN next_status:=2;
              ELSIF next_status=3 THEN next_status:=4; END IF;
            ELSIF kind=4 THEN
              IF present OR next_status=2 THEN next_status:=4;
              ELSIF next_status=1 THEN next_status:=3; END IF;
            ELSIF next_status=1 THEN next_status:=4; END IF;
          END IF;
          INSERT INTO tc_finance."OperationAttemptFacts"("UserId","AccountId","VenueAccountId","OperationId","AttemptNumber",
            "FactOrdinal","AttemptToken","Kind","Evidence","ObservedUtc")
          VALUES(u,a,v,operation,1,ordinal,start_fact."AttemptToken",fact_kind,fact_bytes,clock_timestamp());
          UPDATE tc_finance."OperationControls" c SET "Status"=next_status
            WHERE c."UserId"=u AND c."AccountId"=a AND c."VenueAccountId"=v AND c."OperationId"=operation;
          IF next_status=4 THEN
            UPDATE tc_finance."AccountAuthorityHeads" h
              SET "Cause"=CASE WHEN h."Held" THEN h."Cause" ELSE convert_to('attempt-unknown','UTF8') END,"Held"=true
              WHERE h."UserId"=u AND h."AccountId"=a AND h."VenueAccountId"=v;
          END IF;
          RETURN QUERY SELECT next_status,ordinal,fact_bytes,exhausted,
            (authority->>'principal')::uuid,(authority->>'deployment')::uuid,(authority->>'writer')::uuid,control."DeadlineUtc",control."StartedUtc",control."CodecWork",start_fact."AttemptToken";
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.observe_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea) FROM PUBLIC;
        """;
}
