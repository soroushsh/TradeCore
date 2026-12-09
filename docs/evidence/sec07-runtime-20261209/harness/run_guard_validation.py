import sys, pathlib, subprocess, json, hashlib, datetime
R=pathlib.Path('E:/Development/TradeCore');N=pathlib.Path(__file__).parent
step=sys.argv[1];args=sys.argv[2:];out=N/'runtime-guard-validation'/step;out.mkdir(parents=True,exist_ok=False)
files=[p for d in ['src','tests'] for p in (R/d).rglob('*') if p.is_file() and not set(p.relative_to(R).parts).intersection({'bin','obj'}) and p.suffix in {'.cs','.csproj','.json','.props','.targets'}]
def manifest():return {p.relative_to(R).as_posix():hashlib.sha256(p.read_bytes()).hexdigest() for p in files}
before=manifest();start=datetime.datetime.now(datetime.timezone.utc).isoformat()
for path in files:
 target=out/'source-bytes'/path.relative_to(R);target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(path.read_bytes())
with (out/'native.log').open('wb') as log:r=subprocess.run(args,cwd=R,stdout=log,stderr=subprocess.STDOUT)
after=manifest();record={'args':args,'utc_start':start,'utc_end':datetime.datetime.now(datetime.timezone.utc).isoformat(),'native_exit':r.returncode,'source_before':before,'source_after':after,'source_drift':[k for k in before if before[k]!=after[k]],'attribution':'AUTHOR','reason':'New API runtime guard; affected build and narrowly selected new/registration regression tests only; no blocked M06 experiment'}
(out/'command.json').write_text(json.dumps(record,indent=2)+'\n',encoding='utf-8');print(json.dumps({'step':step,'exit':r.returncode,'source_drift':len(record['source_drift'])}));print((out/'native.log').read_text(encoding='utf-8',errors='replace')[-3500:]);sys.exit(r.returncode)
