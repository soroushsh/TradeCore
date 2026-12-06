namespace TradeCore.Infrastructure.Persistence.G02;

// Prospective local/synthetic integrity component. Never installed outside a
// rollback fixture until the complete M06 migration is reviewed and rehearsed.
internal static class G02RetentionAttemptGuardSql
{
    internal const string Install="""
        CREATE FUNCTION tc_finance.retention_control_identity_guard_v1() RETURNS trigger
        LANGUAGE plpgsql SET search_path=pg_catalog,pg_temp AS $$
        DECLARE selected bytea:=convert_to('g02.retain-protection.v1','UTF8');
        BEGIN
          IF TG_OP='DELETE' THEN
            IF OLD."Namespace"=selected THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='original retention control cannot be deleted';
            END IF;
            RETURN OLD;
          END IF;
          IF TG_OP='UPDATE' AND OLD."Namespace"=selected THEN
            IF (to_jsonb(NEW)-'Status') IS DISTINCT FROM (to_jsonb(OLD)-'Status')
              OR NOT(NEW."Status"=OLD."Status" OR NEW."Status"=4 OR (OLD."Status"=1 AND NEW."Status" IN (2,3))) THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='original retention identity/work/deadline or sticky outcome changed';
            END IF;
            RETURN NEW;
          END IF;
          IF NEW."Namespace"=selected AND (TG_OP<>'INSERT' OR NEW."Status"<>1 OR NEW."ChargedAttempts"<>1
            OR NEW."PolicyRevision"<>convert_to('g02.local.single-attempt.no-retry.v1','UTF8')) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention control must begin as one original charged attempt';
          END IF;
          RETURN NEW;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_control_identity_guard_v1() FROM PUBLIC;
        CREATE TRIGGER retention_control_identity_v1 BEFORE INSERT OR UPDATE OR DELETE
          ON tc_finance."OperationControls" FOR EACH ROW EXECUTE FUNCTION tc_finance.retention_control_identity_guard_v1();
        CREATE TRIGGER retention_control_no_truncate_v1 BEFORE TRUNCATE ON tc_finance."OperationControls"
          FOR EACH STATEMENT EXECUTE FUNCTION tc_finance.reject_history_change();

        CREATE FUNCTION tc_finance.retention_fact_shape_guard_v1() RETURNS trigger
        LANGUAGE plpgsql SET search_path=pg_catalog,pg_temp AS $$
        DECLARE c tc_finance."OperationControls"%ROWTYPE; original tc_finance."OperationAttemptFacts"%ROWTYPE;
          b bytea:=NEW."Evidence"; size integer:=octet_length(NEW."Evidence");
        BEGIN
          SELECT * INTO c FROM tc_finance."OperationControls" h WHERE h."UserId"=NEW."UserId"
            AND h."AccountId"=NEW."AccountId" AND h."VenueAccountId"=NEW."VenueAccountId" AND h."OperationId"=NEW."OperationId" FOR UPDATE;
          IF NOT FOUND OR c."Namespace"<>convert_to('g02.retain-protection.v1','UTF8') THEN RETURN NEW; END IF;
          IF NEW."AttemptNumber"<>1 OR NEW."FactOrdinal" NOT BETWEEN 0 AND 10 THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='bounded original retention fact ordinal required';
          END IF;
          IF NEW."FactOrdinal"=0 THEN
            IF NEW."Kind"<>1 OR size NOT BETWEEN 54 AND 147456 OR substring(b FROM 1 FOR 6)<>decode('544143543100','hex')
              OR encode(substring(b FROM 7 FOR 16),'hex')::uuid<>NEW."UserId"
              OR encode(substring(b FROM 23 FOR 16),'hex')::uuid<>NEW."AccountId"
              OR encode(substring(b FROM 39 FOR 16),'hex')::uuid<>NEW."VenueAccountId" THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='original bounded TACT1 start required';
            END IF;
            RETURN NEW;
          END IF;
          SELECT * INTO original FROM tc_finance."OperationAttemptFacts" f WHERE f."UserId"=NEW."UserId"
            AND f."AccountId"=NEW."AccountId" AND f."VenueAccountId"=NEW."VenueAccountId" AND f."OperationId"=NEW."OperationId"
            AND f."AttemptNumber"=1 AND f."FactOrdinal"=0 AND f."Kind"=1;
          IF NOT FOUND OR NEW."AttemptToken"<>original."AttemptToken" THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='fact must retain the sole original attempt token';
          END IF;
          IF NEW."FactOrdinal" BETWEEN 1 AND 8 THEN
            IF size NOT BETWEEN 150 AND 65536 OR substring(b FROM 1 FOR 6)<>decode('54414f423100','hex')
              OR encode(substring(b FROM 7 FOR 16),'hex')::uuid<>NEW."UserId"
              OR encode(substring(b FROM 23 FOR 16),'hex')::uuid<>NEW."AccountId"
              OR encode(substring(b FROM 39 FOR 16),'hex')::uuid<>NEW."VenueAccountId"
              OR encode(substring(b FROM 55 FOR 16),'hex')::uuid<>NEW."OperationId"
              OR encode(substring(b FROM 71 FOR 16),'hex')::uuid<>original."AttemptToken"
              OR substring(b FROM 87 FOR 16)=decode(repeat('00',16),'hex')
              OR substring(b FROM 115 FOR 32)<>sha256(original."Evidence") THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='immutable owned outcome identity required';
            END IF;
            IF EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f
              WHERE f."UserId"=NEW."UserId" AND f."AccountId"=NEW."AccountId" AND f."VenueAccountId"=NEW."VenueAccountId"
                AND f."OperationId"=NEW."OperationId" AND f."FactOrdinal" BETWEEN 1 AND 8
                AND substring(f."Evidence" FROM 87 FOR 16)=substring(b FROM 87 FOR 16)) THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='one immutable fact per original observation identity';
            END IF;
            IF tc_finance.attempt_u32_v1(b,102)<>NEW."Kind" OR tc_finance.attempt_u32_v1(b,146)<>size-150
              OR NOT((NEW."Kind"=3 AND tc_finance.attempt_u32_v1(b,106)=0 AND tc_finance.attempt_u32_v1(b,110)=0 AND size>150)
                OR (NEW."Kind"=4 AND tc_finance.attempt_u32_v1(b,106)=1 AND tc_finance.attempt_u32_v1(b,110)=0 AND size=150)
                OR (NEW."Kind"=5 AND tc_finance.attempt_u32_v1(b,106)=2 AND tc_finance.attempt_u32_v1(b,110) BETWEEN 1 AND 6 AND size=150)) THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='closed bounded outcome kind required';
            END IF;
          ELSIF NEW."FactOrdinal"=9 THEN
            IF NEW."Kind" NOT IN (6,7) OR size<>86 OR substring(b FROM 7 FOR 32)<>sha256(original."Evidence")
              OR substring(b FROM 39 FOR 16)=decode(repeat('00',16),'hex')
              OR (NEW."Kind"=6 AND substring(b FROM 1 FOR 6)<>decode('5441434e3100','hex'))
              OR (NEW."Kind"=7 AND substring(b FROM 1 FOR 6)<>decode('544145583100','hex')) THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='one reserved original safety fact required';
            END IF;
          ELSE
            -- Reserved, currently CLOSED operator slot. A future scoped admin
            -- boundary and audit grammar must be reviewed before it can open.
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='operator resolution boundary not enabled';
          END IF;
          RETURN NEW;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_fact_shape_guard_v1() FROM PUBLIC;
        CREATE TRIGGER retention_fact_shape_v1 BEFORE INSERT ON tc_finance."OperationAttemptFacts"
          FOR EACH ROW EXECUTE FUNCTION tc_finance.retention_fact_shape_guard_v1();

        CREATE FUNCTION tc_finance.retention_attempt_completion_guard_v1() RETURNS trigger
        LANGUAGE plpgsql SET search_path=pg_catalog,pg_temp AS $$
        DECLARE c tc_finance."OperationControls"%ROWTYPE; total integer; bytes bigint; starts integer; last_ordinal integer; normal_last integer;
        BEGIN
          IF TG_TABLE_NAME='AccountAuthorityHeads' THEN
            IF NOT NEW."Held" AND EXISTS(SELECT 1 FROM tc_finance."OperationControls" h
              WHERE h."UserId"=NEW."UserId" AND h."AccountId"=NEW."AccountId" AND h."VenueAccountId"=NEW."VenueAccountId"
                AND h."Namespace"=convert_to('g02.retain-protection.v1','UTF8') AND h."Status"=4) THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='UNKNOWN original requires an affected account hold';
            END IF;
            RETURN NULL;
          END IF;
          SELECT * INTO c FROM tc_finance."OperationControls" h WHERE h."UserId"=NEW."UserId"
            AND h."AccountId"=NEW."AccountId" AND h."VenueAccountId"=NEW."VenueAccountId" AND h."OperationId"=NEW."OperationId";
          IF NOT FOUND OR c."Namespace"<>convert_to('g02.retain-protection.v1','UTF8') THEN RETURN NULL; END IF;
          SELECT count(*),coalesce(sum(octet_length(f."Evidence")),0),count(*) FILTER(WHERE f."FactOrdinal"=0 AND f."Kind"=1),max(f."FactOrdinal"),
            max(f."FactOrdinal") FILTER(WHERE f."FactOrdinal"<9)
            INTO total,bytes,starts,last_ordinal,normal_last FROM tc_finance."OperationAttemptFacts" f
            WHERE f."UserId"=c."UserId" AND f."AccountId"=c."AccountId" AND f."VenueAccountId"=c."VenueAccountId" AND f."OperationId"=c."OperationId";
          IF starts<>1 OR total NOT BETWEEN 1 AND 10 OR bytes>671830
            OR NOT(total=last_ordinal+1 OR (last_ordinal=9 AND total=normal_last+2)) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='complete bounded original attempt history required';
          END IF;
          IF c."Status"=4 AND (total<2 OR NOT EXISTS(SELECT 1 FROM tc_finance."AccountAuthorityHeads" h
            WHERE h."UserId"=c."UserId" AND h."AccountId"=c."AccountId" AND h."VenueAccountId"=c."VenueAccountId" AND h."Held")) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='UNKNOWN requires immutable observation and account hold';
          END IF;
          IF c."Status" IN (2,3) AND NOT EXISTS(SELECT 1 FROM tc_finance."OperationAttemptFacts" f
            WHERE f."UserId"=c."UserId" AND f."AccountId"=c."AccountId" AND f."VenueAccountId"=c."VenueAccountId" AND f."OperationId"=c."OperationId"
              AND f."FactOrdinal" BETWEEN 1 AND 8 AND f."Kind"=CASE WHEN c."Status"=2 THEN 3 ELSE 4 END) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='terminal outcome requires original immutable evidence';
          END IF;
          IF c."Status"=2 AND NOT EXISTS(SELECT 1 FROM tc_finance."FinancialOperationReceipts" r
            JOIN tc_finance."OperationSeals" s USING("UserId","AccountId","VenueAccountId","OperationId")
            JOIN tc_finance."RetainOperationEvidence" e USING("UserId","AccountId","VenueAccountId","OperationId")
            JOIN tc_finance."OperationAttemptFacts" f USING("UserId","AccountId","VenueAccountId","OperationId")
            WHERE r."UserId"=c."UserId" AND r."AccountId"=c."AccountId" AND r."VenueAccountId"=c."VenueAccountId" AND r."OperationId"=c."OperationId"
              AND r."Namespace"=c."Namespace" AND r."OriginalKey"=c."OriginalKey" AND r."CanonicalBytes"=c."CanonicalBytes"
              AND s."Digest"=sha256(s."CanonicalWriteSet") AND s."CreatingTransaction"<>pg_current_xact_id()::text::bigint
              AND f."Kind"=3 AND f."FactOrdinal" BETWEEN 1 AND 8 AND substring(f."Evidence" FROM 151)=r."ResultBytes") THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='Committed requires a prior sealed original result matching immutable evidence';
          END IF;
          IF c."Status"=3 AND (EXISTS(SELECT 1 FROM tc_finance."FinancialOperationReceipts" r
              WHERE r."UserId"=c."UserId" AND r."AccountId"=c."AccountId" AND r."VenueAccountId"=c."VenueAccountId"
                AND (r."OperationId"=c."OperationId" OR (r."Namespace"=c."Namespace" AND r."OriginalKey"=c."OriginalKey")))
            OR EXISTS(SELECT 1 FROM tc_finance."OperationSeals" s WHERE s."UserId"=c."UserId" AND s."AccountId"=c."AccountId" AND s."VenueAccountId"=c."VenueAccountId" AND s."OperationId"=c."OperationId")
            OR EXISTS(SELECT 1 FROM tc_finance."RetainOperationEvidence" e WHERE e."UserId"=c."UserId" AND e."AccountId"=c."AccountId" AND e."VenueAccountId"=c."VenueAccountId" AND e."OperationId"=c."OperationId")) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='Aborted contradicts original financial evidence';
          END IF;
          RETURN NULL;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_attempt_completion_guard_v1() FROM PUBLIC;
        CREATE CONSTRAINT TRIGGER retention_control_completion_v1 AFTER INSERT OR UPDATE ON tc_finance."OperationControls"
          DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.retention_attempt_completion_guard_v1();
        CREATE CONSTRAINT TRIGGER retention_fact_completion_v1 AFTER INSERT ON tc_finance."OperationAttemptFacts"
          DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.retention_attempt_completion_guard_v1();
        CREATE CONSTRAINT TRIGGER retention_hold_completion_v1 AFTER UPDATE ON tc_finance."AccountAuthorityHeads"
          DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION tc_finance.retention_attempt_completion_guard_v1();
        """;
}
