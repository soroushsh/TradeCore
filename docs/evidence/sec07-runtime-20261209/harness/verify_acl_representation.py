import pathlib,json,subprocess,datetime,os,copy
N=pathlib.Path(__file__).parent;P=json.loads((N/'disposable-pins.json').read_bytes());C=pathlib.Path(P['certificateDirectory']);D=pathlib.Path(P['dataDirectory']).parent
env={k:v for k,v in os.environ.items() if not k.startswith('PG')};env.update(PGHOST='localhost',PGPORT='55436',PGDATABASE='tc_sec07_r2',PGUSER='tradecore_m06_bootstrap',PGPASSFILE=str(D/'psql-passfile'),PGSSLMODE='verify-full',PGSSLROOTCERT=str(C/'ca.crt'),PGSSLCERT=str(C/'tradecore_m06_bootstrap.crt'),PGSSLKEY=str(C/'tradecore_m06_bootstrap.key'),PGREQUIREAUTH='scram-sha-256',PGGSSENCMODE='disable',PGCONNECT_TIMEOUT='5')
sql=f"""BEGIN ISOLATION LEVEL SERIALIZABLE READ ONLY;
SELECT (SELECT system_identifier::text FROM pg_catalog.pg_control_system())='{P['systemIdentifier']}'
 AND current_setting('data_directory')='{P['dataDirectory']}' AND current_database()='tc_sec07_r2'
 AND pg_catalog.inet_server_port()=55436 AND session_user='tradecore_m06_bootstrap'
 AND (SELECT ssl FROM pg_catalog.pg_stat_ssl WHERE pid=pg_catalog.pg_backend_pid());
SELECT json_agg(json_build_object('name',nspname,'default_acl',pg_catalog.acldefault('n',nspowner),'stored_equals_default',nspacl=pg_catalog.acldefault('n',nspowner)) ORDER BY oid) FROM pg_catalog.pg_namespace;
COMMIT;"""
args=['C:/Program Files/PostgreSQL/18/bin/psql.exe','-X','-A','-t','-v','ON_ERROR_STOP=1'];p=subprocess.run(args,input=sql,capture_output=True,text=True,env=env);assert p.returncode==0
assert p.stdout.splitlines()[1]=='t'
defaults=json.loads(next(l for l in p.stdout.splitlines() if l.startswith('[')))
before=json.loads((N/'audit-before/catalog.json').read_bytes());after=json.loads((N/'audit-after/catalog.json').read_bytes());raw_before=copy.deepcopy(before)
diff=[]
for b,a in zip(before['schemas'],after['schemas']):
 if b!=a:
  assert b['nspname']==a['nspname']=='pg_toast' and b['nspacl'] is None
  d=next(x for x in defaults if x['name']==b['nspname']);assert d['stored_equals_default'] and a['nspacl']==d['default_acl']
  diff.append(dict(schema=b['nspname'],before=None,after=a['nspacl'],meaning='PostgreSQL materialized default owner ACL after GRANT/REVOKE; no effective privilege change'))
  b['nspacl']=d['default_acl']
assert before==after and len(diff)==1
record=dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),args=args,native_exit=p.returncode,sql=sql,stdout=p.stdout,stderr=p.stderr,raw_catalog_exact=False,effective_catalog_exact=True,only_raw_differences=diff,prior_audit_failure_preserved=True,no_direct_catalog_update=True,no_test_rerun=True)
(N/'ACL_REPRESENTATION_RECONCILIATION.json').write_text(json.dumps(record,indent=2)+'\n',encoding='utf-8');print(json.dumps(dict(raw_catalog_exact=False,effective_catalog_exact=True,only_difference='pg_toast null ACL materialized as acldefault')))
