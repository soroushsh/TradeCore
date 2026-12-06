namespace TradeCore.Infrastructure.Persistence.G02;

// Prospective M06 DDL: rollback-only fixtures until the complete reviewed
// additive migration is frozen, rehearsed and applied. No runtime grant here.
internal static class G02RetentionAttemptSql
{
    internal static string Authority
    {
        get
        {
            const string begin="CREATE FUNCTION tc_finance.retention_authority_v1(";
            var source=G02RetentionWriterSql.ReadBoundary;
            var offset=source.IndexOf(begin,StringComparison.Ordinal);
            if(offset<0)throw new InvalidOperationException("Original authority definition absent.");
            source=source[offset..].Replace("retention_authority_v1","retention_attempt_authority_v1",StringComparison.Ordinal);
            const string held="IF NOT FOUND OR account.\"Held\" OR account.\"GenerationId\"<>recovery.\"GenerationId\"";
            if(!source.Contains(held,StringComparison.Ordinal))throw new InvalidOperationException("Original account gate changed.");
            // Read/operational reconciliation may inspect this owned held account;
            // all original identity, permission, recovery and writer gates remain.
            return source.Replace(held,"IF NOT FOUND OR account.\"GenerationId\"<>recovery.\"GenerationId\"",StringComparison.Ordinal);
        }
    }

    internal static string ReceiptReader
    {
        get
        {
            var source=G02RetentionWriterSql.LockedSnapshot;
            var begin=source.IndexOf("CREATE FUNCTION tc_finance.load_retention_v1(",StringComparison.Ordinal);
            var end=source.IndexOf("CREATE FUNCTION tc_finance.capture_retention_v1(",StringComparison.Ordinal);
            if(begin<0 || end<=begin)throw new InvalidOperationException("Original receipt reader absent.");
            source=source[begin..end].Replace("load_retention_v1","resolve_retention_attempt_v1",StringComparison.Ordinal)
                .Replace("authority:=tc_finance.retention_authority_v1(u,a,v);","authority:=tc_finance.retention_attempt_authority_v1(u,a,v);",StringComparison.Ordinal);
            const string fallback="RETURN tc_finance.retention_snapshot_body_v1(u,a,v,rid,operation);";
            if(!source.Contains(fallback,StringComparison.Ordinal))throw new InvalidOperationException("Original new-work fallback changed.");
            return source.Replace(fallback,"RETURN jsonb_build_object('authority',authority,'replay',false);",StringComparison.Ordinal);
        }
    }

    internal static string Install=>Authority+Charge+ReceiptReader;
    internal const string Charge="""
        ALTER TABLE tc_finance."OperationControls" DROP CONSTRAINT "CK_T31_2";
        ALTER TABLE tc_finance."OperationControls" ADD CONSTRAINT "CK_T31_2" CHECK
          ("DeadlineUtc">="StartedUtc" OR "Namespace"=convert_to('g02.retain-protection.v1','UTF8'));

        CREATE FUNCTION tc_finance.charge_retention_attempt_v1(u uuid,a uuid,v uuid,operation uuid,
          original_start bytea,envelope bytea,deadline timestamptz,started timestamptz,codec_work bigint,attempt uuid)
          RETURNS TABLE(created boolean,operation_status integer,start_evidence bytea,
            original_deadline timestamptz,original_started timestamptz,original_codec bigint,original_attempt uuid)
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE original_key bytea; control tc_finance."OperationControls"%ROWTYPE; evidence bytea; authority jsonb; token uuid;
        BEGIN
          authority:=tc_finance.retention_attempt_authority_v1(u,a,v);
          original_key:=tc_finance.retention_key_v1(envelope,u,a,v);
          IF original_key IS NULL OR operation IS NULL OR operation='00000000-0000-0000-0000-000000000000'::uuid
            OR original_key<>convert_to(replace(operation::text,'-',''),'UTF8')
            OR attempt IS NULL OR attempt='00000000-0000-0000-0000-000000000000'::uuid
            OR original_start IS NULL OR octet_length(original_start) NOT BETWEEN 6 AND 147456
            OR substring(original_start FROM 1 FOR 6)<>decode('544143543100','hex')
            OR octet_length(original_start)<54
            OR encode(substring(original_start FROM 7 FOR 16),'hex')::uuid<>u
            OR encode(substring(original_start FROM 23 FOR 16),'hex')::uuid<>a
            OR encode(substring(original_start FROM 39 FOR 16),'hex')::uuid<>v
            OR octet_length(envelope)>65536 OR deadline IS NULL OR NOT isfinite(deadline)
            OR started IS NULL OR NOT isfinite(started) OR codec_work IS NULL OR codec_work<10000000000000 THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='original retention attempt rejected';
          END IF;
          SELECT * INTO control FROM tc_finance."OperationControls" c
            WHERE c."UserId"=u AND c."AccountId"=a AND c."VenueAccountId"=v AND c."OperationId"=operation FOR UPDATE;
          IF (authority->>'authorizationExpiresUtc')::timestamptz<=clock_timestamp() THEN
            RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='attempt permission expired during control lock acquisition';
          END IF;
          IF FOUND THEN
            IF control."Namespace"<>convert_to('g02.retain-protection.v1','UTF8') OR control."OriginalKey"<>original_key
              OR control."CanonicalBytes"<>envelope OR control."ChargedAttempts"<>1
              OR control."PolicyRevision"<>convert_to('g02.local.single-attempt.no-retry.v1','UTF8') THEN
              RAISE EXCEPTION USING ERRCODE='TC002',MESSAGE='original retention attempt conflict';
            END IF;
            SELECT f."Evidence",f."AttemptToken" INTO evidence,token FROM tc_finance."OperationAttemptFacts" f
              WHERE f."UserId"=u AND f."AccountId"=a AND f."VenueAccountId"=v AND f."OperationId"=operation
                AND f."AttemptNumber"=1 AND f."FactOrdinal"=0 AND f."Kind"=1;
            IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='original attempt evidence absent'; END IF;
            RETURN QUERY SELECT FALSE,control."Status",evidence,control."DeadlineUtc",control."StartedUtc",control."CodecWork",token; RETURN;
          END IF;
          IF EXISTS(SELECT 1 FROM tc_finance."AccountAuthorityHeads" h
            WHERE h."UserId"=u AND h."AccountId"=a AND h."VenueAccountId"=v AND h."Held") THEN
            RAISE EXCEPTION USING ERRCODE='TC005',MESSAGE='held account cannot charge new retention attempt';
          END IF;
          IF EXISTS(SELECT 1 FROM tc_finance."FinancialOperationReceipts" r
            WHERE r."UserId"=u AND r."AccountId"=a AND r."VenueAccountId"=v
              AND (r."OperationId"=operation OR (r."Namespace"=convert_to('g02.retain-protection.v1','UTF8') AND r."OriginalKey"=original_key))) THEN
            RAISE EXCEPTION USING ERRCODE='TC002',MESSAGE='existing financial operation cannot acquire a fresh attempt';
          END IF;
          INSERT INTO tc_finance."OperationControls"("UserId","AccountId","VenueAccountId","OperationId","CanonicalBytes",
            "ChargedAttempts","CodecWork","DeadlineUtc","Namespace","OriginalKey","PolicyRevision","StartedUtc","Status")
          VALUES(u,a,v,operation,envelope,1,codec_work,deadline,convert_to('g02.retain-protection.v1','UTF8'),original_key,
            convert_to('g02.local.single-attempt.no-retry.v1','UTF8'),started,1);
          INSERT INTO tc_finance."OperationAttemptFacts"("UserId","AccountId","VenueAccountId","OperationId","AttemptNumber",
            "FactOrdinal","AttemptToken","Kind","Evidence","ObservedUtc")
          VALUES(u,a,v,operation,1,0,attempt,1,original_start,clock_timestamp());
          RETURN QUERY SELECT TRUE,1,original_start,deadline,started,codec_work,attempt;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.charge_retention_attempt_v1(uuid,uuid,uuid,uuid,bytea,bytea,timestamptz,timestamptz,bigint,uuid) FROM PUBLIC;
        """;
}
