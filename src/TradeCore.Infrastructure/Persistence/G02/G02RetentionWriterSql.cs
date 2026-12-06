namespace TradeCore.Infrastructure.Persistence.G02;

// M05 work in progress. This source is not installed/granted by the companion migration.
// The controlled writer and its caller-transaction tests must be completed before use.
internal static class G02RetentionWriterSql
{
    internal const string ReadBoundary = """
        CREATE FUNCTION tc_finance.retention_key_v1(e bytea,u uuid,a uuid,v uuid) RETURNS bytea
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE n bigint; k bigint; p integer;
        BEGIN
          IF octet_length(e) NOT BETWEEN 80 AND 1048576 OR substring(e FROM 1 FOR 6)<>decode('544357450001','hex')
            OR substring(e FROM 7 FOR 2)<>decode('0101','hex') OR substring(e FROM 25 FOR 2)<>decode('0101','hex')
            OR substring(e FROM 43 FOR 2)<>decode('0101','hex')
            OR encode(substring(e FROM 9 FOR 16),'hex')::uuid<>u
            OR encode(substring(e FROM 27 FOR 16),'hex')::uuid<>a
            OR encode(substring(e FROM 45 FOR 16),'hex')::uuid<>v
            OR substring(e FROM 61 FOR 2)<>decode('0201','hex') THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention envelope prefix rejected';
          END IF;
          n:=get_byte(e,62)::bigint*16777216+get_byte(e,63)::bigint*65536+get_byte(e,64)::bigint*256+get_byte(e,65);
          IF n NOT BETWEEN 1 AND 256 OR octet_length(e)<n+78
            OR substring(e FROM 67 FOR n::integer)<>convert_to('g02.retain-protection.v1','UTF8') THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention namespace rejected';
          END IF;
          p:=66+n::integer;
          IF substring(e FROM p+1 FOR 2)<>decode('0201','hex') THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention key rejected'; END IF;
          k:=get_byte(e,p+2)::bigint*16777216+get_byte(e,p+3)::bigint*65536+get_byte(e,p+4)::bigint*256+get_byte(e,p+5);
          IF k NOT BETWEEN 1 AND 256 OR octet_length(e)<p+12+k
            OR substring(e FROM p+7+k::integer FOR 6)<>decode('080100000002','hex') THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention action or key rejected';
          END IF;
          RETURN substring(e FROM p+7 FOR k::integer);
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_key_v1(bytea,uuid,uuid,uuid) FROM PUBLIC;

        CREATE FUNCTION tc_finance.retention_authority_v1(u uuid,a uuid,v uuid) RETURNS jsonb
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE b tc_finance."ServiceAccountBindings"%ROWTYPE; discovery uuid;
          recovery tc_finance."RecoveryAuthorityHead"%ROWTYPE; auth tc_finance."AuthorizationAuthorityHeads"%ROWTYPE;
          global_gate tc_finance."GlobalAuthorityHeads"%ROWTYPE; user_gate tc_finance."UserAuthorityHeads"%ROWTYPE;
          writer_head tc_finance."WriterAuthorityHeads"%ROWTYPE; grant_row tc_finance."WriterGrants"%ROWTYPE;
          account tc_finance."AccountAuthorityHeads"%ROWTYPE; runtime_role oid; login_safe boolean;
        BEGIN
          IF current_database()<>'tradecore_paper_test' OR session_user<>'tradecore_financial_test_service'
            OR current_setting('transaction_isolation')<>'serializable' OR current_setting('transaction_read_only')<>'off' THEN
            RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='retention execution identity or transaction rejected';
          END IF;
          SELECT oid INTO runtime_role FROM pg_catalog.pg_roles WHERE rolname='tradecore_financial_test_runtime';
          IF runtime_role IS NULL THEN RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='retention runtime authority absent'; END IF;
          SELECT rolcanlogin AND NOT (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls)
            INTO login_safe FROM pg_catalog.pg_roles WHERE rolname=session_user;
          IF login_safe IS DISTINCT FROM TRUE OR NOT pg_catalog.pg_has_role(session_user::regrole::oid,runtime_role,'MEMBER')
            OR pg_catalog.has_database_privilege(session_user,current_database(),'CREATE,TEMP')
            OR EXISTS (SELECT 1 FROM pg_catalog.pg_namespace n WHERE n.nspname IN ('public','tc_finance')
              AND pg_catalog.has_schema_privilege(session_user,n.oid,'CREATE'))
            OR EXISTS (SELECT 1 FROM pg_catalog.pg_database WHERE datdba=session_user::regrole::oid)
            OR EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
              WHERE c.relowner=session_user::regrole::oid AND n.nspname IN ('public','tc_finance'))
            OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
              WHERE n.nspname IN ('public','tc_finance') AND (p.proowner=session_user::regrole::oid
                OR pg_catalog.pg_has_role(session_user::regrole::oid,p.proowner,'MEMBER')))
            OR EXISTS (SELECT 1 FROM pg_catalog.pg_roles r WHERE r.rolname IN ('tradecore_paper_test_owner',
              'tradecore_paper_ledger_owner','tradecore_paper_test_migrator','tradecore_financial_admin','tradecore_financial_recovery')
              AND pg_catalog.pg_has_role(session_user::regrole::oid,r.oid,'MEMBER'))
            OR EXISTS (SELECT 1 FROM pg_catalog.pg_roles r WHERE r.oid<>session_user::regrole::oid
              AND pg_catalog.pg_has_role(session_user::regrole::oid,r.oid,'MEMBER')
              AND (r.rolsuper OR r.rolcreatedb OR r.rolcreaterole OR r.rolreplication OR r.rolbypassrls
                OR EXISTS (SELECT 1 FROM pg_catalog.pg_database d WHERE d.datdba=r.oid)
                OR EXISTS (SELECT 1 FROM pg_catalog.pg_namespace n WHERE n.nspowner=r.oid AND n.nspname NOT LIKE 'pg_%')
                OR EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
                  WHERE c.relowner=r.oid AND n.nspname IN ('public','tc_finance'))))
            OR EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
              WHERE n.nspname='tc_finance' AND c.relkind='r'
                AND (pg_catalog.has_table_privilege(session_user,c.oid,'SELECT,INSERT,UPDATE,DELETE,TRUNCATE,TRIGGER,REFERENCES')
                  OR pg_catalog.has_any_column_privilege(session_user,c.oid,'SELECT,INSERT,UPDATE,REFERENCES'))) THEN
            RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='retention runtime role separation rejected';
          END IF;
          -- Discovery supplies only the lock key. It is rechecked under rank-one locks.
          SELECT "DeploymentId" INTO discovery FROM tc_finance."ServiceAccountBindings"
            WHERE "DatabaseLogin"=session_user::name AND "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v;
          IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='retention owned binding absent'; END IF;
          SELECT * INTO recovery FROM tc_finance."RecoveryAuthorityHead" WHERE "DeploymentId"=discovery FOR SHARE;
          IF NOT FOUND OR recovery."Held" THEN RAISE EXCEPTION USING ERRCODE='TC005',MESSAGE='retention recovery gate rejected'; END IF;
          SELECT * INTO b FROM tc_finance."ServiceAccountBindings" WHERE "DatabaseLogin"=session_user::name
            AND "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v FOR SHARE;
          IF NOT FOUND OR NOT b."Enabled" THEN RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='retention owned binding denied'; END IF;
          IF b."DeploymentId"<>discovery THEN RAISE EXCEPTION USING ERRCODE='TC003',MESSAGE='retention lock discovery changed'; END IF;
          SELECT * INTO auth FROM tc_finance."AuthorizationAuthorityHeads" WHERE "PrincipalKind"=2 AND "PrincipalId"=b."PrincipalId"
            AND "ScopeKind"=2 AND "ScopeId"=a AND "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v FOR SHARE;
          IF NOT FOUND OR auth."Status"<>1 OR auth."ExpiresUtc"<=clock_timestamp() THEN
            RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='retention current permission denied';
          END IF;
          SELECT * INTO global_gate FROM tc_finance."GlobalAuthorityHeads" WHERE "AuthorityKind"=1 AND "AuthorityId"=discovery FOR SHARE;
          IF NOT FOUND OR global_gate."Held" OR global_gate."GenerationId"<>recovery."GenerationId" THEN
            RAISE EXCEPTION USING ERRCODE='TC005',MESSAGE='retention global gate rejected';
          END IF;
          SELECT * INTO user_gate FROM tc_finance."UserAuthorityHeads" WHERE "UserId"=u AND "AuthorityKind"=1 AND "AuthorityId"=u FOR SHARE;
          IF NOT FOUND OR user_gate."Held" OR user_gate."GenerationId"<>recovery."GenerationId" THEN
            RAISE EXCEPTION USING ERRCODE='TC005',MESSAGE='retention user gate rejected';
          END IF;
          PERFORM 1 FROM tc_finance."OwnedVenueBindings" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v FOR SHARE;
          IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='retention ownership rejected'; END IF;
          SELECT * INTO writer_head FROM tc_finance."WriterAuthorityHeads" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v FOR SHARE;
          IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC005',MESSAGE='retention writer absent'; END IF;
          SELECT * INTO grant_row FROM tc_finance."WriterGrants" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
            AND "WriterGrantId"=writer_head."WriterGrantId" FOR SHARE;
          IF NOT FOUND OR grant_row."GenerationId"<>recovery."GenerationId" OR grant_row."DeploymentId"<>discovery
            OR grant_row."WriterId"<>b."WriterId" THEN RAISE EXCEPTION USING ERRCODE='TC005',MESSAGE='retention writer fence rejected'; END IF;
          SELECT * INTO account FROM tc_finance."AccountAuthorityHeads" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v FOR UPDATE;
          IF NOT FOUND OR account."Held" OR account."GenerationId"<>recovery."GenerationId"
            OR account."WriterGrantId"<>grant_row."WriterGrantId" THEN RAISE EXCEPTION USING ERRCODE='TC005',MESSAGE='retention account gate rejected'; END IF;
          -- Earlier lock acquisition may have waited beyond expiry. Authorization is
          -- current at completion of this read, never leased from transaction start.
          IF auth."ExpiresUtc"<=clock_timestamp() THEN
            RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='retention permission expired during authority lock acquisition';
          END IF;
          RETURN jsonb_build_object('principal',b."PrincipalId",'deployment',discovery,'writer',b."WriterId",
            'generation',grant_row."GenerationId",'grant',grant_row."WriterGrantId",'fence',trunc(grant_row."Fence")::text,
            'recoveryVersion',trunc(recovery."Version")::text,'authorizationVersion',trunc(auth."Version")::text,
            'authorizationHead',auth."Head",'permissionRevision',auth."PermissionRevision",'authorizationExpiresUtc',auth."ExpiresUtc",
            'accountVersion',trunc(account."Version")::text,'accountHead',account."Head",'writerVersion',trunc(writer_head."Version")::text);
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_authority_v1(uuid,uuid,uuid) FROM PUBLIC;
        """;

    internal const string LockedSnapshot = """
        CREATE FUNCTION tc_finance.retention_bootstrap_operation_v1(b bytea) RETURNS uuid
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE p integer:=7; n bigint; i integer;
        BEGIN
          IF octet_length(b) BETWEEN 13 AND 65536 AND substring(b FROM 1 FOR 5)=decode('5442533200','hex') THEN
            n:=get_byte(b,5)::bigint+get_byte(b,6)::bigint*256+get_byte(b,7)::bigint*65536+get_byte(b,8)::bigint*16777216;
            IF n NOT BETWEEN 27 AND 65536 OR n+13>octet_length(b) THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original wrapper length rejected';
            END IF;
            b:=substring(b FROM 10 FOR n::integer);
          END IF;
          IF octet_length(b) NOT BETWEEN 27 AND 65536 OR substring(b FROM 1 FOR 7)<>decode('54424f4f543100','hex') THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original bootstrap grammar rejected';
          END IF;
          FOR i IN 1..3 LOOP
            IF p+4>octet_length(b) THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original bootstrap length rejected'; END IF;
            n:=get_byte(b,p)::bigint+get_byte(b,p+1)::bigint*256+get_byte(b,p+2)::bigint*65536+get_byte(b,p+3)::bigint*16777216;
            p:=p+4;
            IF n NOT BETWEEN 1 AND 65536 OR p+n>octet_length(b) THEN
              RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original bootstrap field rejected';
            END IF;
            IF i=3 THEN
              IF n<23 OR substring(b FROM p+1 FOR 7)<>decode('544c434d443100','hex') THEN
                RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original initialization rejected';
              END IF;
              RETURN tc_finance.retention_guid_from_le_v1(substring(b FROM p+8 FOR 16));
            END IF;
            p:=p+n::integer;
          END LOOP;
          RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original initialization missing';
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_bootstrap_operation_v1(bytea) FROM PUBLIC;

        CREATE FUNCTION tc_finance.retention_snapshot_body_v1(u uuid,a uuid,v uuid,rid uuid,operation uuid) RETURNS jsonb
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE authority jsonb; original_key bytea; receipt tc_finance."FinancialOperationReceipts"%ROWTYPE;
          evidence tc_finance."RetainOperationEvidence"%ROWTYPE; seal tc_finance."OperationSeals"%ROWTYPE;
          discovered_parent uuid; discovered_stage uuid; discovered_dependency bigint; discovered_head uuid;
          parent tc_finance."ParentTradeIntents"%ROWTYPE; reservation tc_finance."Reservations"%ROWTYPE;
          epoch tc_finance."ReservationEpochs"%ROWTYPE; stage tc_finance."EntryStages"%ROWTYPE;
          lifecycle tc_finance."EntryLifecycleHeads"%ROWTYPE; dependency tc_finance."DependencySnapshots"%ROWTYPE;
          profile tc_finance."CapacityProfileHistory"%ROWTYPE; balances jsonb; members jsonb; edges jsonb; buckets jsonb;
          domain tc_finance."AccountingDomains"%ROWTYPE; units jsonb; history jsonb; obligations jsonb;
          history_count integer; history_bytes bigint; missing_history integer; obligation_count integer; obligation_bytes bigint;
          bootstrap_operation uuid; bootstrap_receipts jsonb; bootstrap_events jsonb; bootstrap_amounts jsonb; bootstrap_effects jsonb;
        BEGIN
          IF u IS NULL OR a IS NULL OR v IS NULL OR rid IS NULL OR operation IS NULL
            OR u='00000000-0000-0000-0000-000000000000'::uuid OR a='00000000-0000-0000-0000-000000000000'::uuid
            OR v='00000000-0000-0000-0000-000000000000'::uuid OR rid='00000000-0000-0000-0000-000000000000'::uuid
            OR operation='00000000-0000-0000-0000-000000000000'::uuid THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention complete scope required';
          END IF;
          PERFORM tc_finance.retention_scope_v1(u,a,v,rid,operation);
          authority:=tc_finance.retention_authority_v1(u,a,v);
          -- Discover rank-four/seven keys without treating that read as authority.
          SELECT "ParentId","StageId" INTO discovered_parent,discovered_stage FROM tc_finance."Reservations"
            WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v AND "ReservationId"=rid;
          IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention reservation absent'; END IF;
          SELECT "DependencyVersion","DependencyHead" INTO discovered_dependency,discovered_head FROM tc_finance."EntryLifecycleHeads"
            WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v AND "ReservationId"=rid;
          IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention lifecycle absent'; END IF;
          SELECT * INTO parent FROM tc_finance."ParentTradeIntents" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
            AND "ParentId"=discovered_parent FOR SHARE;
          IF NOT FOUND OR parent."Mode"<>1 OR parent."LegId" IS NOT NULL THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention parent or mode rejected';
          END IF;
          SELECT * INTO reservation FROM tc_finance."Reservations" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
            AND "ReservationId"=rid FOR SHARE;
          IF NOT FOUND OR reservation."ParentId"<>discovered_parent OR reservation."StageId"<>discovered_stage THEN
            RAISE EXCEPTION USING ERRCODE='TC003',MESSAGE='retention reservation discovery changed';
          END IF;
          IF reservation."GenerationId"<>(authority->>'generation')::uuid OR reservation."WriterGrantId"<>(authority->>'grant')::uuid
            OR parent."GenerationId"<>(authority->>'generation')::uuid OR parent."WriterGrantId"<>(authority->>'grant')::uuid
            OR parent."DomainId"<>reservation."DomainId" THEN
            RAISE EXCEPTION USING ERRCODE='TC005',MESSAGE='retention projection authority rejected';
          END IF;
          SELECT * INTO epoch FROM tc_finance."ReservationEpochs" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
            AND "ReservationId"=rid AND "EpochId"=reservation."ActiveEpochId" FOR SHARE;
          IF NOT FOUND OR epoch."DomainId"<>reservation."DomainId" OR octet_length(epoch."OriginalEnvelope")>65536 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original epoch absent or oversized'; END IF;
          bootstrap_operation:=tc_finance.retention_bootstrap_operation_v1(epoch."Certificate");
          SELECT jsonb_agg(jsonb_build_object('operation',r."OperationId",'envelope',encode(r."CanonicalBytes",'base64'),
            'digest',encode(r."Digest",'hex'),'result',encode(r."ResultBytes",'base64'),
            'seal',encode(s."CanonicalWriteSet",'base64'),'sealDigest',encode(s."Digest",'hex'),'effects',r."EffectCount",
            'sealEffects',s."EffectCount",'namespace',encode(r."Namespace",'base64'),'key',encode(r."OriginalKey",'base64'),
            'action',r."Action",'grammar',encode(r."Grammar",'base64')) ORDER BY r."OperationId")
            INTO bootstrap_receipts FROM tc_finance."FinancialOperationReceipts" r JOIN tc_finance."OperationSeals" s
              ON (s."UserId",s."AccountId",s."VenueAccountId",s."OperationId")=(r."UserId",r."AccountId",r."VenueAccountId",r."OperationId")
            WHERE r."UserId"=u AND r."AccountId"=a AND r."VenueAccountId"=v
              AND r."OperationId" IN (epoch."AdmissionOperationId",bootstrap_operation)
              AND r."ProfileId"=epoch."ProfileId" AND r."ProfileVersion"=epoch."ProfileVersion" AND r."ProfileHash"=epoch."ProfileHash"
              AND octet_length(r."CanonicalBytes")<=65536 AND octet_length(r."ResultBytes")<=65536 AND octet_length(s."CanonicalWriteSet")<=65536;
          IF coalesce(jsonb_array_length(bootstrap_receipts),0)<>2 THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original bootstrap receipts or seals absent';
          END IF;
          SELECT coalesce(jsonb_agg(jsonb_build_object('version',trunc(e."EventVersion")::text,'id',e."EventId",
            'operation',e."OperationId",'epoch',e."EpochId",'ordinal',e."EffectOrdinal",'previousVersion',trunc(e."PreviousVersion")::text,
            'previousHead',e."PreviousHead",'head',e."Head",'grammar',encode(e."Grammar",'base64'),
            'evidence',encode(e."CanonicalEvidence",'base64'),'domain',e."DomainId")),'[]'::jsonb) INTO bootstrap_events
            FROM (SELECT * FROM tc_finance."ReservationEvents" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
              AND "ReservationId"=rid AND "OperationId"=epoch."AdmissionOperationId" ORDER BY "EventVersion" LIMIT 2) e;
          SELECT coalesce(jsonb_agg(jsonb_build_object('dimension',b."DimensionCode",'unit',b."UnitId",'unitVersion',b."UnitVersion",
            'domain',b."DomainId",'granted',trunc(b."GrantedDelta")::text,'remaining',trunc(b."RemainingDelta")::text,
            'consumed',trunc(b."ConsumedDelta")::text,'released',trunc(b."ReleasedDelta")::text) ORDER BY b."DimensionCode"),'[]'::jsonb) INTO bootstrap_amounts
            FROM tc_finance."ReservationEventAmounts" b WHERE b."UserId"=u AND b."AccountId"=a AND b."VenueAccountId"=v
              AND b."ReservationId"=rid AND b."EventVersion"=1;
          SELECT coalesce(jsonb_agg(jsonb_build_object('operation',e."OperationId",'ordinal',e."EffectOrdinal",'kind',e."Kind",
            'reservation',e."ReservationId",'version',trunc(e."EventVersion")::text,'before',e."BeforeHead",'after',e."AfterHead")),'[]'::jsonb) INTO bootstrap_effects
            FROM (SELECT * FROM tc_finance."OperationEffects" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
              AND "OperationId" IN (epoch."AdmissionOperationId",bootstrap_operation) ORDER BY "OperationId","EffectOrdinal" LIMIT 2) e;
          SELECT * INTO domain FROM tc_finance."AccountingDomains" WHERE "DomainId"=epoch."DomainId";
          IF NOT FOUND OR domain."ProfileId"<>epoch."ProfileId" OR domain."ProfileVersion"<>epoch."ProfileVersion" OR domain."ProfileHash"<>epoch."ProfileHash" THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original domain contradicts epoch';
          END IF;
          SELECT jsonb_agg(jsonb_build_object('dimension',d."DimensionCode",'unit',d."UnitId",'unitVersion',d."UnitVersion",
            'asset',encode(x."Asset",'base64'),'kind',x."Kind",'scale',x."Scale",'numerator',trunc(x."QuantumNumerator")::text,
            'denominator',trunc(x."QuantumDenominator")::text,'grammar',encode(x."Grammar",'base64')) ORDER BY d."DimensionCode") INTO units
            FROM tc_finance."DomainDimensions" d JOIN tc_finance."UnitDefinitions" x ON x."UnitId"=d."UnitId" AND x."UnitVersion"=d."UnitVersion"
            WHERE d."DomainId"=epoch."DomainId";
          IF coalesce(jsonb_array_length(units),0)<>4 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention complete original unit set required'; END IF;
          SELECT * INTO profile FROM tc_finance."CapacityProfileHistory" WHERE "ProfileId"=epoch."ProfileId"
            AND "ProfileVersion"=epoch."ProfileVersion" AND "ProfileHash"=epoch."ProfileHash";
          IF NOT FOUND OR octet_length(profile."CanonicalBytes")>65536 THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original profile absent or oversized';
          END IF;
          PERFORM 1 FROM tc_finance."ReservationBalances" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
            AND "ReservationId"=rid AND "EpochId"=epoch."EpochId" ORDER BY "DimensionCode" FOR SHARE;
          IF (SELECT count(*) FROM tc_finance."ReservationBalances" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
              AND "ReservationId"=rid AND "EpochId"=epoch."EpochId")<>4
            OR EXISTS (SELECT 1 FROM tc_finance."ReservationBalances" b WHERE b."UserId"=u AND b."AccountId"=a AND b."VenueAccountId"=v
              AND b."ReservationId"=rid AND b."EpochId"=epoch."EpochId" AND (b."Version"<>reservation."Version" OR b."Head"<>reservation."Head"
                OR b."ProducingOperation"<>reservation."ProducingOperation" OR b."GenerationId"<>reservation."GenerationId"
                OR b."WriterGrantId"<>reservation."WriterGrantId" OR b."DomainId"<>epoch."DomainId"
                OR NOT EXISTS (SELECT 1 FROM tc_finance."DomainDimensions" d WHERE d."DomainId"=epoch."DomainId"
                  AND d."DimensionCode"=b."DimensionCode" AND d."UnitId"=b."UnitId" AND d."UnitVersion"=b."UnitVersion"))) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention financial vectors contradict projection';
          END IF;
          SELECT jsonb_agg(jsonb_build_object('dimension',b."DimensionCode",'unit',b."UnitId",'unitVersion',b."UnitVersion",
            'granted',trunc(b."Granted")::text,'remaining',trunc(b."Remaining")::text,
            'consumed',trunc(b."Consumed")::text,'released',trunc(b."Released")::text) ORDER BY b."DimensionCode") INTO balances
            FROM tc_finance."ReservationBalances" b WHERE b."UserId"=u AND b."AccountId"=a AND b."VenueAccountId"=v
              AND b."ReservationId"=rid AND b."EpochId"=epoch."EpochId";
          SELECT * INTO dependency FROM tc_finance."DependencySnapshots" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
            AND "ReservationId"=rid AND "DependencyVersion"=discovered_dependency FOR SHARE;
          IF NOT FOUND OR dependency."LifecycleHead"<>discovered_head OR dependency."EpochId"<>epoch."EpochId"
            OR dependency."DomainId"<>epoch."DomainId" OR octet_length(dependency."CanonicalBytes")>65536 THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original dependency root rejected';
          END IF;
          SELECT * INTO receipt FROM tc_finance."FinancialOperationReceipts" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
            AND "OperationId"=dependency."OperationId";
          SELECT * INTO seal FROM tc_finance."OperationSeals" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
            AND "OperationId"=dependency."OperationId";
          IF receipt."OperationId" IS NULL OR seal."OperationId" IS NULL OR receipt."ProfileId"<>epoch."ProfileId"
            OR receipt."ProfileVersion"<>epoch."ProfileVersion" OR receipt."ProfileHash"<>epoch."ProfileHash"
            OR octet_length(receipt."CanonicalBytes")>65536 OR octet_length(seal."CanonicalWriteSet")>1048576 THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original dependency receipt or seal unavailable';
          END IF;
          IF dependency."NodeCount" NOT BETWEEN 0 AND 32 OR dependency."EdgeCount" NOT BETWEEN 0 AND 64 OR dependency."RecordCount" NOT BETWEEN 0 AND 128
            OR (SELECT count(*) FROM tc_finance."DependencyMembers" m WHERE m."UserId"=u AND m."AccountId"=a AND m."VenueAccountId"=v
              AND m."ReservationId"=rid AND m."DependencyVersion"=discovered_dependency)<>dependency."NodeCount"
            OR (SELECT count(*) FROM tc_finance."DependencyEdges" m WHERE m."UserId"=u AND m."AccountId"=a AND m."VenueAccountId"=v
              AND m."ReservationId"=rid AND m."DependencyVersion"=discovered_dependency)<>dependency."EdgeCount"
            OR (SELECT count(*) FROM tc_finance."DependencyBuckets" m WHERE m."UserId"=u AND m."AccountId"=a AND m."VenueAccountId"=v
              AND m."ReservationId"=rid AND m."DependencyVersion"=discovered_dependency)<>4*dependency."NodeCount"
            OR (SELECT coalesce(sum(octet_length(m."CanonicalContent")),0) FROM tc_finance."DependencyMembers" m
              WHERE m."UserId"=u AND m."AccountId"=a AND m."VenueAccountId"=v AND m."ReservationId"=rid AND m."DependencyVersion"=discovered_dependency)>65536 THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention dependency membership contradicts root';
          END IF;
          -- The historical protection FK contains UserId but not AccountId. A
          -- retained link must still name this account and its exact owned position.
          IF EXISTS (SELECT 1 FROM tc_finance."DependencyMembers" m WHERE m."UserId"=u AND m."AccountId"=a AND m."VenueAccountId"=v
              AND m."ReservationId"=rid AND m."DependencyVersion"=discovered_dependency AND m."ProtectionId" IS NOT NULL
              AND NOT EXISTS (SELECT 1 FROM public."PaperProtections" p WHERE p."UserId"=u AND p."AccountId"=a
                AND p."Id"=m."ProtectionId" AND p."PositionId"=m."PositionId")) THEN
            RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='retention protection link ownership rejected';
          END IF;
          SELECT coalesce(jsonb_agg(jsonb_build_object('id',encode(m."MemberId",'base64'),'order',m."OrderId",'generation',m."OrderGeneration",
            'state',m."State",'purpose',m."Purpose",'position',m."PositionId",'protection',m."ProtectionId",'obligation',m."ObligationId",
            'canonical',encode(m."CanonicalContent",'base64')) ORDER BY m."MemberId"),'[]'::jsonb) INTO members
            FROM tc_finance."DependencyMembers" m WHERE m."UserId"=u AND m."AccountId"=a AND m."VenueAccountId"=v
              AND m."ReservationId"=rid AND m."DependencyVersion"=discovered_dependency;
          SELECT coalesce(jsonb_agg(jsonb_build_object('ordinal',m."EdgeOrdinal",'from',encode(m."FromMemberId",'base64'),'to',encode(m."ToMemberId",'base64'))
            ORDER BY m."EdgeOrdinal"),'[]'::jsonb) INTO edges FROM tc_finance."DependencyEdges" m
            WHERE m."UserId"=u AND m."AccountId"=a AND m."VenueAccountId"=v AND m."ReservationId"=rid AND m."DependencyVersion"=discovered_dependency;
          SELECT coalesce(jsonb_agg(jsonb_build_object('bucket',encode(m."BucketId",'base64'),'dimension',m."DimensionCode",'unit',m."UnitId",
            'unitVersion',m."UnitVersion",'amount',trunc(m."Amount")::text) ORDER BY m."BucketId",m."DimensionCode"),'[]'::jsonb) INTO buckets
            FROM tc_finance."DependencyBuckets" m WHERE m."UserId"=u AND m."AccountId"=a AND m."VenueAccountId"=v
              AND m."ReservationId"=rid AND m."DependencyVersion"=discovered_dependency;
          SELECT * INTO stage FROM tc_finance."EntryStages" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
            AND "ParentId"=discovered_parent AND "StageId"=discovered_stage FOR SHARE;
          IF NOT FOUND OR octet_length(stage."ValidatedReceipt")>65536 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original admission rejected'; END IF;
          SELECT * INTO lifecycle FROM tc_finance."EntryLifecycleHeads" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
            AND "ReservationId"=rid FOR UPDATE;
          IF NOT FOUND OR lifecycle."DependencyVersion"<>discovered_dependency OR lifecycle."DependencyHead"<>discovered_head THEN
            RAISE EXCEPTION USING ERRCODE='TC003',MESSAGE='retention lifecycle discovery changed';
          END IF;
          IF lifecycle."GenerationId"<>(authority->>'generation')::uuid OR lifecycle."WriterGrantId"<>(authority->>'grant')::uuid
            OR stage."GenerationId"<>(authority->>'generation')::uuid OR stage."WriterGrantId"<>(authority->>'grant')::uuid THEN
            RAISE EXCEPTION USING ERRCODE='TC005',MESSAGE='retention lifecycle authority rejected';
          END IF;
          -- Receipt history is immutable and scoped through the indexed reservation
          -- event stream, never discovered by scanning opaque command payloads.
          SELECT count(*),coalesce(sum(x.bytes),0),count(*) FILTER (WHERE x.bytes IS NULL) INTO history_count,history_bytes,missing_history FROM (
            SELECT octet_length(h."OriginalCommand")+octet_length(h."BeforeState")+octet_length(h."AfterState")+
              octet_length(h."FinalWork")+octet_length(r."CanonicalBytes")+octet_length(r."ResultBytes")+octet_length(s."CanonicalWriteSet")
              +CASE WHEN d."LifecycleHead" IS NULL THEN NULL ELSE 0 END AS bytes
            FROM tc_finance."ReservationEvents" e JOIN tc_finance."RetainOperationEvidence" h
              ON (h."UserId",h."AccountId",h."VenueAccountId",h."OperationId")=(e."UserId",e."AccountId",e."VenueAccountId",e."OperationId")
            LEFT JOIN tc_finance."FinancialOperationReceipts" r ON (r."UserId",r."AccountId",r."VenueAccountId",r."OperationId")=(h."UserId",h."AccountId",h."VenueAccountId",h."OperationId")
            LEFT JOIN tc_finance."OperationSeals" s ON (s."UserId",s."AccountId",s."VenueAccountId",s."OperationId")=(h."UserId",h."AccountId",h."VenueAccountId",h."OperationId")
            LEFT JOIN tc_finance."DependencyObservations" o ON (o."UserId",o."AccountId",o."VenueAccountId",o."OperationId",o."ReservationId")=(e."UserId",e."AccountId",e."VenueAccountId",e."OperationId",e."ReservationId")
            LEFT JOIN tc_finance."DependencySnapshots" d ON (d."UserId",d."AccountId",d."VenueAccountId",d."ReservationId",d."DependencyVersion")=(o."UserId",o."AccountId",o."VenueAccountId",o."ReservationId",o."DependencyVersion")
            WHERE e."UserId"=u AND e."AccountId"=a AND e."VenueAccountId"=v AND e."ReservationId"=rid ORDER BY e."EventVersion" LIMIT 129
          ) x;
          -- Initial lifecycle admission is authenticated separately from its original
          -- TBOOT1 certificate/receipt. Every later lifecycle successor has one full
          -- retention evidence member. Never fabricate a retention command at v0.
          IF history_count NOT BETWEEN 0 AND 127 OR history_count+1<>lifecycle."Version"
            OR history_bytes>1048576 OR missing_history<>0 THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention complete bounded lifecycle history required';
          END IF;
          SELECT coalesce(jsonb_agg(jsonb_build_object('operation',h."OperationId",'command',encode(h."OriginalCommand",'base64'),
            'before',encode(h."BeforeState",'base64'),'after',encode(h."AfterState",'base64'),'work',encode(h."FinalWork",'base64'),
            'envelope',encode(r."CanonicalBytes",'base64'),'result',encode(r."ResultBytes",'base64'),'seal',encode(s."CanonicalWriteSet",'base64'),
            'dependencyVersion',o."DependencyVersion",'dependencyHead',d."LifecycleHead",'dependency',encode(d."CanonicalBytes",'base64')) ORDER BY e."EventVersion"),'[]'::jsonb) INTO history
            FROM tc_finance."ReservationEvents" e JOIN tc_finance."RetainOperationEvidence" h
              ON (h."UserId",h."AccountId",h."VenueAccountId",h."OperationId")=(e."UserId",e."AccountId",e."VenueAccountId",e."OperationId")
            LEFT JOIN tc_finance."FinancialOperationReceipts" r ON (r."UserId",r."AccountId",r."VenueAccountId",r."OperationId")=(h."UserId",h."AccountId",h."VenueAccountId",h."OperationId")
            LEFT JOIN tc_finance."OperationSeals" s ON (s."UserId",s."AccountId",s."VenueAccountId",s."OperationId")=(h."UserId",h."AccountId",h."VenueAccountId",h."OperationId")
            LEFT JOIN tc_finance."DependencyObservations" o ON (o."UserId",o."AccountId",o."VenueAccountId",o."OperationId",o."ReservationId")=(e."UserId",e."AccountId",e."VenueAccountId",e."OperationId",e."ReservationId")
            LEFT JOIN tc_finance."DependencySnapshots" d ON (d."UserId",d."AccountId",d."VenueAccountId",d."ReservationId",d."DependencyVersion")=(o."UserId",o."AccountId",o."VenueAccountId",o."ReservationId",o."DependencyVersion")
            WHERE e."UserId"=u AND e."AccountId"=a AND e."VenueAccountId"=v AND e."ReservationId"=rid;
          PERFORM 1 FROM tc_finance."ProtectedCloseObligations" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
            AND "ReservationId"=rid ORDER BY "ObligationId" LIMIT 129 FOR SHARE;
          SELECT count(*),coalesce(sum(x.bytes),0) INTO obligation_count,obligation_bytes FROM (SELECT octet_length("Certificate")+octet_length("RetainedVector") AS bytes FROM tc_finance."ProtectedCloseObligations" WHERE "UserId"=u AND "AccountId"=a
            AND "VenueAccountId"=v AND "ReservationId"=rid LIMIT 129) x;
          IF obligation_count>128 OR obligation_bytes>65536 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention obligation set bound exceeded'; END IF;
          IF EXISTS (SELECT 1 FROM tc_finance."ProtectedCloseObligations" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
              AND "ReservationId"=rid AND ("EpochId"<>epoch."EpochId" OR "GenerationId"<>(authority->>'generation')::uuid
                OR "WriterGrantId"<>(authority->>'grant')::uuid)) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention obligation contradicts original epoch';
          END IF;
          IF EXISTS (SELECT 1 FROM tc_finance."ProtectedCloseObligations" o WHERE o."UserId"=u AND o."AccountId"=a AND o."VenueAccountId"=v
              AND o."ReservationId"=rid AND o."ProtectionId" IS NOT NULL
              AND NOT EXISTS (SELECT 1 FROM public."PaperProtections" p WHERE p."UserId"=u AND p."AccountId"=a
                AND p."Id"=o."ProtectionId" AND p."PositionId"=o."PositionId")) THEN
            RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='retention obligation protection ownership rejected';
          END IF;
          SELECT coalesce(jsonb_agg(jsonb_build_object('id',"ObligationId",'parent',"ParentId",'stage',"StageId",'position',"PositionId",'protection',"ProtectionId",
            'dependencyId',encode("DependencyId",'base64'),'certificate',encode("Certificate",'base64'),'status',"Status",'retained',encode("RetainedVector",'base64'),
            'version',trunc("Version")::text,'head',"Head",'operation',"ProducingOperation",'reservation',"ReservationId",'epoch',"EpochId",
            'generation',"GenerationId",'grant',"WriterGrantId") ORDER BY "ObligationId"),'[]'::jsonb) INTO obligations
            FROM tc_finance."ProtectedCloseObligations" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v AND "ReservationId"=rid;
          RETURN jsonb_build_object('authority',authority,'replay',false,'parent',parent."ParentId",'stage',stage."StageId",
            'parentVersion',trunc(parent."Version")::text,'parentHead',parent."Head",'source',parent."SourceId",'signal',parent."SignalId",
            'instrument',parent."InstrumentId",'direction',parent."Direction",'epoch',epoch."EpochId",'domain',epoch."DomainId",
            'profileId',epoch."ProfileId",'profileVersion',epoch."ProfileVersion",'profileHash',encode(epoch."ProfileHash",'hex'),
            'profileTextId',encode(profile."TextualId",'base64'),'profile',encode(profile."CanonicalBytes",'base64'),
            'reservationVersion',trunc(reservation."Version")::text,'reservationHead',reservation."Head",'balances',balances,
            'lifecycleVersion',trunc(lifecycle."Version")::text,'lifecycleHead',lifecycle."Head",'order',lifecycle."OrderId",
            'orderGeneration',lifecycle."OrderGeneration",'state',encode(lifecycle."CanonicalState",'base64'),
            'admission',encode(stage."ValidatedReceipt",'base64'),'originalEnvelope',encode(epoch."OriginalEnvelope",'base64'),
            'admissionOperation',epoch."AdmissionOperationId",'dependencyVersion',dependency."DependencyVersion",'dependencyHead',dependency."LifecycleHead",
            'dependencyComplete',dependency."Complete",'dependencyRecords',dependency."RecordCount",'dependency',encode(dependency."CanonicalBytes",'base64'),
            'members',members,'edges',edges,'buckets',buckets)
            ||jsonb_build_object('domainKind',domain."Kind",'units',units,'history',history,'obligations',obligations,
              'dependencyWork',encode(dependency."WorkBytes",'base64'),'dependencyOperation',dependency."OperationId",
              'dependencyEnvelope',encode(receipt."CanonicalBytes",'base64'),'dependencySeal',encode(seal."CanonicalWriteSet",'base64'),
              'bootstrap',encode(epoch."Certificate",'base64'),'bootstrapReceipts',bootstrap_receipts)
            ||jsonb_build_object('configurationRevision',parent."ConfigurationRevision",
              'parentOperation',parent."ProducingOperation",'initialRisk',trunc(parent."InitialRisk")::text,
              'lifetimeGrantedRisk',trunc(parent."LifetimeGrantedRisk")::text,'reservationOperation',reservation."ProducingOperation",
              'stageVersion',trunc(stage."Version")::text,'stageHead',stage."Head",'stageOperation',stage."ProducingOperation",
              'stageOrdinal',stage."Ordinal",'allocationRevision',stage."AllocationRevision",
              'filledQuantity',trunc(stage."FilledQuantity")::text,'pendingQuantity',trunc(stage."PendingQuantity")::text,
              'plannedQuantity',trunc(stage."PlannedQuantity")::text,
              'receivedUtc',stage."ReceivedUtc",'deadlineUtc',stage."DeadlineUtc",
              'bootstrapEvents',bootstrap_events,'bootstrapAmounts',bootstrap_amounts,'bootstrapEffects',bootstrap_effects);
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_snapshot_body_v1(uuid,uuid,uuid,uuid,uuid) FROM PUBLIC;
        CREATE FUNCTION tc_finance.load_retention_v1(u uuid,a uuid,v uuid,rid uuid,envelope bytea,command bytea) RETURNS jsonb
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE authority jsonb; original_key bytea; receipt tc_finance."FinancialOperationReceipts"%ROWTYPE;
          evidence tc_finance."RetainOperationEvidence"%ROWTYPE; seal tc_finance."OperationSeals"%ROWTYPE;
          discovered_parent uuid; discovered_stage uuid; discovered_dependency bigint; discovered_head uuid;
          parent tc_finance."ParentTradeIntents"%ROWTYPE; reservation tc_finance."Reservations"%ROWTYPE;
          epoch tc_finance."ReservationEpochs"%ROWTYPE; stage tc_finance."EntryStages"%ROWTYPE;
          lifecycle tc_finance."EntryLifecycleHeads"%ROWTYPE; dependency tc_finance."DependencySnapshots"%ROWTYPE;
          profile tc_finance."CapacityProfileHistory"%ROWTYPE; balances jsonb; members jsonb; edges jsonb; buckets jsonb;
          operation uuid; consume_id uuid; release_id uuid;
        BEGIN
          IF command IS NULL OR octet_length(command) NOT BETWEEN 200 AND 65536
            OR substring(command FROM 1 FOR 7)<>decode('544c434d443100','hex') THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention original command required';
          END IF;
          operation:=tc_finance.retention_guid_from_le_v1(substring(command FROM 8 FOR 16));
          consume_id:=tc_finance.retention_guid_from_le_v1(substring(command FROM 24 FOR 16));
          release_id:=tc_finance.retention_guid_from_le_v1(substring(command FROM 40 FOR 16));
          IF operation='00000000-0000-0000-0000-000000000000'::uuid OR consume_id='00000000-0000-0000-0000-000000000000'::uuid
            OR release_id='00000000-0000-0000-0000-000000000000'::uuid OR operation=consume_id OR operation=release_id OR consume_id=release_id
            OR tc_finance.retention_guid_from_le_v1(substring(command FROM 56 FOR 16))<>u
            OR tc_finance.retention_guid_from_le_v1(substring(command FROM 72 FOR 16))<>a
            OR tc_finance.retention_guid_from_le_v1(substring(command FROM 88 FOR 16))<>v
            OR tc_finance.retention_guid_from_le_v1(substring(command FROM 136 FOR 16))<>rid THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention complete-command identity rejected';
          END IF;
          original_key:=tc_finance.retention_key_v1(envelope,u,a,v);
          IF original_key IS NULL THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention envelope required'; END IF;
          PERFORM tc_finance.retention_scope_v1(u,a,v,rid,operation);
          authority:=tc_finance.retention_authority_v1(u,a,v);
          SELECT * INTO receipt FROM tc_finance."FinancialOperationReceipts" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
            AND "Namespace"=convert_to('g02.retain-protection.v1','UTF8') AND "OriginalKey"=original_key;
          IF FOUND THEN
            SELECT * INTO evidence FROM tc_finance."RetainOperationEvidence" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
              AND "OperationId"=receipt."OperationId";
            IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='23514',MESSAGE='original retention evidence contradicts receipt'; END IF;
            IF receipt."CanonicalBytes"<>envelope OR evidence."OriginalCommand"<>command THEN
              RAISE EXCEPTION USING ERRCODE='TC002',MESSAGE='retention original payload conflict';
            END IF;
            SELECT * INTO seal FROM tc_finance."OperationSeals" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v
              AND "OperationId"=receipt."OperationId";
            IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='23514',MESSAGE='original retention seal contradicts receipt'; END IF;
            RETURN jsonb_build_object('authority',authority,'replay',true,'sameTransaction',seal."CreatingTransaction"=pg_current_xact_id()::text::bigint,
              'operation',receipt."OperationId",'result',encode(receipt."ResultBytes",'base64'),
              'before',encode(evidence."BeforeState",'base64'),'after',encode(evidence."AfterState",'base64'),
              'work',encode(evidence."FinalWork",'base64'),'seal',encode(seal."CanonicalWriteSet",'base64'),
              'sealDigest',encode(seal."Digest",'hex'));
          END IF;
          RETURN tc_finance.retention_snapshot_body_v1(u,a,v,rid,operation);
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.load_retention_v1(uuid,uuid,uuid,uuid,bytea,bytea) FROM PUBLIC;
        CREATE FUNCTION tc_finance.capture_retention_v1(u uuid,a uuid,v uuid,rid uuid,operation uuid) RETURNS jsonb
        LANGUAGE sql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
          SELECT tc_finance.retention_snapshot_body_v1(u,a,v,rid,operation)
        $$;
        REVOKE ALL ON FUNCTION tc_finance.capture_retention_v1(uuid,uuid,uuid,uuid,uuid) FROM PUBLIC;
        """;
}
