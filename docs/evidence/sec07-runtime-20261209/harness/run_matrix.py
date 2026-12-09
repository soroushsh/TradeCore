import os,pathlib,subprocess,sys
N=pathlib.Path(__file__).parent
os.environ['TRADECORE_SEC07_R2_PINS']=str(N/'disposable-pins.json')
python=sys.executable;dotnet='C:/Program Files/dotnet/dotnet.exe'
subprocess.run([python,str(N/'audit_disposable.py'),'before'],check=True)
common=['--no-restore','--disable-build-servers','-m:1','-nr:false','-p:UseSharedCompilation=false']
for config in ['Debug','Release']:
 steps=[('build',[dotnet,'build','TradeCore.sln','-c',config]+common)]
 for kind,project,filter in [
  ('offline','UnitTests','FullyQualifiedName~ApiRuntimeConnectionGuardTests'),
  ('privileges','IntegrationTests','FullyQualifiedName~ApiRuntimeSchemaPrivilegePostgresTests|FullyQualifiedName~IdentityFlowTests|FullyQualifiedName~HealthCheckTests')]:
  step=f'publish-{kind}-{config}'
  args=[dotnet,'test',f'tests/TradeCore.{project}/TradeCore.{project}.csproj','-c',config,'--no-build']+common+['--filter',filter,'--logger','trx;LogFileName=author.trx','--results-directory',str(N/'runtime-guard-validation'/step/'results')]
  steps.append((kind,args))
 for kind,args in steps:
  subprocess.run([python,str(N/'run_guard_validation.py'),f'publish-{kind}-{config}']+args,check=True)
subprocess.run([python,str(N/'audit_disposable.py'),'after'],check=True)
