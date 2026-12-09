import pathlib,json,subprocess,hashlib,datetime,os,xml.etree.ElementTree as ET
N=pathlib.Path(__file__).parent;R=pathlib.Path('E:/Development/TradeCore');D=pathlib.Path('C:/Users/Tarahan/Documents/Codex/private-tc-sec07-publish-01a25b6e/data');PG=pathlib.Path('C:/Program Files/PostgreSQL/18/bin')
def sha(p):return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
def save(n,x):(N/n).write_text(json.dumps(x,indent=2)+'\n',encoding='utf-8')
ns={'t':'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'};maps={};summary={}
for config in ['Debug','Release']:
 for kind in ['build','offline','privileges']:
  step=f'publish-{kind}-{config}';out=N/'runtime-guard-validation'/step;c=json.loads((out/'command.json').read_bytes())
  assert c['native_exit']==0 and not c['source_drift']
  assert all(sha(R/p)==h for p,h in c['source_after'].items())
  v=dict(native_exit=0,source_drift=0)
  if kind=='build':
   log=(out/'native.log').read_text(encoding='utf-8');assert '0 Warning(s)' in log and '0 Error(s)' in log;v.update(warnings=0,errors=0)
  else:
   results={x.attrib['testId']:dict(name=x.attrib['testName'],outcome=x.attrib['outcome']) for x in ET.parse(out/'results/author.trx').getroot().findall('.//t:UnitTestResult',ns)}
   expected=18 if kind=='offline' else 28
   assert len(results)==expected and all(x['outcome']=='Passed' for x in results.values())
   v.update(passed=expected,failed=0,skipped=0,actual_postgres=26 if kind=='privileges' else 0)
   maps[(kind,config)]=results
  summary[step]=v
assert all(maps[(k,'Debug')]==maps[(k,'Release')] for k in ['offline','privileges'])
acl=json.loads((N/'ACL_REPRESENTATION_RECONCILIATION.json').read_bytes());assert acl['effective_catalog_exact'] and acl['native_exit']==0
pins=json.loads((N/'disposable-pins.json').read_bytes());assert int((D/'postmaster.pid').read_text().splitlines()[0])==pins['ownedPid']
for x in json.loads((N/'disposable-public-config-manifest.json').read_bytes()):assert sha(x['path'])==x['sha256']
args=[str(PG/'pg_ctl.exe'),'-D',str(D),'-m','smart','-w','-t','30','stop'];env={k:v for k,v in os.environ.items() if not k.startswith('PG')}
p=subprocess.run(args,capture_output=True,text=True,env=env);save('normal-stop.json',dict(args=args,native_exit=p.returncode,stdout=p.stdout,stderr=p.stderr,pid=pins['ownedPid'],utc=datetime.datetime.now(datetime.timezone.utc).isoformat()));assert p.returncode==0 and not (D/'postmaster.pid').exists()
p=subprocess.run([str(PG/'pg_controldata.exe'),'-D',str(D)],capture_output=True,text=True,env=env);assert p.returncode==0
state=next(x.split(':',1)[1].strip() for x in p.stdout.splitlines() if x.startswith('Database cluster state:'));system=next(x.split(':',1)[1].strip() for x in p.stdout.splitlines() if x.startswith('Database system identifier:'))
assert state=='shut down' and system==pins['systemIdentifier']
for name in ['preserved-m06-cold-manifest.json','disposable-cold-manifest.json']:
 for x in json.loads((N/name).read_bytes()):assert sha(x['path'])==x['sha256']
entry=json.loads((N/'entry-repository-manifest.json').read_bytes());changed=[x['path'] for x in entry if sha(R/x['path'])!=x['sha256']]
assert changed==['tests/TradeCore.IntegrationTests/ApiRuntimeSchemaPrivilegePostgresTests.cs'],changed
save('AUTHOR_VERIFICATION.json',dict(attribution='AUTHOR ONLY',commands=summary,test_maps_equal=True,existing_source_changes=changed,production_guard_and_program_entry_bytes_exact=True,all_other_entry_files_exact=True,old_clusters_cold_bytes_exact=True,disposable_catalog_raw_exact=False,disposable_effective_catalog_exact=True,acl_representation_reconciliation='ACL_REPRESENTATION_RECONCILIATION.json',matrix_wrapper_exit=1,matrix_wrapper_reason='strict raw catalog comparison; six build/test commands native0',new_cluster_system=system,new_cluster_state=state,independent_acceptance='PENDING',restricted_tests_executed=False))
save('SETUP_DIAGNOSTIC.json',dict(first_attempt='FileExistsError preserving already copied M06 cold manifest; before cluster creation or any database operation',resolution='Compare existing manifest exactly and record separate recheck; no evidence overwritten',test_failures=0))
print(json.dumps(dict(commands=summary,maps_equal=True,effective_catalog_exact=True,raw_catalog_exact=False,server_stopped=True)))
