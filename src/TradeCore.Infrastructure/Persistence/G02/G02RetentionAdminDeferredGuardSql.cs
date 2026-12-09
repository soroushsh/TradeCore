namespace TradeCore.Infrastructure.Persistence.G02;

/// <summary>Prospective integrity definitions only. No installer, ACL, migration,
/// immediate U-to-T exception, slot10 opening or application result. Existing
/// immediate guards remain closed. PostgreSQL execution requires separate review
/// and owner authority; offline compilation does not verify these definitions.</summary>
internal static class G02RetentionAdminDeferredGuardSql
{
    // Same TAOD1/TAOB1 layout as the unchanged codecs. This checks stored grammar,
    // not authentication or positive live proof. The result remains DATA.
    internal const string AuditProof = """
        CREATE FUNCTION tc_finance.retention_admin_audit_proof_v1(
          u uuid,a uuid,v uuid,operation uuid,attempt uuid,original_start bytea,b bytea) RETURNS bytea
        LANGUAGE plpgsql IMMUTABLE SET search_path=pg_catalog,pg_temp AS $$
        DECLARE actor_size bigint; proof_size bigint; proof bytea; size integer;
        BEGIN
          IF u IS NULL OR a IS NULL OR v IS NULL OR operation IS NULL OR attempt IS NULL
            OR original_start IS NULL OR b IS NULL THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='complete administrative audit identity required';
          END IF;
          size:=octet_length(b);
          IF size NOT BETWEEN 297 AND 65745 OR octet_length(original_start) NOT BETWEEN 54 AND 147456
            OR substring(b FROM 1 FOR 6)<>decode('54414f443100','hex')
            OR encode(substring(b FROM 7 FOR 16),'hex')::uuid<>u
            OR encode(substring(b FROM 23 FOR 16),'hex')::uuid<>a
            OR encode(substring(b FROM 39 FOR 16),'hex')::uuid<>v
            OR encode(substring(b FROM 55 FOR 16),'hex')::uuid<>operation
            OR encode(substring(b FROM 71 FOR 16),'hex')::uuid<>attempt
            OR substring(b FROM 87 FOR 16)=decode(repeat('00',16),'hex')
            OR tc_finance.attempt_u32_v1(b,102)<>2
            OR substring(b FROM 107 FOR 32)<>sha256(original_start) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='owned Committed-only TAOD1 audit required';
          END IF;
          actor_size:=tc_finance.attempt_u32_v1(b,138);
          IF actor_size NOT BETWEEN 1 AND 63 OR 146+actor_size>size THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='bounded administrative actor required';
          END IF;
          IF substring(b FROM 143 FOR actor_size::integer)<>convert_to('tradecore_financial_test_operator','UTF8') THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='fixed server actor representation required';
          END IF;
          proof_size:=tc_finance.attempt_u32_v1(b,(142+actor_size)::integer);
          IF proof_size NOT BETWEEN 151 AND 65536 OR 146+actor_size+proof_size<>size THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='bounded complete nested receipt required';
          END IF;
          proof:=substring(b FROM (147+actor_size)::integer FOR proof_size::integer);
          IF substring(proof FROM 1 FOR 6)<>decode('54414f423100','hex')
            OR substring(proof FROM 7 FOR 80)<>substring(b FROM 7 FOR 80)
            OR substring(proof FROM 87 FOR 16)=decode(repeat('00',16),'hex')
            OR tc_finance.attempt_u32_v1(proof,102)<>3
            OR tc_finance.attempt_u32_v1(proof,106)<>0 OR tc_finance.attempt_u32_v1(proof,110)<>0
            OR substring(proof FROM 115 FOR 32)<>sha256(original_start)
            OR tc_finance.attempt_u32_v1(proof,146)<>proof_size-150 THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='canonical nested original VerifiedReceipt required';
          END IF;
          RETURN proof;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_admin_audit_proof_v1(uuid,uuid,uuid,uuid,uuid,bytea,bytea) FROM PUBLIC;
        """;

    // Reused by the general completion check and BOTH transaction-event checks.
    // This is a read-only integrity predicate. Full prior-receipt verification and
    // authenticated invocation still belong to the future composed application.
    internal const string RequireCommitted = """
        CREATE FUNCTION tc_finance.retention_admin_require_committed_v1(u uuid,a uuid,v uuid,operation uuid,
          expected_audit bytea) RETURNS void
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE c tc_finance."OperationControls"%ROWTYPE; original tc_finance."OperationAttemptFacts"%ROWTYPE;
          decision tc_finance."OperationAttemptFacts"%ROWTYPE; proof bytea;
        BEGIN
          -- Account-before-control agrees with the authority/writer lock order.
          PERFORM 1 FROM tc_finance."AccountAuthorityHeads" h
            WHERE h."UserId"=u AND h."AccountId"=a AND h."VenueAccountId"=v AND h."Held" FOR UPDATE;
          IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='administrative completion requires Held'; END IF;
          SELECT * INTO c FROM tc_finance."OperationControls" h
            WHERE h."UserId"=u AND h."AccountId"=a AND h."VenueAccountId"=v AND h."OperationId"=operation FOR UPDATE;
          IF NOT FOUND OR c."Status"<>2 OR c."ChargedAttempts"<>1
            OR c."Namespace"<>convert_to('g02.retain-protection.v1','UTF8') THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='administrative event must finally commit Committed';
          END IF;
          SELECT * INTO original FROM tc_finance."OperationAttemptFacts" f
            WHERE f."UserId"=u AND f."AccountId"=a AND f."VenueAccountId"=v AND f."OperationId"=operation
              AND f."AttemptNumber"=1 AND f."FactOrdinal"=0 AND f."Kind"=1;
          IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='administrative original start required'; END IF;
          SELECT * INTO decision FROM tc_finance."OperationAttemptFacts" f
            WHERE f."UserId"=u AND f."AccountId"=a AND f."VenueAccountId"=v AND f."OperationId"=operation
              AND f."AttemptNumber"=1 AND f."FactOrdinal"=10 AND f."Kind"=8;
          IF NOT FOUND OR decision."AttemptToken"<>original."AttemptToken"
            OR (expected_audit IS NOT NULL AND decision."Evidence" IS DISTINCT FROM expected_audit) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='same original immutable O required';
          END IF;
          proof:=tc_finance.retention_admin_audit_proof_v1(u,a,v,operation,original."AttemptToken",original."Evidence",decision."Evidence");
          IF NOT EXISTS(SELECT 1 FROM tc_finance."FinancialOperationReceipts" r
            JOIN tc_finance."OperationSeals" s USING("UserId","AccountId","VenueAccountId","OperationId")
            JOIN tc_finance."RetainOperationEvidence" e USING("UserId","AccountId","VenueAccountId","OperationId")
            WHERE r."UserId"=u AND r."AccountId"=a AND r."VenueAccountId"=v AND r."OperationId"=operation
              AND r."Namespace"=c."Namespace" AND r."OriginalKey"=c."OriginalKey" AND r."CanonicalBytes"=c."CanonicalBytes"
              AND s."Digest"=sha256(s."CanonicalWriteSet") AND s."CreatingTransaction"<>pg_current_xact_id()::text::bigint
              AND r."ResultBytes"=substring(proof FROM 151)) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='administrative completion requires matching prior sealed original result';
          END IF;
          IF EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f
            WHERE f."UserId"=u AND f."AccountId"=a AND f."VenueAccountId"=v AND f."OperationId"=operation
              AND f."FactOrdinal" BETWEEN 1 AND 8 AND (f."Kind"=4 OR
                (f."Kind"=3 AND substring(f."Evidence" FROM 151) IS DISTINCT FROM substring(proof FROM 151)))) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='old positive contradiction prevents administrative Committed';
          END IF;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_admin_require_committed_v1(uuid,uuid,uuid,uuid,bytea) FROM PUBLIC;
        """;

    internal static string Completion
    {
        get
        {
            const string begin = "CREATE FUNCTION tc_finance.retention_attempt_completion_guard_v1()";
            const string end = "CREATE CONSTRAINT TRIGGER retention_control_completion_v1";
            var source = G02RetentionAttemptGuardSql.Install;
            var first = source.IndexOf(begin, StringComparison.Ordinal);
            var last = source.IndexOf(end, StringComparison.Ordinal);
            if (first < 0 || last <= first || source.IndexOf(begin, first + begin.Length, StringComparison.Ordinal) >= 0)
                throw new InvalidOperationException("Original completion definition changed.");
            source = source[first..last];
            source = ReplaceOnce(source, "CREATE FUNCTION", "CREATE OR REPLACE FUNCTION");
            source = ReplaceOnce(source, "LANGUAGE plpgsql SET", "LANGUAGE plpgsql SECURITY DEFINER SET");
            source = ReplaceOnce(source, "normal_last integer;", "normal_last integer; ordinary_count integer; safety_count integer; decision_count integer;");
            source = ReplaceOnce(source, "AND h.\"Status\"=4)", """
                AND (h."Status"=4 OR EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" o
                  WHERE o."UserId"=h."UserId" AND o."AccountId"=h."AccountId" AND o."VenueAccountId"=h."VenueAccountId"
                    AND o."OperationId"=h."OperationId" AND o."FactOrdinal"=10)))
                """.Trim());
            source = ReplaceOnce(source, "IF starts<>1 OR total NOT BETWEEN 1 AND 10 OR bytes>671830\n    OR NOT(total=last_ordinal+1 OR (last_ordinal=9 AND total=normal_last+2)) THEN",
                """
                SELECT count(*) FILTER(WHERE f."FactOrdinal" BETWEEN 1 AND 8),
                  count(*) FILTER(WHERE f."FactOrdinal"=9),count(*) FILTER(WHERE f."FactOrdinal"=10 AND f."Kind"=8)
                  INTO ordinary_count,safety_count,decision_count FROM tc_finance."OperationAttemptFacts" f
                  WHERE f."UserId"=c."UserId" AND f."AccountId"=c."AccountId" AND f."VenueAccountId"=c."VenueAccountId" AND f."OperationId"=c."OperationId";
                IF starts<>1 OR ordinary_count NOT BETWEEN 0 AND 8 OR safety_count NOT BETWEEN 0 AND 1 OR decision_count NOT BETWEEN 0 AND 1
                  OR total<>1+ordinary_count+safety_count+decision_count OR coalesce(normal_last,0)<>ordinary_count
                  OR total>CASE WHEN decision_count=1 THEN 11 ELSE 10 END
                  OR bytes>CASE WHEN decision_count=1 THEN 737575 ELSE 671830 END
                  OR (c."Status"=1 AND total<>1) OR (safety_count=1 AND decision_count=0 AND c."Status"<>4) THEN
                """.Trim());
            source = ReplaceOnce(source, "IF c.\"Status\" IN (2,3) AND NOT EXISTS", """
                IF decision_count=1 THEN
                  IF ordinary_count=0 OR c."Status" NOT IN (2,4) OR NOT EXISTS(SELECT 1 FROM tc_finance."AccountAuthorityHeads" h
                    WHERE h."UserId"=c."UserId" AND h."AccountId"=c."AccountId" AND h."VenueAccountId"=c."VenueAccountId" AND h."Held") THEN
                    RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='O requires bounded ordinary history and T-or-U/Held';
                  END IF;
                  PERFORM tc_finance.retention_admin_audit_proof_v1(c."UserId",c."AccountId",c."VenueAccountId",c."OperationId",
                    s."AttemptToken",s."Evidence",o."Evidence") FROM tc_finance."OperationAttemptFacts" s
                    JOIN tc_finance."OperationAttemptFacts" o USING("UserId","AccountId","VenueAccountId","OperationId")
                    WHERE s."UserId"=c."UserId" AND s."AccountId"=c."AccountId" AND s."VenueAccountId"=c."VenueAccountId" AND s."OperationId"=c."OperationId"
                      AND s."AttemptNumber"=1 AND s."FactOrdinal"=0 AND s."Kind"=1
                      AND o."AttemptNumber"=1 AND o."FactOrdinal"=10 AND o."Kind"=8 AND o."AttemptToken"=s."AttemptToken";
                  IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='owned original and O required even after invalidation'; END IF;
                  IF c."Status"=2 THEN
                    PERFORM tc_finance.retention_admin_require_committed_v1(c."UserId",c."AccountId",c."VenueAccountId",c."OperationId",NULL);
                  END IF;
                END IF;
                IF decision_count=0 AND c."Status" IN (2,3) AND NOT EXISTS
                """.Trim());
            return ReplaceOnce(source, "IF c.\"Status\"=2 AND NOT EXISTS", "IF decision_count=0 AND c.\"Status\"=2 AND NOT EXISTS");
        }
    }

    internal const string EventGuards = """
        CREATE FUNCTION tc_finance.retention_admin_event_guard_v1() RETURNS trigger
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        BEGIN
          IF TG_TABLE_NAME='OperationControls' THEN
            IF OLD."Namespace"=convert_to('g02.retain-protection.v1','UTF8') AND OLD."Status"=4 AND NEW."Status"=2 THEN
              -- The actual OLD/NEW event matters, even when final state could
              -- otherwise pass the ordinary no-O terminal completion predicate.
              PERFORM tc_finance.retention_admin_require_committed_v1(NEW."UserId",NEW."AccountId",NEW."VenueAccountId",NEW."OperationId",NULL);
            END IF;
          ELSIF NEW."FactOrdinal"=10 AND EXISTS(SELECT 1 FROM tc_finance."OperationControls" c
            WHERE c."UserId"=NEW."UserId" AND c."AccountId"=NEW."AccountId" AND c."VenueAccountId"=NEW."VenueAccountId"
              AND c."OperationId"=NEW."OperationId" AND c."Namespace"=convert_to('g02.retain-protection.v1','UTF8')) THEN
            IF NEW."Kind"<>8 OR NEW."AttemptNumber"<>1 THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='closed original administrative insertion event required';
            END IF;
            -- NEW is the actual inserted immutable image. Final O+U on its
            -- first commit cannot masquerade as an already successful audit.
            PERFORM tc_finance.retention_admin_require_committed_v1(NEW."UserId",NEW."AccountId",NEW."VenueAccountId",NEW."OperationId",NEW."Evidence");
          END IF;
          RETURN NULL;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_admin_event_guard_v1() FROM PUBLIC;
        CREATE CONSTRAINT TRIGGER retention_admin_transition_completion_v1 AFTER UPDATE ON tc_finance."OperationControls"
          DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.retention_admin_event_guard_v1();
        CREATE CONSTRAINT TRIGGER retention_admin_insertion_completion_v1 AFTER INSERT ON tc_finance."OperationAttemptFacts"
          DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.retention_admin_event_guard_v1();
        """;

    // Denial-only, transaction-local integrity memory. The immediate insertion
    // guard marks all 16 exact UUID words; constraint firing never consumes it.
    // Unlike a queued event, it remains until commit/rollback. No XID inference,
    // persisted carrier, caller GUC, hash identity or authentication capability.
    internal const string FirstApplication = """
        CREATE FUNCTION tc_finance.retention_admin_first_o_guard_v1(u uuid,a uuid,v uuid,operation uuid,mark boolean) RETURNS boolean
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE b bytea; i integer; slot integer; raw bigint; signed_value integer; dbid oid;
        BEGIN
          IF u IS NULL OR a IS NULL OR v IS NULL OR operation IS NULL OR mark IS NULL THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='complete first-O integrity scope required';
          END IF;
          b:=uuid_send(u)||uuid_send(a)||uuid_send(v)||uuid_send(operation);
          SELECT oid INTO dbid FROM pg_catalog.pg_database WHERE datname=current_database();
          IF dbid IS NULL THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='current database identity required'; END IF;
          FOR i IN 0..15 LOOP
            slot:=1413698112+i;
            raw:=get_byte(b,4*i)::bigint*16777216+get_byte(b,4*i+1)::bigint*65536+get_byte(b,4*i+2)::bigint*256+get_byte(b,4*i+3);
            IF mark THEN
              -- One exact new-O scope, not a union of different identities.
              IF EXISTS(SELECT 1 FROM pg_catalog.pg_locks l WHERE l.locktype='advisory'
                AND l.pid=pg_backend_pid() AND l.database=dbid AND l.classid=slot::oid AND l.objsubid=2
                AND l.granted AND l.objid<>raw::oid) THEN
                RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='one new administrative operation per transaction';
              END IF;
              signed_value:=(CASE WHEN raw>=2147483648 THEN raw-4294967296 ELSE raw END)::integer;
              -- Shared markers do not serialize unrelated backends/identities.
              -- A foreign exclusive lock denies immediately, never waits/retries.
              IF NOT pg_catalog.pg_try_advisory_xact_lock_shared(slot,signed_value) THEN
                RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='first-O integrity marker unavailable';
              END IF;
            ELSIF NOT EXISTS(SELECT 1 FROM pg_catalog.pg_locks l WHERE l.locktype='advisory'
              AND l.pid=pg_backend_pid() AND l.database=dbid AND l.classid=slot::oid AND l.objsubid=2
              AND l.objid=raw::oid AND l.mode='ShareLock' AND l.granted) THEN
              RETURN false;
            END IF;
          END LOOP;
          -- This boolean is used only to DENY a non-Committed control write.
          -- Forged/session markers can deny, never authorize an application.
          -- Session unlock cannot release the insertion's transaction locks.
          RETURN true;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_admin_first_o_guard_v1(uuid,uuid,uuid,uuid,boolean) FROM PUBLIC;
        """;

    internal const string FreezeGuards = """
        CREATE FUNCTION tc_finance.retention_admin_freeze_guard_v1() RETURNS trigger
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE c tc_finance."OperationControls"%ROWTYPE; observation_id bytea;
        BEGIN
          SELECT * INTO c FROM tc_finance."OperationControls" h WHERE h."UserId"=NEW."UserId"
            AND h."AccountId"=NEW."AccountId" AND h."VenueAccountId"=NEW."VenueAccountId" AND h."OperationId"=NEW."OperationId";
          IF NOT FOUND OR c."Namespace"<>convert_to('g02.retain-protection.v1','UTF8') THEN RETURN NEW; END IF;
          IF TG_TABLE_NAME='OperationControls' THEN
            IF NEW."Status" IS DISTINCT FROM 2 AND tc_finance.retention_admin_first_o_guard_v1(
              NEW."UserId",NEW."AccountId",NEW."VenueAccountId",NEW."OperationId",false) THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='first O cannot leave Committed before commit';
            END IF;
            -- UPDATE already owns this control row. Do not acquire a new
            -- account lock here in the inverse order. The future authorized
            -- writer must acquire account before issuing that UPDATE.
            IF OLD."Status"=4 AND NEW."Status"=2 AND EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" o
              WHERE o."UserId"=NEW."UserId" AND o."AccountId"=NEW."AccountId" AND o."VenueAccountId"=NEW."VenueAccountId"
                AND o."OperationId"=NEW."OperationId" AND o."FactOrdinal"=10) THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='O plus UNKNOWN can never restore Committed';
            END IF;
          ELSE
            PERFORM 1 FROM tc_finance."AccountAuthorityHeads" h
              WHERE h."UserId"=NEW."UserId" AND h."AccountId"=NEW."AccountId" AND h."VenueAccountId"=NEW."VenueAccountId" FOR UPDATE;
            IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='owned account required'; END IF;
            SELECT * INTO c FROM tc_finance."OperationControls" h WHERE h."UserId"=NEW."UserId"
              AND h."AccountId"=NEW."AccountId" AND h."VenueAccountId"=NEW."VenueAccountId" AND h."OperationId"=NEW."OperationId" FOR UPDATE;
            IF NEW."FactOrdinal"=0 THEN RETURN NEW; END IF;
            IF NEW."FactOrdinal" BETWEEN 1 AND 8 AND EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" o
              WHERE o."UserId"=NEW."UserId" AND o."AccountId"=NEW."AccountId" AND o."VenueAccountId"=NEW."VenueAccountId"
                AND o."OperationId"=NEW."OperationId" AND o."FactOrdinal"=10) THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='ordinary history freezes at O';
            END IF;
            observation_id:=substring(NEW."Evidence" FROM CASE WHEN NEW."FactOrdinal"=9 THEN 39 ELSE 87 END FOR 16);
            IF EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f
              WHERE f."UserId"=NEW."UserId" AND f."AccountId"=NEW."AccountId" AND f."VenueAccountId"=NEW."VenueAccountId"
                AND f."OperationId"=NEW."OperationId" AND f."FactOrdinal" BETWEEN 1 AND 10
                AND substring(f."Evidence" FROM CASE WHEN f."FactOrdinal"=9 THEN 39 ELSE 87 END FOR 16)=observation_id) THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='ordinary safety and decision identities cannot collide';
            END IF;
            IF NEW."FactOrdinal"=10 THEN
              IF NEW."Kind"<>8 OR NEW."AttemptNumber"<>1 OR c."Status"<>2 THEN
                RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='first O requires matching Committed insertion state';
              END IF;
              PERFORM tc_finance.retention_admin_first_o_guard_v1(
                NEW."UserId",NEW."AccountId",NEW."VenueAccountId",NEW."OperationId",true);
            END IF;
          END IF;
          RETURN NEW;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_admin_freeze_guard_v1() FROM PUBLIC;
        CREATE TRIGGER retention_admin_control_freeze_v1 BEFORE UPDATE ON tc_finance."OperationControls"
          FOR EACH ROW EXECUTE FUNCTION tc_finance.retention_admin_freeze_guard_v1();
        CREATE TRIGGER retention_admin_fact_freeze_v1 BEFORE INSERT ON tc_finance."OperationAttemptFacts"
          FOR EACH ROW EXECUTE FUNCTION tc_finance.retention_admin_freeze_guard_v1();
        """;

    internal static string Definitions => string.Join("\n", AuditProof, RequireCommitted, Completion, EventGuards, FirstApplication, FreezeGuards);

    private static string ReplaceOnce(string source, string expected, string replacement)
    {
        // Original raw strings use LF independent of host file encoding.
        source = source.Replace("\r\n", "\n", StringComparison.Ordinal);
        var index = source.IndexOf(expected, StringComparison.Ordinal);
        if (index < 0 || source.IndexOf(expected, index + expected.Length, StringComparison.Ordinal) >= 0)
            throw new InvalidOperationException("Original completion contract changed.");
        return source[..index] + replacement + source[(index + expected.Length)..];
    }
}
