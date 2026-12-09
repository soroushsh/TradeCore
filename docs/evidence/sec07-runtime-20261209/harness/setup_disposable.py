import pathlib,json,subprocess,hashlib,datetime,os,socket
N=pathlib.Path(__file__).parent;D=pathlib.Path('C:/Users/Tarahan/Documents/Codex/private-tc-sec07-publish-01a25b6e');DATA=D/'data'
OLD=pathlib.Path('C:/Users/Tarahan/Documents/Codex/2026-12-07/tradecore-pg-m06-01a24d51');CERT=OLD/'certificates';PG=pathlib.Path('C:/Program Files/PostgreSQL/18/bin')
def sha(p):return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
def save(n,x):(N/n).open('x',encoding='utf-8').write(json.dumps(x,indent=2)+'\n')
def now():return datetime.datetime.now(datetime.timezone.utc).isoformat()
assert not D.exists() and not (OLD/'data/postmaster.pid').exists()
for address in ['127.0.0.1','::1']:
 with socket.socket(socket.AF_INET6 if ':' in address else socket.AF_INET) as s:assert s.connect_ex((address,55436))!=0
baseline=[dict(path=str(p),sha256=sha(p),bytes=p.stat().st_size) for p in (OLD/'data').rglob('*') if p.is_file()]
assert baseline==json.loads((N/'preserved-m06-cold-manifest.json').read_bytes())
save('preserved-m06-rechecked-before-setup.json',dict(files=len(baseline),exact=True))
binary=json.loads(pathlib.Path('C:/Users/Tarahan/Documents/Codex/2026-12-08/tradecore-m06-application/isolation/binary-manifest.json').read_bytes())
for x in binary:assert sha(x['path'])==x['sha256']
secrets=json.loads((pathlib.Path(os.environ['APPDATA'])/'Microsoft/UserSecrets/tradecore-m06-isolated-01a24d51/secrets.json').read_text(encoding='utf-8-sig'))
def password(role):return secrets['TradeCore:Phase5:IsolatedM06:Credentials:'+role]
D.mkdir();(D/'bootstrap-password').write_text(password('tradecore_m06_bootstrap'),encoding='utf-8')
env={k:v for k,v in os.environ.items() if not k.startswith('PG')}
args=[str(PG/'initdb.exe'),'-D',str(DATA),'-U','tradecore_m06_bootstrap','--pwfile='+str(D/'bootstrap-password'),'--encoding=UTF8','--locale=C','--auth-local=reject','--auth-host=scram-sha-256']
p=subprocess.run(args,capture_output=True,text=True,env=env);save('initdb.json',dict(args=args,utc=now(),native_exit=p.returncode,stdout=p.stdout,stderr=p.stderr));assert p.returncode==0
with (DATA/'postgresql.conf').open('a',encoding='utf-8') as out:out.write(f"\nlisten_addresses='127.0.0.1,::1'\nport=55436\nssl=on\nssl_cert_file='{CERT.as_posix()}/server.crt'\nssl_key_file='{CERT.as_posix()}/server.key'\nssl_ca_file='{CERT.as_posix()}/ca.crt'\nssl_min_protocol_version='TLSv1.2'\npassword_encryption='scram-sha-256'\nfsync=on\nfull_page_writes=on\nsynchronous_commit=on\nlog_statement='none'\nlog_min_error_statement='panic'\n")
roles=['tradecore_m06_bootstrap','tradecore_paper_test_runner','tradecore_financial_test_service']
(DATA/'pg_hba.conf').write_text('\n'.join('hostssl all '+','.join(roles)+' '+a+' scram-sha-256 clientcert=verify-full' for a in ['127.0.0.1/32','::1/128'])+'\nhost all all 0.0.0.0/0 reject\nhost all all ::0/0 reject\n',encoding='utf-8')
control=subprocess.run([str(PG/'pg_controldata.exe'),'-D',str(DATA)],capture_output=True,text=True,env=env);assert control.returncode==0
system=next(x.split(':',1)[1].strip() for x in control.stdout.splitlines() if x.startswith('Database system identifier:'));assert system!='7716663408440891312'
args=[str(PG/'pg_ctl.exe'),'-D',str(DATA),'-l',str(N/'server.log'),'-w','-t','30','start']
with (N/'start.stdout').open('xb') as out,(N/'start.stderr').open('xb') as err:p=subprocess.run(args,env=env,stdout=out,stderr=err)
save('start.json',dict(args=args,native_exit=p.returncode,utc=now(),system_identifier=system,private_data_directory=str(DATA)));assert p.returncode==0
passfile=D/'psql-passfile';passfile.write_text('localhost:55436:*:tradecore_m06_bootstrap:'+password('tradecore_m06_bootstrap').replace('\\','\\\\').replace(':','\\:')+'\n',encoding='utf-8')
env.update(PGHOST='localhost',PGPORT='55436',PGDATABASE='postgres',PGUSER='tradecore_m06_bootstrap',PGPASSFILE=str(passfile),PGSSLMODE='verify-full',PGSSLROOTCERT=str(CERT/'ca.crt'),PGSSLCERT=str(CERT/'tradecore_m06_bootstrap.crt'),PGSSLKEY=str(CERT/'tradecore_m06_bootstrap.key'),PGREQUIREAUTH='scram-sha-256',PGGSSENCMODE='disable',PGOPTIONS='-c search_path=pg_catalog',PGCONNECT_TIMEOUT='5')
def query(sql):
 p=subprocess.run([str(PG/'psql.exe'),'-X','-A','-t','-v','ON_ERROR_STOP=1'],input=sql,capture_output=True,text=True,env=env)
 assert p.returncode==0,'Fresh disposable setup failed; details retained only in private cluster log (credentials not exported)'
 return p.stdout
guard=f"DO $$ BEGIN IF (SELECT system_identifier::text FROM pg_control_system()) <> '{system}' OR current_setting('data_directory') <> '{DATA.as_posix()}' OR inet_server_port()<>55436 OR current_setting('server_version_num')<>'180007' OR session_user<>'tradecore_m06_bootstrap' OR NOT (SELECT ssl FROM pg_stat_ssl WHERE pid=pg_backend_pid()) THEN RAISE EXCEPTION 'Disposable identity mismatch'; END IF; END $$;"
query(guard)
setup='\n'.join("CREATE ROLE "+r+" LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS PASSWORD '"+password(r).replace("'","''")+"';" for r in roles[1:])
query(guard+'\n'+setup+'\nCREATE ROLE tc_sec07_privileges NOLOGIN; GRANT tc_sec07_privileges TO tradecore_financial_test_service WITH ADMIN FALSE, INHERIT TRUE, SET TRUE; CREATE DATABASE tc_sec07_r2 TEMPLATE template0;')
env['PGDATABASE']='tc_sec07_r2'
query(guard+'\nREVOKE ALL ON DATABASE tc_sec07_r2 FROM PUBLIC; GRANT CONNECT ON DATABASE tc_sec07_r2 TO tradecore_paper_test_runner,tradecore_financial_test_service; REVOKE CREATE ON SCHEMA public FROM PUBLIC; GRANT EXECUTE ON FUNCTION pg_catalog.pg_control_system() TO tradecore_paper_test_runner,tradecore_financial_test_service;')
oid=int(query(guard+"\nSELECT oid FROM pg_database WHERE datname=current_database();").strip().splitlines()[-1])
pins=dict(run='SEC07-publish-01a25b6e',systemIdentifier=system,database='tc_sec07_r2',databaseOid=oid,port=55436,dataDirectory=DATA.as_posix(),serverVersion='180007',certificateDirectory=CERT.as_posix(),userSecretsId='tradecore-m06-isolated-01a24d51',ownedPid=int((DATA/'postmaster.pid').read_text().splitlines()[0]),created_utc=now(),purpose='Fresh disposable SEC07 privilege-only regressions; no financial schema/data or M06 experiment')
save('disposable-pins.json',pins);save('disposable-public-config-manifest.json',[dict(path=str(p),sha256=sha(p)) for p in [DATA/'postgresql.conf',DATA/'pg_hba.conf',DATA/'PG_VERSION',CERT/'server.crt',CERT/'ca.crt']]+binary)
print(json.dumps(pins))
