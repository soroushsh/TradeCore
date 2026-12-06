namespace TradeCore.Infrastructure.Persistence.G02;

// Prospective M05 server-side companion primitives. No grants or installed migration yet.
internal static class G02RetentionBinarySql
{
    internal const string Install = """
        CREATE FUNCTION tc_finance.retention_scope_v1(u uuid,a uuid,v uuid,rid uuid,operation uuid) RETURNS void
        LANGUAGE plpgsql STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE b bytea:=uuid_send(u)||uuid_send(a)||uuid_send(v)||uuid_send(rid)||uuid_send(operation);
          i integer; slot integer; raw bigint; signed_value integer; dbid oid;
        BEGIN
          SELECT oid INTO dbid FROM pg_catalog.pg_database WHERE datname=current_database();
          -- Twenty exact UUID components bind one owned reservation/operation per caller
          -- transaction. These locks are scope consistency, never authentication. There is
          -- no hashing/collision-based identity and no mutable caller GUC to forge/reset.
          FOR i IN 0..19 LOOP
            slot:=1413698048+i;
            raw:=get_byte(b,4*i)::bigint*16777216+get_byte(b,4*i+1)::bigint*65536+get_byte(b,4*i+2)::bigint*256+get_byte(b,4*i+3);
            IF EXISTS (SELECT 1 FROM pg_catalog.pg_locks l WHERE l.locktype='advisory' AND l.pid=pg_backend_pid()
              AND l.database=dbid AND l.classid=slot::oid AND l.objsubid=2 AND l.objid<>raw::oid) THEN
              RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='one owned reservation and operation per caller transaction';
            END IF;
            signed_value:=(CASE WHEN raw>=2147483648 THEN raw-4294967296 ELSE raw END)::integer;
            PERFORM pg_catalog.pg_advisory_xact_lock(slot,signed_value);
          END LOOP;
        END $$;
        CREATE FUNCTION tc_finance.retention_guid_le_v1(x uuid) RETURNS bytea
        LANGUAGE sql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
          SELECT substring(uuid_send(x) FROM 4 FOR 1)||substring(uuid_send(x) FROM 3 FOR 1)||substring(uuid_send(x) FROM 2 FOR 1)||substring(uuid_send(x) FROM 1 FOR 1)
            ||substring(uuid_send(x) FROM 6 FOR 1)||substring(uuid_send(x) FROM 5 FOR 1)||substring(uuid_send(x) FROM 8 FOR 1)||substring(uuid_send(x) FROM 7 FOR 1)
            ||substring(uuid_send(x) FROM 9 FOR 8)
        $$;
        CREATE FUNCTION tc_finance.retention_guid_from_le_v1(x bytea) RETURNS uuid
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        BEGIN
          IF octet_length(x)<>16 THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention UUID length rejected'; END IF;
          RETURN encode(substring(x FROM 4 FOR 1)||substring(x FROM 3 FOR 1)||substring(x FROM 2 FOR 1)||substring(x FROM 1 FOR 1)
            ||substring(x FROM 6 FOR 1)||substring(x FROM 5 FOR 1)||substring(x FROM 8 FOR 1)||substring(x FROM 7 FOR 1)||substring(x FROM 9 FOR 8),'hex')::uuid;
        END $$;
        CREATE FUNCTION tc_finance.retention_u32le_v1(b bytea,p integer) RETURNS integer
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE n bigint;
        BEGIN
          IF p<0 OR p>octet_length(b)-4 THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention truncated length'; END IF;
          n:=get_byte(b,p)::bigint+get_byte(b,p+1)::bigint*256+get_byte(b,p+2)::bigint*65536+get_byte(b,p+3)::bigint*16777216;
          IF n>1048576 THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention length bound rejected'; END IF;
          RETURN n::integer;
        END $$;
        CREATE FUNCTION tc_finance.retention_pack_u32_v1(n integer) RETURNS bytea
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE b bytea;
        BEGIN
          IF n NOT BETWEEN 0 AND 1048576 THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention length bound rejected'; END IF;
          b:=int4send(n); RETURN substring(b FROM 4 FOR 1)||substring(b FROM 3 FOR 1)||substring(b FROM 2 FOR 1)||substring(b FROM 1 FOR 1);
        END $$;
        CREATE FUNCTION tc_finance.retention_pack_i64_v1(n bigint) RETURNS bytea
        LANGUAGE sql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
          SELECT substring(int8send(n) FROM 8 FOR 1)||substring(int8send(n) FROM 7 FOR 1)||substring(int8send(n) FROM 6 FOR 1)||substring(int8send(n) FROM 5 FOR 1)
            ||substring(int8send(n) FROM 4 FOR 1)||substring(int8send(n) FROM 3 FOR 1)||substring(int8send(n) FROM 2 FOR 1)||substring(int8send(n) FROM 1 FOR 1)
        $$;
        CREATE FUNCTION tc_finance.retention_pack_integer_v1(n numeric) RETURNS bytea
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE value numeric:=n; b bytea:=''::bytea; digit integer;
        BEGIN
          IF NOT tc_finance.exact_integer(n) OR n<0 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention nonnegative exact integer required'; END IF;
          LOOP
            digit:=mod(value,256)::integer; b:=b||set_byte(decode('00','hex'),0,digit); value:=div(value,256);
            EXIT WHEN value=0;
            IF octet_length(b)>8192 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention integer bound rejected'; END IF;
          END LOOP;
          IF get_byte(b,octet_length(b)-1)>=128 THEN b:=b||decode('00','hex'); END IF;
          RETURN tc_finance.retention_pack_u32_v1(octet_length(b))||b;
        END $$;
        CREATE FUNCTION tc_finance.retention_integer_value_v1(b bytea,p integer,maximum integer) RETURNS numeric
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE n integer:=tc_finance.retention_u32le_v1(b,p); result numeric:=0; i integer;
        BEGIN
          IF n<1 OR n>maximum OR p+4+n>octet_length(b) OR get_byte(b,p+3+n)>=128
            OR (n>1 AND get_byte(b,p+3+n)=0 AND get_byte(b,p+2+n)<128) THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention canonical nonnegative integer rejected';
          END IF;
          FOR i IN REVERSE n-1..0 LOOP result:=result*256+get_byte(b,p+4+i); END LOOP;
          IF NOT tc_finance.exact_integer(result) THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention integer bound rejected'; END IF;
          RETURN result;
        END $$;
        CREATE FUNCTION tc_finance.retention_skip_integer_v1(b bytea,p integer,maximum integer) RETURNS integer
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE n integer:=tc_finance.retention_u32le_v1(b,p);
        BEGIN
          IF n<1 OR n>maximum OR p+4+n>octet_length(b) THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention integer frame rejected'; END IF;
          RETURN p+4+n;
        END $$;
        CREATE FUNCTION tc_finance.retention_receipt_end_v1(b bytea,p integer) RETURNS integer
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE q integer; tag integer;
        BEGIN
          IF p<0 OR p+227>octet_length(b) OR get_byte(b,p+152)<>0 THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention original receipt frame rejected';
          END IF;
          tag:=get_byte(b,p+225); IF tag NOT IN (0,1) THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention null tag rejected'; END IF;
          q:=p+226+8*tag;
          IF q>=octet_length(b) THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention receipt truncated'; END IF;
          tag:=get_byte(b,q); IF tag NOT IN (0,1) THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention null tag rejected'; END IF;
          q:=q+1+8*tag; IF q>octet_length(b) THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention receipt truncated'; END IF;
          RETURN q;
        END $$;
        CREATE FUNCTION tc_finance.retention_order_end_v1(b bytea,p integer) RETURNS integer
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE q integer:=tc_finance.retention_receipt_end_v1(b,p); n integer;
        BEGIN
          n:=tc_finance.retention_u32le_v1(b,q+36);
          IF n<>64 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original profile hash frame rejected'; END IF;
          RETURN tc_finance.retention_skip_integer_v1(b,q+40+n+32,8193);
        END $$;
        CREATE FUNCTION tc_finance.retention_unused_end_v1(b bytea,p integer) RETURNS integer
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE q integer:=tc_finance.retention_order_end_v1(b,p)+32; i integer;
        BEGIN
          FOR i IN 1..8 LOOP q:=tc_finance.retention_skip_integer_v1(b,q,8193); END LOOP; RETURN q;
        END $$;
        CREATE FUNCTION tc_finance.retention_reconciliation_offset_v1(b bytea) RETURNS integer
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE q integer; n integer; i integer; j integer; c integer; tag integer;
        BEGIN
          IF octet_length(b)>1048576 OR substring(b FROM 1 FOR 6)<>decode('54434c533100','hex') THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention lifecycle grammar rejected';
          END IF;
          q:=tc_finance.retention_order_end_v1(b,6); q:=tc_finance.retention_skip_integer_v1(b,q,512)+16;
          q:=tc_finance.retention_receipt_end_v1(b,q)+13;
          n:=tc_finance.retention_u32le_v1(b,q); q:=q+4; IF n>128 THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention history count rejected'; END IF;
          FOR i IN 1..n LOOP q:=tc_finance.retention_order_end_v1(b,q)+24; q:=tc_finance.retention_skip_integer_v1(b,q,8193)+24; END LOOP;
          n:=tc_finance.retention_u32le_v1(b,q); q:=q+4; IF n>128 THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention history count rejected'; END IF;
          FOR i IN 1..n LOOP
            q:=tc_finance.retention_order_end_v1(b,q)+16; q:=tc_finance.retention_skip_integer_v1(b,q,8193)+16;
            FOR j IN 1..4 LOOP q:=tc_finance.retention_skip_integer_v1(b,q,8193); END LOOP;
          END LOOP;
          n:=tc_finance.retention_u32le_v1(b,q); q:=q+4; IF n>128 THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention history count rejected'; END IF;
          FOR i IN 1..n LOOP
            q:=tc_finance.retention_order_end_v1(b,q)+52; q:=tc_finance.retention_skip_integer_v1(b,q,8193); q:=tc_finance.retention_skip_integer_v1(b,q,8193);
            c:=tc_finance.retention_u32le_v1(b,q); IF c>128 THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention fill count rejected'; END IF; q:=q+4+16*c;
          END LOOP;
          IF q>=octet_length(b) THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention lifecycle truncated'; END IF;
          tag:=get_byte(b,q); q:=q+1; IF tag NOT IN (0,1) THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention null tag rejected'; END IF;
          IF tag=1 THEN q:=tc_finance.retention_unused_end_v1(b,q); END IF;
          q:=q+4;
          IF q+2>octet_length(b) OR get_byte(b,q) NOT IN (0,1) OR get_byte(b,q+1) NOT IN (0,1) THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention lifecycle hold flags rejected';
          END IF;
          RETURN q;
        END $$;
        CREATE FUNCTION tc_finance.retention_after_state_v1(b bytea,expected_version numeric,expected_head uuid,operation uuid,held boolean) RETURNS bytea
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE p integer:=tc_finance.retention_order_end_v1(b,6); q integer; rec integer; version_bytes bytea; result bytea;
        BEGIN
          rec:=tc_finance.retention_reconciliation_offset_v1(b); q:=tc_finance.retention_skip_integer_v1(b,p,512);
          IF tc_finance.retention_integer_value_v1(b,p,512)<>expected_version
            OR tc_finance.retention_guid_from_le_v1(substring(b FROM q+1 FOR 16))<>expected_head THEN
            RAISE EXCEPTION USING ERRCODE='TC003',MESSAGE='retention encoded lifecycle contradicts head';
          END IF;
          version_bytes:=tc_finance.retention_pack_integer_v1(expected_version+1);
          IF octet_length(version_bytes)>516 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention successor version exhausted'; END IF;
          result:=substring(b FROM 1 FOR p)||version_bytes||tc_finance.retention_guid_le_v1(operation)||substring(b FROM q+17);
          rec:=rec+octet_length(version_bytes)-(q-p);
          IF held THEN result:=set_byte(result,rec,1); END IF;
          RETURN result;
        END $$;
        CREATE FUNCTION tc_finance.retention_member_id_v1(operation uuid,member_role text) RETURNS uuid
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE b bytea;
        BEGIN
          IF member_role NOT IN ('event','observation','audit','outbox') THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention member role rejected'; END IF;
          b:=substring(sha256(convert_to('TradeCore.RetainMember.v1','UTF8')||decode('00','hex')||uuid_send(operation)||convert_to(member_role,'UTF8')) FROM 1 FOR 16);
          b:=set_byte(b,6,(get_byte(b,6)&15)|128); b:=set_byte(b,8,(get_byte(b,8)&63)|128); RETURN encode(b,'hex')::uuid;
        END $$;
        CREATE FUNCTION tc_finance.retention_authority_bytes_v1(a jsonb) RETURNS bytea
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE result bytea:=''::bytea; field text; n numeric; g uuid; part bytea;
        BEGIN
          FOREACH field IN ARRAY ARRAY['recoveryVersion','authorizationVersion','authorizationHead','permissionRevision',
            'accountVersion','accountHead','writerVersion','lifecycleVersion','lifecycleHead','parentVersion','parentHead',
            'reservationVersion','reservationHead','dependencyVersion','dependencyHead'] LOOP
            IF NOT a ? field OR a->>field IS NULL THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention authority field absent'; END IF;
            IF field IN ('authorizationHead','permissionRevision','accountHead','lifecycleHead','parentHead','reservationHead','dependencyHead') THEN
              g:=(a->>field)::uuid;
              IF g='00000000-0000-0000-0000-000000000000'::uuid THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention authority UUID absent'; END IF;
              part:=tc_finance.retention_guid_le_v1(g);
            ELSIF field='dependencyVersion' THEN
              IF (a->>field)::bigint<=0 THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention dependency revision rejected'; END IF;
              part:=tc_finance.retention_pack_i64_v1((a->>field)::bigint);
            ELSE
              n:=(a->>field)::numeric; part:=tc_finance.retention_pack_integer_v1(n);
              IF octet_length(part)>516 THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention authority version bound'; END IF;
            END IF;
            result:=result||part;
          END LOOP;
          RETURN result;
        END $$;
        CREATE FUNCTION tc_finance.retention_write_set_v1(u uuid,a uuid,v uuid,operation uuid,envelope bytea,command bytea,
          before_state bytea,after_state bytea,before_authority jsonb,after_authority jsonb,work bytea) RETURNS bytea
        LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
        DECLARE result bytea; part bytea; event_id uuid; member_id uuid; kind integer; ordinal integer;
          kinds integer[]:=ARRAY[1,2,3,3,3,3,4,5,6,7,8,9]; i integer; j integer; component bigint; units bigint:=0;
        BEGIN
          IF u='00000000-0000-0000-0000-000000000000'::uuid OR a='00000000-0000-0000-0000-000000000000'::uuid
            OR v='00000000-0000-0000-0000-000000000000'::uuid OR operation='00000000-0000-0000-0000-000000000000'::uuid
            OR octet_length(envelope) NOT BETWEEN 6 AND 1048576 OR octet_length(command) NOT BETWEEN 7 AND 65536
            OR octet_length(before_state) NOT BETWEEN 6 AND 1048576 OR octet_length(after_state) NOT BETWEEN 6 AND 1048576
            OR octet_length(work)<>86 OR substring(work FROM 1 FOR 6)<>convert_to('TWRK1','UTF8')||decode('00','hex') THEN
            RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention write-set bound rejected';
          END IF;
          FOR i IN 0..9 LOOP
            component:=0;
            FOR j IN REVERSE 7..0 LOOP
              -- The original component ceiling means all high five bytes are zero.
              IF j>=3 AND get_byte(work,6+8*i+j)<>0 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention work rejected'; END IF;
              component:=component*256+get_byte(work,6+8*i+j);
            END LOOP;
            IF component>100000 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention work rejected'; END IF;
            units:=units+component*(CASE WHEN i=6 THEN 4 ELSE 1 END);
          END LOOP;
          IF units>100000 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention work rejected'; END IF;
          result:=convert_to('TRW1','UTF8')||decode('00','hex')||tc_finance.retention_guid_le_v1(u)||tc_finance.retention_guid_le_v1(a)
            ||tc_finance.retention_guid_le_v1(v)||tc_finance.retention_guid_le_v1(operation);
          FOREACH part IN ARRAY ARRAY[envelope,command,before_state,after_state] LOOP result:=result||tc_finance.retention_pack_u32_v1(octet_length(part))||part; END LOOP;
          result:=result||tc_finance.retention_authority_bytes_v1(before_authority)||tc_finance.retention_authority_bytes_v1(after_authority)||tc_finance.retention_pack_u32_v1(12);
          event_id:=tc_finance.retention_member_id_v1(operation,'event');
          FOR i IN 1..12 LOOP
            kind:=kinds[i]; ordinal:=CASE WHEN i BETWEEN 3 AND 6 THEN i-2 ELSE 0 END;
            member_id:=CASE WHEN kind IN (2,3) THEN event_id WHEN kind=5 THEN tc_finance.retention_member_id_v1(operation,'observation')
              WHEN kind=7 THEN tc_finance.retention_member_id_v1(operation,'audit') WHEN kind=8 THEN tc_finance.retention_member_id_v1(operation,'outbox') ELSE operation END;
            result:=result||tc_finance.retention_pack_u32_v1(kind)||tc_finance.retention_guid_le_v1(member_id)||tc_finance.retention_pack_u32_v1(ordinal);
          END LOOP;
          result:=result||work;
          IF octet_length(result)>1048576 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention whole-set bound rejected'; END IF;
          RETURN result;
        END $$;
        REVOKE ALL ON FUNCTION tc_finance.retention_authority_bytes_v1(jsonb),
          tc_finance.retention_write_set_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,bytea,jsonb,jsonb,bytea) FROM PUBLIC;
        REVOKE ALL ON FUNCTION tc_finance.retention_scope_v1(uuid,uuid,uuid,uuid,uuid),
          tc_finance.retention_guid_le_v1(uuid),tc_finance.retention_guid_from_le_v1(bytea),
          tc_finance.retention_u32le_v1(bytea,integer),tc_finance.retention_pack_u32_v1(integer),tc_finance.retention_pack_i64_v1(bigint),
          tc_finance.retention_pack_integer_v1(numeric),tc_finance.retention_integer_value_v1(bytea,integer,integer),
          tc_finance.retention_skip_integer_v1(bytea,integer,integer),tc_finance.retention_receipt_end_v1(bytea,integer),
          tc_finance.retention_order_end_v1(bytea,integer),tc_finance.retention_unused_end_v1(bytea,integer),
          tc_finance.retention_reconciliation_offset_v1(bytea),tc_finance.retention_after_state_v1(bytea,numeric,uuid,uuid,boolean),
          tc_finance.retention_member_id_v1(uuid,text) FROM PUBLIC;
        """;
}
