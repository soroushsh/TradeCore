namespace TradeCore.Infrastructure.Persistence.G02;

// Prospective bounded parser for the selected TCWE retention variant. The accepted
// original grammar stays byte-for-byte unchanged. No installation or runtime grant.
internal static class G02RetentionEnvelopeSql
{
    internal const string Install = """
        CREATE FUNCTION tc_finance.retention_be_v1(b bytea,p integer,n integer) RETURNS numeric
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
        REVOKE ALL ON FUNCTION tc_finance.retention_be_v1(bytea,integer,integer),tc_finance.retention_envelope_v1(bytea) FROM PUBLIC;
        """;
}
