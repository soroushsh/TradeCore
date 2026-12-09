namespace TradeCore.Infrastructure.Persistence.G02;

// Explicit isolated installation only. No registration or financial permit.
internal static class G02RetentionAdminApplicationSql
{
    internal static string ImmediateGuards
    {
        get
        {
            var source=G02RetentionAttemptGuardSql.Install;
            var identity=Function(source,"retention_control_identity_guard_v1","CREATE TRIGGER retention_control_identity_v1");
            identity=ReplaceOnce(identity,"(OLD.\"Status\"=1 AND NEW.\"Status\" IN (2,3))", """
                (OLD."Status"=1 AND NEW."Status" IN (2,3)) OR
                (OLD."Status"=4 AND NEW."Status"=2 AND NOT EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" o
                  WHERE o."UserId"=OLD."UserId" AND o."AccountId"=OLD."AccountId" AND o."VenueAccountId"=OLD."VenueAccountId"
                    AND o."OperationId"=OLD."OperationId" AND o."FactOrdinal"=10))
                """.Trim());
            var shape=Function(source,"retention_fact_shape_guard_v1","CREATE TRIGGER retention_fact_shape_v1");
            shape=ReplaceOnce(shape,"RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='operator resolution boundary not enabled';", """
                IF NEW."Kind"<>8 OR c."Status"<>2 THEN
                  RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='first administrative Committed audit required';
                END IF;
                PERFORM tc_finance.retention_admin_audit_proof_v1(NEW."UserId",NEW."AccountId",NEW."VenueAccountId",
                  NEW."OperationId",original."AttemptToken",original."Evidence",b);
                """.Trim());
            return identity+"\n"+shape;
        }
    }

    internal const string History = """
        CREATE FUNCTION tc_finance.retention_admin_history_body_v1(u uuid,a uuid,v uuid,operation uuid) RETURNS jsonb
        LANGUAGE sql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
          SELECT jsonb_build_object('status',c."Status",'held',h."Held",'facts',
            (SELECT jsonb_agg(jsonb_build_object('ordinal',f."FactOrdinal",'kind',f."Kind",'evidence',encode(f."Evidence",'base64'))
               ORDER BY f."FactOrdinal") FROM tc_finance."OperationAttemptFacts" f
              WHERE f."UserId"=u AND f."AccountId"=a AND f."VenueAccountId"=v AND f."OperationId"=operation))
          FROM tc_finance."OperationControls" c JOIN tc_finance."AccountAuthorityHeads" h USING("UserId","AccountId","VenueAccountId")
          WHERE c."UserId"=u AND c."AccountId"=a AND c."VenueAccountId"=v AND c."OperationId"=operation
        $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_admin_history_body_v1(uuid,uuid,uuid,uuid) FROM PUBLIC;

        CREATE FUNCTION tc_finance.retention_admin_invalidate_v1(u uuid,a uuid,v uuid,operation uuid,
          original_start bytea,attempt uuid) RETURNS void
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE safety_id uuid; candidate integer;
        BEGIN
          UPDATE tc_finance."OperationControls" SET "Status"=4
            WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v AND "OperationId"=operation AND "Status"=2;
          IF FOUND AND NOT EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
              AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."FactOrdinal"=9) THEN
            -- At most ten non-start identities exist before safety9. Eleven
            -- distinct, nonzero candidates guarantee a free ID in bounded work.
            FOR candidate IN 1..11 LOOP
              safety_id:=('ffffffff-ffff-ffff-ffff-'||lpad(to_hex(candidate),12,'0'))::uuid;
              EXIT WHEN NOT EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
                AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."FactOrdinal" BETWEEN 1 AND 10
                AND substring(f."Evidence" FROM CASE WHEN f."FactOrdinal"=9 THEN 39 ELSE 87 END FOR 16)=uuid_send(safety_id));
            END LOOP;
            INSERT INTO tc_finance."OperationAttemptFacts"("UserId","AccountId","VenueAccountId","OperationId","AttemptNumber",
              "FactOrdinal","AttemptToken","Kind","Evidence","ObservedUtc")
              VALUES(u,a,v,operation,1,9,attempt,6,decode('5441434e3100','hex')||sha256(original_start)||uuid_send(safety_id)
                ||sha256(convert_to('administrative original anchor invalidation','UTF8')),clock_timestamp());
          END IF;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_admin_invalidate_v1(uuid,uuid,uuid,uuid,bytea,uuid) FROM PUBLIC;
        """;

    internal const string Probe = """
        CREATE FUNCTION tc_finance.retention_admin_decision_probe_v1(u uuid,a uuid,v uuid,operation uuid,
          envelope bytea,command bytea,original_start bytea,attempt uuid,decision uuid) RETURNS jsonb
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE authority jsonb; c tc_finance."OperationControls"%ROWTYPE; original tc_finance."OperationAttemptFacts"%ROWTYPE;
          old_o tc_finance."OperationAttemptFacts"%ROWTYPE; proof bytea; matching boolean; request text;
        BEGIN
          authority:=tc_finance.retention_admin_application_authority_v1(u,a,v);
          IF operation IS NULL OR decision IS NULL OR decision='00000000-0000-0000-0000-000000000000'::uuid
            OR envelope IS NULL OR command IS NULL OR original_start IS NULL OR attempt IS NULL THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='complete original administrative intent required';
          END IF;
          SELECT * INTO c FROM tc_finance."OperationControls" h WHERE h."UserId"=u AND h."AccountId"=a
            AND h."VenueAccountId"=v AND h."OperationId"=operation FOR UPDATE;
          IF NOT FOUND OR c."Namespace"<>convert_to('g02.retain-protection.v1','UTF8') OR c."Status" NOT IN (2,4)
            OR c."ChargedAttempts"<>1 OR c."PolicyRevision"<>convert_to('g02.local.single-attempt.no-retry.v1','UTF8')
            OR c."CanonicalBytes" IS DISTINCT FROM envelope OR c."OriginalKey"<>convert_to(replace(operation::text,'-',''),'UTF8') THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='exact original administrative control required';
          END IF;
          SELECT * INTO original FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
            AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."AttemptNumber"=1 AND f."FactOrdinal"=0 AND f."Kind"=1;
          IF NOT FOUND OR original."Evidence" IS DISTINCT FROM original_start OR original."AttemptToken" IS DISTINCT FROM attempt
            OR NOT EXISTS(SELECT 1 FROM tc_finance."AccountAuthorityHeads" h WHERE h."UserId"=u AND h."AccountId"=a AND h."VenueAccountId"=v AND h."Held") THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='exact original start and Held required';
          END IF;
          IF (authority->>'authorizationExpiresUtc')::timestamptz<=clock_timestamp() THEN
            RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='administrative permission expired during lock wait';
          END IF;
          SELECT * INTO old_o FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
            AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."FactOrdinal"=10;
          IF FOUND THEN
            proof:=tc_finance.retention_admin_audit_proof_v1(u,a,v,operation,attempt,original_start,old_o."Evidence");
            SELECT EXISTS(SELECT 1 FROM tc_finance."FinancialOperationReceipts" r
              JOIN tc_finance."OperationSeals" s USING("UserId","AccountId","VenueAccountId","OperationId")
              JOIN tc_finance."RetainOperationEvidence" e USING("UserId","AccountId","VenueAccountId","OperationId")
              WHERE r."UserId"=u AND r."AccountId"=a AND r."VenueAccountId"=v AND r."OperationId"=operation
                AND r."CanonicalBytes"=envelope AND r."Namespace"=c."Namespace" AND r."OriginalKey"=c."OriginalKey"
                AND e."OriginalCommand"=command AND r."ResultBytes"=substring(proof FROM 151)
                AND s."Digest"=sha256(s."CanonicalWriteSet") AND s."CreatingTransaction"<>pg_current_xact_id()::text::bigint)
              AND NOT EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
                AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."FactOrdinal" BETWEEN 1 AND 8
                AND (f."Kind"=4 OR (f."Kind"=3 AND substring(f."Evidence" FROM 151) IS DISTINCT FROM substring(proof FROM 151)))) INTO matching;
            -- Commit this safety invalidation even for replay/conflicting decision.
            IF NOT matching THEN PERFORM tc_finance.retention_admin_invalidate_v1(u,a,v,operation,original_start,attempt); END IF;
            request:=CASE WHEN substring(old_o."Evidence" FROM 87 FOR 16)=uuid_send(decision) THEN 'ExactDecisionReplay' ELSE 'DecisionConflict' END;
          ELSE
            IF c."Status"<>4 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='first administrative application requires UNKNOWN'; END IF;
            request:='Prepare';
          END IF;
          RETURN jsonb_build_object('request',request,'authority',authority,
            'history',tc_finance.retention_admin_history_body_v1(u,a,v,operation));
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_admin_decision_probe_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid,uuid) FROM PUBLIC;
        """;

    internal const string Apply = """
        CREATE FUNCTION tc_finance.apply_retention_admin_committed_v1(u uuid,a uuid,v uuid,rid uuid,operation uuid,
          envelope bytea,command bytea,original_start bytea,attempt uuid,decision uuid,audit bytea) RETURNS jsonb
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE probe jsonb; live jsonb; proof bytea;
        BEGIN
          probe:=tc_finance.retention_admin_decision_probe_v1(u,a,v,operation,envelope,command,original_start,attempt,decision);
          IF probe->>'request'<>'Prepare' THEN RETURN probe; END IF;
          live:=tc_finance.retention_admin_application_receipt_v1(u,a,v,rid,envelope,command,original_start,attempt,decision);
          IF audit IS NULL THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='private live audit required'; END IF;
          proof:=tc_finance.retention_admin_audit_proof_v1(u,a,v,operation,attempt,original_start,audit);
          IF substring(audit FROM 87 FOR 16)<>uuid_send(decision) OR substring(proof FROM 87 FOR 16)<>uuid_send(decision)
            OR (live->>'operation')::uuid IS DISTINCT FROM operation OR (live->>'replay')::boolean IS DISTINCT FROM true
            OR (live->>'sameTransaction')::boolean IS DISTINCT FROM false
            OR substring(proof FROM 151) IS DISTINCT FROM decode(live->>'result','base64')
            OR NOT EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
              AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."FactOrdinal" BETWEEN 1 AND 8)
            OR EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=u AND f."AccountId"=a
              AND f."VenueAccountId"=v AND f."OperationId"=operation AND f."FactOrdinal" BETWEEN 1 AND 8
              AND (f."Kind"=4 OR (f."Kind"=3 AND substring(f."Evidence" FROM 151) IS DISTINCT FROM substring(proof FROM 151)))) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='canonical current prior receipt and ordinary history required';
          END IF;
          IF (live->'authority'->>'authorizationExpiresUtc')::timestamptz<=clock_timestamp() THEN
            RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='administrative permission expired before mutation';
          END IF;
          UPDATE tc_finance."OperationControls" SET "Status"=2 WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
            AND "OperationId"=operation AND "Status"=4;
          IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='original administrative transition lost'; END IF;
          INSERT INTO tc_finance."OperationAttemptFacts"("UserId","AccountId","VenueAccountId","OperationId","AttemptNumber",
            "FactOrdinal","AttemptToken","Kind","Evidence","ObservedUtc") VALUES(u,a,v,operation,1,10,attempt,8,audit,clock_timestamp());
          RETURN jsonb_build_object('request','AppliedCommitted','authority',live->'authority',
            'history',tc_finance.retention_admin_history_body_v1(u,a,v,operation));
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.apply_retention_admin_committed_v1(uuid,uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid,uuid,bytea) FROM PUBLIC;
        """;

    internal static string Definitions=>string.Join("\n",ImmediateGuards,History,Probe,Apply);
    private static string Function(string source,string name,string next)
    {
        source=source.Replace("\r\n","\n",StringComparison.Ordinal);
        var first=source.IndexOf("CREATE FUNCTION tc_finance."+name+"()",StringComparison.Ordinal);
        var last=source.IndexOf(next,StringComparison.Ordinal);
        if(first<0 || last<=first)throw new InvalidOperationException("Original immediate guard changed.");
        return ReplaceOnce(source[first..last],"CREATE FUNCTION","CREATE OR REPLACE FUNCTION");
    }
    private static string ReplaceOnce(string source,string expected,string replacement)
    {
        var first=source.IndexOf(expected,StringComparison.Ordinal);
        if(first<0 || source.IndexOf(expected,first+expected.Length,StringComparison.Ordinal)>=0)
            throw new InvalidOperationException("Original immediate guard changed.");
        return source[..first]+replacement+source[(first+expected.Length)..];
    }
}
