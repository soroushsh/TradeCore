START TRANSACTION;
SET LOCAL ROLE tradecore_paper_ledger_owner;
SET LOCAL search_path=pg_catalog,pg_temp;
SET LOCAL lock_timeout='2s';
SET LOCAL statement_timeout='60s';
SELECT pg_catalog.pg_advisory_xact_lock(741620241204);
DO $$ BEGIN
  IF current_database()<>'tradecore_paper_test' OR session_user<>'tradecore_paper_test_migrator'
    OR current_user<>'tradecore_paper_ledger_owner'
    OR ARRAY(SELECT "MigrationId"::text FROM tc_finance."__G02MigrationsHistory" ORDER BY "MigrationId")<>
      ARRAY['20261203233133_G02FinancialFoundation','20261203235806_G02SealedMembershipClosure',
        '20261204004832_G02OriginalMemberTransaction','20261204015950_G02RetentionCompanions']
    OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
      WHERE n.nspname='tc_finance' AND (p.proname LIKE 'retention_%' OR p.proname IN
        ('capture_retention_v1','load_retention_v1','stage_retain_protection_v1'))) THEN
    RAISE EXCEPTION 'retention writer migration prerequisite or identity rejected';
  END IF;
END $$;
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
  tc_finance.retention_member_id_v1(uuid,text) FROM PUBLIC;CREATE FUNCTION tc_finance.retention_be_v1(b bytea,p integer,n integer) RETURNS numeric
LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
DECLARE value numeric:=0; i integer;
BEGIN
  IF n NOT BETWEEN 1 AND 512 OR p<0 OR p+n>octet_length(b) THEN
    RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention bounded big-endian scalar rejected';
  END IF;
  FOR i IN 0..n-1 LOOP value:=value*256+get_byte(b,p+i); END LOOP;
  RETURN value;
END $$;

CREATE FUNCTION tc_finance.retention_envelope_v1(b bytea) RETURNS jsonb
LANGUAGE plpgsql IMMUTABLE STRICT SET search_path=pg_catalog,pg_temp AS $$
DECLARE p integer:=6; i integer; j integer; k integer; n integer; tag integer; presence integer; value numeric;
  item_end integer; kind integer; previous_kind integer:=0; work bigint[]:=ARRAY[]::bigint[];
  fields text[]:=ARRAY['user','account','venue','namespace','key','action','source','signal','fill','orderGeneration',
    'sourceRevision','parent','stage','position','mode','leg','epoch','profileId','profileVersion','profileHash',
    'versions','pinned','observed','deadline','innerGrammar','workGrammar'];
  types integer[]:=ARRAY[1,1,1,2,2,8,1,1,1,1,2,1,1,1,8,1,1,2,8,6,7,7,5,5,2,2];
  result jsonb:='{}'::jsonb; versions jsonb:='{}'::jsonb; raw bytea; payload bytea;
BEGIN
  IF octet_length(b) NOT BETWEEN 80 AND 65536 OR substring(b FROM 1 FOR 6)<>decode('544357450001','hex') THEN
    RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention bounded TCWE grammar rejected';
  END IF;
  FOR i IN 1..26 LOOP
    IF p+2>octet_length(b) THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention TCWE truncated'; END IF;
    tag:=get_byte(b,p);presence:=get_byte(b,p+1);p:=p+2;
    IF tag<>types[i] OR presence NOT IN (0,1) OR (presence=0 AND i NOT IN (8,9,11,13,14,16,24,26)) THEN
      RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention TCWE type or presence rejected';
    END IF;
    IF presence=0 THEN result:=result||jsonb_build_object(fields[i],NULL); CONTINUE; END IF;
    IF tag=1 THEN
      IF p+16>octet_length(b) OR substring(b FROM p+1 FOR 16)=decode(repeat('00',16),'hex') THEN
        RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention TCWE UUID rejected';
      END IF;
      result:=result||jsonb_build_object(fields[i],encode(substring(b FROM p+1 FOR 16),'hex')::uuid);p:=p+16;
    ELSIF tag IN (2,6) THEN
      n:=tc_finance.retention_be_v1(b,p,4)::integer;p:=p+4;
      IF n NOT BETWEEN (CASE WHEN i IN (11,26) THEN 0 ELSE 1 END) AND (CASE WHEN tag=2 THEN 256 ELSE 32 END) OR p+n>octet_length(b)
        OR (tag=6 AND n<>32) THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention TCWE text/blob bound rejected'; END IF;
      raw:=substring(b FROM p+1 FOR n);p:=p+n;
      result:=result||jsonb_build_object(fields[i],encode(raw,'hex'));
    ELSIF tag=8 THEN
      value:=tc_finance.retention_be_v1(b,p,4);p:=p+4;result:=result||jsonb_build_object(fields[i],value);
    ELSIF tag=5 THEN
      value:=tc_finance.retention_be_v1(b,p,8);
      IF get_byte(b,p)>=128 THEN value:=value-18446744073709551616; END IF;
      IF value NOT BETWEEN -621355968000000000 AND 2534023007999999999 THEN
        RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention TCWE time rejected';
      END IF;
      p:=p+8;result:=result||jsonb_build_object(fields[i],value::text);
    ELSIF tag=7 THEN
      n:=tc_finance.retention_be_v1(b,p,4)::integer;p:=p+4;
      IF (i=21 AND n<>4) OR (i=22 AND n<>0) THEN
        RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention selected version/fact set rejected';
      END IF;
      FOR j IN 1..n LOOP
        k:=tc_finance.retention_be_v1(b,p,4)::integer;p:=p+4;item_end:=p+k;
        IF k NOT BETWEEN 13 AND 524 OR item_end>octet_length(b) OR substring(b FROM p+1 FOR 2)<>decode('0801','hex') THEN
          RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention TCWE version item rejected';
        END IF;
        kind:=tc_finance.retention_be_v1(b,p+2,4)::integer;p:=p+6;
        IF kind<=previous_kind OR kind NOT IN (1,2,4,5) OR substring(b FROM p+1 FOR 2)<>decode('0301','hex') THEN
          RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention TCWE version kind rejected';
        END IF;
        previous_kind:=kind;p:=p+2;k:=tc_finance.retention_be_v1(b,p,4)::integer;p:=p+4;
        IF k NOT BETWEEN 1 AND 512 OR p+k<>item_end OR get_byte(b,p)>=128 OR
          (k>1 AND get_byte(b,p)=0 AND get_byte(b,p+1)<128) THEN
          RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention canonical version integer rejected';
        END IF;
        value:=tc_finance.retention_be_v1(b,p,k);p:=p+k;
        versions:=versions||jsonb_build_object(kind::text,value::text);
      END LOOP;
    END IF;
  END LOOP;
  FOR i IN 1..30 LOOP
    IF substring(b FROM p+1 FOR 2)<>decode('0901','hex') THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention TCWE work type rejected'; END IF;
    value:=tc_finance.retention_be_v1(b,p+2,8);p:=p+10;
    IF value NOT BETWEEN 0 AND 100000 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original work rejected'; END IF;
    work:=array_append(work,value::bigint);
  END LOOP;
  FOR i IN 0..2 LOOP
    value:=0;
    FOR j IN 1..10 LOOP value:=value+work[10*i+j]*(CASE WHEN j=7 THEN 4 ELSE 1 END); END LOOP;
    IF value>100000 THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original work limit rejected'; END IF;
  END LOOP;
  FOR j IN 1..10 LOOP
    IF work[20+j]<work[j] OR work[20+j]<work[10+j] THEN RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='retention original work floors rejected'; END IF;
  END LOOP;
  FOR i IN 1..2 LOOP
    IF substring(b FROM p+1 FOR 2)<>decode('0601','hex') THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention TCWE payload type rejected'; END IF;
    n:=tc_finance.retention_be_v1(b,p+2,4)::integer;p:=p+6;
    IF n NOT BETWEEN 1 AND (CASE WHEN i=1 THEN 65536 ELSE 32 END) OR p+n>octet_length(b) OR (i=2 AND n<>32) THEN
      RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention TCWE payload bound rejected';
    END IF;
    raw:=substring(b FROM p+1 FOR n);p:=p+n;
    IF i=1 THEN payload:=raw;
    ELSIF raw<>sha256(payload) THEN RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention TCWE payload digest rejected'; END IF;
  END LOOP;
  IF p<>octet_length(b) OR result->>'action'<>'2' OR result->>'mode'<>'1' OR result->>'stage' IS NULL
    OR result->>'fill' IS NOT NULL OR result->>'position' IS NOT NULL OR result->>'leg' IS NOT NULL
    OR result->>'workGrammar'<>encode(convert_to('PDR-W1','UTF8'),'hex') OR result->>'innerGrammar'<>encode(convert_to('PDR-S1','UTF8'),'hex') THEN
    RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='retention selected TCWE variant rejected';
  END IF;
  RETURN result||jsonb_build_object('versions',versions,'work',work,'payload',encode(payload,'hex'));
END $$;
REVOKE ALL ON FUNCTION tc_finance.retention_be_v1(bytea,integer,integer),tc_finance.retention_envelope_v1(bytea) FROM PUBLIC;CREATE FUNCTION tc_finance.retention_key_v1(e bytea,u uuid,a uuid,v uuid) RETURNS bytea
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
REVOKE ALL ON FUNCTION tc_finance.retention_authority_v1(uuid,uuid,uuid) FROM PUBLIC;CREATE FUNCTION tc_finance.retention_bootstrap_operation_v1(b bytea) RETURNS uuid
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
REVOKE ALL ON FUNCTION tc_finance.capture_retention_v1(uuid,uuid,uuid,uuid,uuid) FROM PUBLIC;CREATE FUNCTION tc_finance.retention_work_v1(b bytea) RETURNS bigint[]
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
DO $$ BEGIN
  IF EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
      CROSS JOIN pg_catalog.pg_roles r WHERE n.nspname='tc_finance'
        AND r.rolname IN ('tradecore_financial_test_runtime','tradecore_financial_test_service')
        AND pg_catalog.has_function_privilege(r.oid,p.oid,'EXECUTE'))
    OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
      WHERE n.nspname='tc_finance' AND (p.proname LIKE 'retention_%' OR p.proname IN
        ('capture_retention_v1','load_retention_v1','stage_retain_protection_v1'))
        AND (p.proowner<>'tradecore_paper_ledger_owner'::regrole::oid
          OR replace(coalesce(array_to_string(p.proconfig,';'),''),' ','')<>'search_path=pg_catalog,pg_temp'))
    OR (SELECT count(*) FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace
      WHERE n.nspname='tc_finance' AND p.proname IN ('capture_retention_v1','load_retention_v1','stage_retain_protection_v1') AND p.prosecdef)<>3 THEN
    RAISE EXCEPTION 'retention writer owner, fixed path or effective runtime-denial postcondition rejected';
  END IF;
END $$;

INSERT INTO tc_finance."__G02MigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261204195500_G02RetentionWriter', '10.0.15');

COMMIT;

