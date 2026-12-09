import pathlib,subprocess,zipfile,shutil,json,datetime,hashlib,xml.etree.ElementTree as ET
N=pathlib.Path(__file__).parent;R=pathlib.Path('E:/Development/TradeCore');C=N/'candidate';C.mkdir()
files=['src/TradeCore.Api/Program.cs','src/TradeCore.Infrastructure/Persistence/ApiRuntimeConnectionGuard.cs','tests/TradeCore.UnitTests/ApiRuntimeConnectionGuardTests.cs','tests/TradeCore.IntegrationTests/ApiRuntimeSchemaPrivilegePostgresTests.cs']
p=subprocess.run(['git','archive','HEAD','--format=zip','-o',str(N/'candidate-baseline.zip')],cwd=R,capture_output=True,text=True);assert p.returncode==0
with zipfile.ZipFile(N/'candidate-baseline.zip') as z:z.extractall(C)
for path in files:shutil.copyfile(R/path,C/path)
def manifest():return {p.relative_to(C).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for p in C.rglob('*') if p.is_file() and not set(p.relative_to(C).parts).intersection({'bin','obj'})}
baseline=manifest();records=[]
dotnet='C:/Program Files/dotnet/dotnet.exe';common=['--no-restore','--disable-build-servers','-m:1','-nr:false','-p:UseSharedCompilation=false']
commands=[('restore',[dotnet,'restore','TradeCore.sln','--ignore-failed-sources','--disable-parallel'])]
for cfg in ['Debug','Release']:
 commands.append(('build-'+cfg,[dotnet,'build','TradeCore.sln','-c',cfg]+common))
 for kind,project,filter in [('offline','UnitTests','FullyQualifiedName~ApiRuntimeConnectionGuardTests'),('api','IntegrationTests','FullyQualifiedName~IdentityFlowTests|FullyQualifiedName~HealthCheckTests')]:
  name=kind+'-'+cfg;out=N/'candidate-validation'/name
  commands.append((name,[dotnet,'test',f'tests/TradeCore.{project}/TradeCore.{project}.csproj','-c',cfg,'--no-build']+common+['--filter',filter,'--logger','trx;LogFileName=candidate.trx','--results-directory',str(out/'results')]))
for name,args in commands:
 out=N/'candidate-validation'/name;out.mkdir(parents=True,exist_ok=True);start=datetime.datetime.now(datetime.timezone.utc).isoformat()
 with (out/'native.log').open('wb') as log:p=subprocess.run(args,cwd=C,stdout=log,stderr=subprocess.STDOUT)
 record=dict(args=args,cwd=str(C),utc_start=start,utc_end=datetime.datetime.now(datetime.timezone.utc).isoformat(),native_exit=p.returncode,source_drift=baseline!=manifest(),attribution='AUTHOR clean HEAD plus exactly four SEC07 files')
 (out/'command.json').write_text(json.dumps(record,indent=2)+'\n',encoding='utf-8');records.append(record)
 print(json.dumps(dict(step=name,native_exit=p.returncode,source_drift=record['source_drift'])),flush=True)
 assert p.returncode==0 and not record['source_drift'],(out/'native.log').read_text(encoding='utf-8',errors='replace')[-6000:]
 if name.startswith('build'):
  log=(out/'native.log').read_text(encoding='utf-8');assert '0 Warning(s)' in log and '0 Error(s)' in log
 if name.startswith(('offline','api')):
  ns={'t':'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'};x=ET.parse(out/'results/candidate.trx').getroot().findall('.//t:UnitTestResult',ns)
  assert len(x)==(18 if name.startswith('offline') else 2) and all(t.attrib['outcome']=='Passed' for t in x)
(N/'CANDIDATE_VERIFICATION.json').write_text(json.dumps(dict(base='161e7599e6c579c9bf0e09535d218d11934c8e88',overlay=files,source_manifest=baseline,commands=records,builds={'Debug':'native0/0warnings/0errors','Release':'native0/0warnings/0errors'},per_configuration={'unit_passed':18,'api_passed':2,'failed':0,'skipped':0},purpose='Prove publishable subset builds and API regression passes without unrelated untracked M06 work',postgres_tests_repeated=False),indent=2)+'\n',encoding='utf-8')
