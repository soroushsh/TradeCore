import pathlib,json,subprocess,datetime,os,sys,hashlib
N=pathlib.Path(__file__).parent;D=pathlib.Path('C:/Users/Tarahan/Documents/Codex/private-tc-sec07-publish-01a25b6e');PG=pathlib.Path('C:/Program Files/PostgreSQL/18/bin');p=json.loads((N/'disposable-pins.json').read_bytes());C=pathlib.Path(p['certificateDirectory'])
label=sys.argv[1];out=N/('audit-'+label);out.mkdir()
env={k:v for k,v in os.environ.items() if not k.startswith('PG')};env.update(PGHOST='localhost',PGPORT='55436',PGDATABASE='tc_sec07_r2',PGUSER='tradecore_m06_bootstrap',PGPASSFILE=str(D/'psql-passfile'),PGSSLMODE='verify-full',PGSSLROOTCERT=str(C/'ca.crt'),PGSSLCERT=str(C/'tradecore_m06_bootstrap.crt'),PGSSLKEY=str(C/'tradecore_m06_bootstrap.key'),PGREQUIREAUTH='scram-sha-256',PGGSSENCMODE='disable',PGOPTIONS='-c search_path=pg_catalog',PGCONNECT_TIMEOUT='5')
guard=f"DO $$ BEGIN IF (SELECT system_identifier::text FROM pg_control_system()) <> '{p['systemIdentifier']}' OR current_setting('data_directory') <> '{p['dataDirectory']}' OR inet_server_port()<>55436 OR current_database()<>'tc_sec07_r2' OR current_setting('server_version_num')<>'180007' OR session_user<>'tradecore_m06_bootstrap' OR current_user<>session_user OR (SELECT oid FROM pg_database WHERE datname=current_database())<>{p['databaseOid']} OR NOT (SELECT ssl FROM pg_stat_ssl WHERE pid=pg_backend_pid()) OR current_setting('fsync')<>'on' OR current_setting('full_page_writes')<>'on' OR current_setting('synchronous_commit')<>'on' THEN RAISE EXCEPTION 'Disposable identity mismatch'; END IF; END $$;"
sql='BEGIN ISOLATION LEVEL SERIALIZABLE READ ONLY;\n'+guard+"""
SELECT json_build_object(
 'system',(SELECT system_identifier::text FROM pg_control_system()),
 'database',(SELECT row_to_json(x) FROM (SELECT oid,datname,datdba,datacl FROM pg_database WHERE datname=current_database()) x),
 'roles',(SELECT json_agg(x ORDER BY x.rolname) FROM (SELECT oid,rolname,rolsuper,rolinherit,rolcreaterole,rolcreatedb,rolcanlogin,rolreplication,rolbypassrls FROM pg_roles WHERE rolname IN ('tradecore_m06_bootstrap','tradecore_paper_test_runner','tradecore_financial_test_service','tc_sec07_privileges')) x),
 'memberships',(SELECT json_agg(x ORDER BY x.member,x.roleid) FROM (SELECT roleid,member,grantor,admin_option,inherit_option,set_option FROM pg_auth_members) x),
 'schemas',(SELECT json_agg(x ORDER BY x.oid) FROM (SELECT oid,nspname,nspowner,nspacl FROM pg_namespace) x),
 'runnerDdl',(SELECT count(*) FROM pg_namespace WHERE has_schema_privilege('tradecore_paper_test_runner',oid,'CREATE')),
 'runnerMember',(SELECT count(*) FROM pg_auth_members WHERE member=(SELECT oid FROM pg_roles WHERE rolname='tradecore_paper_test_runner')),
 'runnerDatabaseDdl',has_database_privilege('tradecore_paper_test_runner',current_database(),'CREATE,TEMP'),
 'userObjects',(SELECT count(*) FROM pg_class WHERE relnamespace IN (SELECT oid FROM pg_namespace WHERE nspname NOT LIKE 'pg_%' AND nspname<>'information_schema')),
 'activeOther',(SELECT count(*) FROM pg_stat_activity WHERE pid<>pg_backend_pid() AND datname=current_database()))::text;
COMMIT;
"""
(out/'catalog.sql').write_text(sql,encoding='utf-8');args=[str(PG/'psql.exe'),'-X','-A','-t','-v','ON_ERROR_STOP=1'];r=subprocess.run(args,input=sql,capture_output=True,text=True,env=env)
(out/'command.json').write_text(json.dumps(dict(args=args,utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),native_exit=r.returncode,stdout=r.stdout,stderr=r.stderr,attribution='AUTHOR READ ONLY disposable SEC07'),indent=2));assert r.returncode==0
v=json.loads(r.stdout[r.stdout.index('{'):r.stdout.rfind('}')+1]);assert v['runnerDdl']==0 and v['runnerMember']==0 and not v['runnerDatabaseDdl'] and v['activeOther']==0 and v['userObjects']==0
(out/'catalog.json').write_text(json.dumps(v,indent=2));print(json.dumps(dict(label=label,system=v['system'],runnerDdl=v['runnerDdl'],objects=v['userObjects'],activeOther=v['activeOther'])))
if label=='after':assert v==json.loads((N/'audit-before/catalog.json').read_bytes())
for x in json.loads((N/'preserved-m06-cold-manifest.json').read_bytes()):assert hashlib.sha256(pathlib.Path(x['path']).read_bytes()).hexdigest()==x['sha256']
(out/'PRESERVATION.json').write_text(json.dumps(dict(disposable_catalog_baseline_exact=label=='after',all_preserved_m06_cold_files_exact=True,old_target_started=False)))
