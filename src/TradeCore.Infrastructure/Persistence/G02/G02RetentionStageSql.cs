namespace TradeCore.Infrastructure.Persistence.G02;

// Prospective exact zero-delta retention template. Not installed or granted by any
// existing migration. Host authentication/pure evaluation remains a separate boundary.
internal static class G02RetentionStageSql
{
    internal const string Signature = "tc_finance.stage_retain_protection_v1(uuid,uuid,uuid,uuid,bytea,bytea,numeric,numeric,uuid,uuid,numeric,uuid,numeric,uuid,uuid,numeric,numeric,uuid,numeric,uuid,numeric,uuid,bigint,uuid,bytea,bytea,bytea,integer)";
    internal const string Install = """
        CREATE FUNCTION tc_finance.retention_work_v1(b bytea) RETURNS bigint[]
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE result bigint[]:=ARRAY[]::bigint[]; i integer; j integer; n numeric; units numeric:=0;
        BEGIN
          IF octet_length(b)<>86 OR substring(b FROM 1 FOR 6)<>decode('5457524b3100','hex') THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention work grammar rejected';
          END IF;
          FOR i IN 0..9 LOOP
            n:=0;FOR j IN REVERSE 7..0 LOOP n:=n*256+get_byte(b,6+i*8+j); END LOOP;
            IF n NOT BETWEEN 0 AND 100000 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention work component rejected'; END IF;
            result:=array_append(result,n::bigint);units:=units+n*(CASE WHEN i=6 THEN 4 ELSE 1 END);
          END LOOP;
          IF units>100000 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention cumulative work rejected'; END IF;
          RETURN result;
        END $$;

        CREATE FUNCTION tc_finance.stage_retain_protection_v1(
          owner_user uuid,owner_account uuid,owner_venue uuid,original_operation uuid,original_envelope bytea,original_command bytea,
          expected_recovery_version numeric,expected_authorization_version numeric,expected_authorization_head uuid,expected_permission_revision uuid,
          expected_account_version numeric,expected_account_head uuid,expected_writer_version numeric,expected_generation uuid,expected_grant uuid,expected_fence numeric,
          expected_lifecycle_version numeric,expected_lifecycle_head uuid,expected_parent_version numeric,expected_parent_head uuid,
          expected_reservation_version numeric,expected_reservation_head uuid,expected_dependency_version bigint,expected_dependency_head uuid,
          prepared_state bytea,prepared_result bytea,continued_work bytea,prepared_outcome integer)
        RETURNS TABLE(original_operation_id uuid,disposition integer,result_bytes bytea)
        LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,pg_temp AS $$
        DECLARE u uuid:=owner_user; a uuid:=owner_account; v uuid:=owner_venue; op uuid:=original_operation; rid uuid;
          snap jsonb; authority jsonb; after_authority jsonb; envelope jsonb; before_state bytea; expected_result bytea;
          old_event tc_finance."ReservationEvents"%ROWTYPE; old_observation uuid; event_id uuid; observation_id uuid;
          write_set bytea; original_key bytea; domain_id uuid; epoch_id uuid; profile_id uuid; profile_hash bytea;
          work bigint[]; capture bigint[]; n numeric; q integer; order_end integer; state_order_end integer;
          i integer; j integer; count_rows integer; command_time bigint; facts_tag integer; facts_end integer;
          profile_text bytea; reason bytea; expected_values numeric[]; actual_values numeric[]; expected_ids uuid[]; actual_ids uuid[];
        BEGIN
          IF u IS NULL OR a IS NULL OR v IS NULL OR op IS NULL OR original_envelope IS NULL OR original_command IS NULL
            OR prepared_state IS NULL OR prepared_result IS NULL OR continued_work IS NULL OR prepared_outcome IS NULL
            OR prepared_outcome NOT IN (1,2) THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention required input absent'; END IF;
          IF octet_length(original_command)<151 THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention complete command required'; END IF;
          rid:=tc_finance.retention_guid_from_le_v1(substring(original_command FROM 136 FOR 16));
          snap:=tc_finance.load_retention_v1(u,a,v,rid,original_envelope,original_command);
          IF (snap->>'replay')::boolean THEN
            RETURN QUERY SELECT (snap->>'operation')::uuid,2,decode(snap->>'result','base64');RETURN;
          END IF;
          IF op<>tc_finance.retention_guid_from_le_v1(substring(original_command FROM 8 FOR 16)) THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention original command operation rejected';
          END IF;
          authority:=snap->'authority';
          expected_values:=ARRAY[expected_recovery_version,expected_authorization_version,expected_account_version,expected_writer_version,
            expected_fence,expected_lifecycle_version,expected_parent_version,expected_reservation_version,expected_dependency_version::numeric];
          actual_values:=ARRAY[(authority->>'recoveryVersion')::numeric,(authority->>'authorizationVersion')::numeric,(authority->>'accountVersion')::numeric,
            (authority->>'writerVersion')::numeric,(authority->>'fence')::numeric,(snap->>'lifecycleVersion')::numeric,
            (snap->>'parentVersion')::numeric,(snap->>'reservationVersion')::numeric,(snap->>'dependencyVersion')::numeric];
          FOR i IN 1..array_length(expected_values,1) LOOP
            IF expected_values[i] IS NULL OR NOT tc_finance.exact_integer(expected_values[i]) OR expected_values[i]<0 THEN
              RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention exact authority version required';
            END IF;
            IF expected_values[i]<>actual_values[i] THEN RAISE EXCEPTION USING ERRCODE='TC003',MESSAGE='retention authority version changed'; END IF;
          END LOOP;
          expected_ids:=ARRAY[expected_authorization_head,expected_permission_revision,expected_account_head,expected_generation,expected_grant,
            expected_lifecycle_head,expected_parent_head,expected_reservation_head,expected_dependency_head];
          actual_ids:=ARRAY[(authority->>'authorizationHead')::uuid,(authority->>'permissionRevision')::uuid,(authority->>'accountHead')::uuid,
            (authority->>'generation')::uuid,(authority->>'grant')::uuid,(snap->>'lifecycleHead')::uuid,(snap->>'parentHead')::uuid,
            (snap->>'reservationHead')::uuid,(snap->>'dependencyHead')::uuid];
          FOR i IN 1..array_length(expected_ids,1) LOOP
            IF expected_ids[i] IS NULL OR expected_ids[i]='00000000-0000-0000-0000-000000000000'::uuid THEN
              RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention exact authority identity required';
            END IF;
            IF expected_ids[i]<>actual_ids[i] THEN RAISE EXCEPTION USING ERRCODE='TC003',MESSAGE='retention authority identity changed'; END IF;
          END LOOP;
          envelope:=tc_finance.retention_envelope_v1(original_envelope);
          IF (envelope->>'user')::uuid<>u OR (envelope->>'account')::uuid<>a OR (envelope->>'venue')::uuid<>v
            OR (envelope->>'parent')::uuid<>(snap->>'parent')::uuid OR (envelope->>'stage')::uuid<>(snap->>'stage')::uuid
            OR (envelope->>'epoch')::uuid<>(snap->>'epoch')::uuid OR (envelope->>'source')::uuid<>(snap->>'source')::uuid
            OR (envelope->>'signal')::uuid IS DISTINCT FROM (snap->>'signal')::uuid
            OR (envelope->>'orderGeneration')::uuid<>(snap->>'orderGeneration')::uuid
            OR decode(envelope->>'profileId','hex')<>decode(snap->>'profileTextId','base64')
            OR (envelope->>'profileVersion')::bigint<>(snap->>'profileVersion')::bigint OR envelope->>'profileHash'<>snap->>'profileHash'
            OR (envelope->'versions'->>'1')::numeric<>expected_account_version OR (envelope->'versions'->>'2')::numeric<>expected_parent_version
            OR (envelope->'versions'->>'4')::numeric<>expected_lifecycle_version OR (envelope->'versions'->>'5')::numeric<>expected_reservation_version
            OR decode(envelope->>'payload','hex')<>decode(snap->>'dependency','base64') THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention original TCWE contradicts locked financial snapshot';
          END IF;
          original_key:=tc_finance.retention_key_v1(original_envelope,u,a,v);
          before_state:=decode(snap->>'state','base64');order_end:=tc_finance.retention_order_end_v1(original_command,55);
          state_order_end:=tc_finance.retention_order_end_v1(before_state,6);
          IF substring(original_command FROM 56 FOR order_end-55)<>substring(before_state FROM 7 FOR state_order_end-6) THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention original order contradicts lifecycle';
          END IF;
          IF tc_finance.retention_integer_value_v1(original_command,order_end,512)<>expected_lifecycle_version THEN
            RAISE EXCEPTION USING ERRCODE='TC003',MESSAGE='retention command lifecycle version changed';
          END IF;
          q:=tc_finance.retention_skip_integer_v1(original_command,order_end,512);
          IF tc_finance.retention_guid_from_le_v1(substring(original_command FROM q+1 FOR 16))<>expected_lifecycle_head THEN
            RAISE EXCEPTION USING ERRCODE='TC003',MESSAGE='retention command lifecycle head changed';
          END IF;
          q:=q+16;n:=0;FOR j IN REVERSE 7..0 LOOP n:=n*256+get_byte(original_command,q+j);END LOOP;command_time:=n::bigint;q:=q+8;
          -- Receipt deadline begins 213 bytes after its original identity prefix.
          -- Compare its original 100ns ticks; no timestamptz reconstruction.
          n:=0;FOR j IN REVERSE 7..0 LOOP n:=n*256+get_byte(before_state,219+j);END LOOP;
          IF ((envelope->>'observed')::numeric+621355968000000000) IS DISTINCT FROM command_time::numeric
            OR ((envelope->>'deadline')::numeric+621355968000000000) IS DISTINCT FROM n THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention original evaluation/deadline time rejected';
          END IF;
          IF substring(original_command FROM q+1 FOR 6)<>decode('000000000001','hex') THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention mixed financial command rejected';
          END IF;
          q:=q+6;i:=tc_finance.retention_u32le_v1(original_command,q);q:=q+4;
          IF i NOT BETWEEN 1 AND 256 THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention profile identifier rejected';END IF;
          profile_text:=substring(original_command FROM q+1 FOR i);q:=q+i;
          IF profile_text<>decode(snap->>'profileTextId','base64') THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention command profile rejected';END IF;
          facts_tag:=get_byte(original_command,q);q:=q+1;
          IF facts_tag=1 THEN
            facts_end:=tc_finance.retention_order_end_v1(original_command,q);
            IF substring(original_command FROM q+1 FOR facts_end-q)<>substring(before_state FROM 7 FOR state_order_end-6) THEN
              RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention dependency original order rejected'; END IF;
            q:=facts_end;i:=tc_finance.retention_u32le_v1(original_command,q);q:=q+4;
            IF i>65536 OR substring(original_command FROM q+1 FOR i)<>decode(snap->>'dependency','base64') THEN
              RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention command dependency root rejected';END IF;q:=q+i;
          ELSIF facts_tag<>0 THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention dependency presence rejected';END IF;
          IF q+2<>octet_length(original_command) OR substring(original_command FROM q+1 FOR 2)<>decode('0000','hex') THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention financial delta or trailing command rejected'; END IF;
          IF prepared_state<>tc_finance.retention_after_state_v1(before_state,expected_lifecycle_version,expected_lifecycle_head,op,prepared_outcome=2) THEN
            RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention prepared lifecycle contradicts fixed template'; END IF;
          work:=tc_finance.retention_work_v1(continued_work);capture:=tc_finance.retention_work_v1(decode(snap->>'dependencyWork','base64'));
          FOR i IN 1..10 LOOP
            IF work[i]<capture[i] OR work[i]<(envelope->'work'->>(i-1))::bigint OR work[i]<(envelope->'work'->>(i+9))::bigint
              OR work[i]<(envelope->'work'->>(i+19))::bigint THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention continued work below original floor';END IF;
          END LOOP;
          IF work[8]<1 OR work[9]<1 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention stage/commit validation debit absent';END IF;
          expected_result:=decode('5452523100','hex')||tc_finance.retention_guid_le_v1(op)||tc_finance.retention_pack_u32_v1(prepared_outcome)
            ||tc_finance.retention_pack_integer_v1(expected_lifecycle_version+1)||tc_finance.retention_guid_le_v1(op)
            ||tc_finance.retention_pack_i64_v1(expected_dependency_version)||tc_finance.retention_guid_le_v1(expected_dependency_head);
          FOR i IN 0..3 LOOP expected_result:=expected_result||tc_finance.retention_pack_integer_v1((snap->'balances'->i->>'remaining')::numeric); END LOOP;
          expected_result:=expected_result||continued_work;
          IF prepared_result<>expected_result THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention result contradicts fixed template';END IF;
          domain_id:=(snap->>'domain')::uuid;epoch_id:=(snap->>'epoch')::uuid;profile_id:=(snap->>'profileId')::uuid;profile_hash:=decode(snap->>'profileHash','hex');
          SELECT * INTO old_event FROM tc_finance."ReservationEvents" WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v AND "ReservationId"=rid
            ORDER BY "EventVersion" DESC LIMIT 1;
          IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original event stream missing';END IF;
          SELECT d."ObservationId" INTO old_observation FROM tc_finance."DependencyObservations" d JOIN tc_finance."ReservationEvents" e
            ON (e."UserId",e."AccountId",e."VenueAccountId",e."OperationId",e."ReservationId")=(d."UserId",d."AccountId",d."VenueAccountId",d."OperationId",d."ReservationId")
            WHERE d."UserId"=u AND d."AccountId"=a AND d."VenueAccountId"=v AND d."ReservationId"=rid ORDER BY e."EventVersion" DESC LIMIT 1;
          event_id:=tc_finance.retention_member_id_v1(op,'event');observation_id:=tc_finance.retention_member_id_v1(op,'observation');
          authority:=authority||jsonb_build_object('lifecycleVersion',expected_lifecycle_version::text,'lifecycleHead',expected_lifecycle_head,
            'parentVersion',expected_parent_version::text,'parentHead',expected_parent_head,'reservationVersion',expected_reservation_version::text,
            'reservationHead',expected_reservation_head,'dependencyVersion',expected_dependency_version,'dependencyHead',expected_dependency_head);
          after_authority:=authority||jsonb_build_object('accountVersion',(expected_account_version+1)::text,'accountHead',op,
            'lifecycleVersion',(expected_lifecycle_version+1)::text,'lifecycleHead',op);
          write_set:=tc_finance.retention_write_set_v1(u,a,v,op,original_envelope,original_command,before_state,prepared_state,authority,after_authority,continued_work);
          reason:=convert_to(CASE WHEN prepared_outcome=1 THEN 'all-protection-retained' WHEN facts_tag=0 THEN 'missing-authoritative-dependencies'
            WHEN NOT (snap->>'dependencyComplete')::boolean THEN 'incomplete-coverage' ELSE 'unknown-retained' END,'UTF8');
          -- Final current authorization revalidation after all business-lock waits and
          -- bounded host/server pure checks, immediately before the first financial write.
          PERFORM 1 FROM tc_finance."AuthorizationAuthorityHeads" WHERE "PrincipalKind"=2 AND "PrincipalId"=(authority->>'principal')::uuid
            AND "ScopeKind"=2 AND "ScopeId"=a AND "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v AND "Status"=1
            AND "Version"=expected_authorization_version AND "Head"=expected_authorization_head AND "PermissionRevision"=expected_permission_revision
            AND "ExpiresUtc">clock_timestamp();
          IF NOT FOUND THEN RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='retention permission expired before financial write';END IF;
          UPDATE tc_finance."AccountAuthorityHeads" SET "Version"="Version"+1,"Head"=op,"ProducingOperation"=op,
            "Held"=prepared_outcome=2,"Cause"=CASE WHEN prepared_outcome=2 THEN convert_to('dependency-hold','UTF8') ELSE "Cause" END
            WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v AND "Version"=expected_account_version AND "Head"=expected_account_head
              AND "GenerationId"=expected_generation AND "WriterGrantId"=expected_grant AND NOT "Held";
          GET DIAGNOSTICS count_rows=ROW_COUNT;IF count_rows<>1 THEN RAISE EXCEPTION USING ERRCODE='TC003',MESSAGE='retention account CAS lost';END IF;
          UPDATE tc_finance."EntryLifecycleHeads" SET "Version"="Version"+1,"Head"=op,"CanonicalState"=prepared_state
            WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v AND "ReservationId"=rid AND "Version"=expected_lifecycle_version
              AND "Head"=expected_lifecycle_head AND "GenerationId"=expected_generation AND "WriterGrantId"=expected_grant
              AND "DependencyVersion"=expected_dependency_version AND "DependencyHead"=expected_dependency_head;
          GET DIAGNOSTICS count_rows=ROW_COUNT;IF count_rows<>1 THEN RAISE EXCEPTION USING ERRCODE='TC003',MESSAGE='retention lifecycle CAS lost';END IF;
          INSERT INTO tc_finance."FinancialOperationReceipts" ("UserId","AccountId","VenueAccountId","OperationId","Namespace","OriginalKey","Action","CanonicalBytes","Digest","Grammar","ResultBytes","ProfileId","ProfileVersion","ProfileHash","EffectCount")
            VALUES (u,a,v,op,convert_to('g02.retain-protection.v1','UTF8'),original_key,2,original_envelope,
              sha256(convert_to('TradeCore.WriterEnvelope.SHA256.v1','UTF8')||decode('00','hex')||original_envelope),convert_to('TCWE-v1','UTF8'),prepared_result,profile_id,(snap->>'profileVersion')::bigint,profile_hash,1);
          INSERT INTO tc_finance."ReservationEvents" ("UserId","AccountId","VenueAccountId","ReservationId","EventVersion","EventId","EpochId","OperationId","EffectOrdinal","PreviousVersion","PreviousHead","Head","Grammar","CanonicalEvidence","DomainId")
            VALUES (u,a,v,rid,old_event."EventVersion"+1,event_id,epoch_id,op,0,old_event."EventVersion",old_event."Head",op,convert_to('retention-zero-v1','UTF8'),original_command,domain_id);
          INSERT INTO tc_finance."ReservationEventAmounts" ("UserId","AccountId","VenueAccountId","ReservationId","EventVersion","DomainId","DimensionCode","UnitId","UnitVersion","GrantedDelta","RemainingDelta","ConsumedDelta","ReleasedDelta")
            SELECT u,a,v,rid,old_event."EventVersion"+1,domain_id,"DimensionCode","UnitId","UnitVersion",0,0,0,0 FROM tc_finance."ReservationBalances"
              WHERE "UserId"=u AND "AccountId"=a AND "VenueAccountId"=v AND "ReservationId"=rid AND "EpochId"=epoch_id;
          INSERT INTO tc_finance."OperationEffects" ("UserId","AccountId","VenueAccountId","OperationId","EffectOrdinal","Kind","ReservationId","EventVersion","BeforeHead","AfterHead")
            VALUES (u,a,v,op,0,1,rid,old_event."EventVersion"+1,old_event."Head",op);
          INSERT INTO tc_finance."DependencyObservations" ("UserId","AccountId","VenueAccountId","ReservationId","ObservationId","DependencyVersion","OperationId","PredecessorId","Status","Reason","OriginalBytes")
            VALUES (u,a,v,rid,observation_id,expected_dependency_version,op,old_observation,prepared_outcome,reason,original_command);
          INSERT INTO tc_finance."RetainOperationEvidence" ("UserId","AccountId","VenueAccountId","OperationId","OriginalCommand","BeforeState","AfterState","FinalWork")
            VALUES (u,a,v,op,original_command,before_state,prepared_state,continued_work);
          INSERT INTO tc_finance."SecurityAuditEvents" ("AuditEventId","ActorKind","ActorId","UserId","AccountId","VenueAccountId","OperationId","Kind","Evidence","ObservedUtc")
            VALUES (tc_finance.retention_member_id_v1(op,'audit'),2,(authority->>'principal')::uuid,u,a,v,op,1,prepared_result,
              '0001-01-01Z'::timestamptz+(command_time/864000000000)*interval '1 day'
                +(mod(command_time,864000000000)/10)*interval '1 microsecond');
          INSERT INTO tc_finance."FinancialOutbox" ("UserId","AccountId","VenueAccountId","MessageId","OperationId","EventKind","EventOrdinal","Payload")
            VALUES (u,a,v,tc_finance.retention_member_id_v1(op,'outbox'),op,2,0,prepared_result);
          INSERT INTO tc_finance."OperationSeals" ("UserId","AccountId","VenueAccountId","OperationId","EffectCount","CanonicalWriteSet","Digest")
            VALUES (u,a,v,op,1,write_set,sha256(write_set));
          RETURN QUERY SELECT op,1,prepared_result;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_work_v1(bytea),
          tc_finance.stage_retain_protection_v1(uuid,uuid,uuid,uuid,bytea,bytea,numeric,numeric,uuid,uuid,numeric,uuid,numeric,uuid,uuid,numeric,numeric,uuid,numeric,uuid,numeric,uuid,bigint,uuid,bytea,bytea,bytea,integer) FROM PUBLIC;
        """;
}
