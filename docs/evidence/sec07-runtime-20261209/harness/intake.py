import pathlib, subprocess, json, hashlib, datetime, shutil
R=pathlib.Path('E:/Development/TradeCore'); N=pathlib.Path(__file__).parent
OLD=pathlib.Path('C:/Users/Tarahan/Documents/Codex/2026-12-09/tc-sec07-r2')
def sha(p): return hashlib.sha256(pathlib.Path(p).read_bytes()).hexdigest()
def save(n,v): (N/n).write_text(json.dumps(v,indent=2)+'\n',encoding='utf-8')
commands=[['status','--porcelain=v2','--branch'],['rev-parse','HEAD'],['branch','--show-current'],['log','--oneline','--decorate','-20','--all'],['diff','--stat'],['diff','--cached','--stat'],['ls-files','--others','--exclude-standard'],['ls-remote','origin','refs/heads/main'],['rev-list','--left-right','--count','HEAD...origin/main'],['log','--format=fuller','origin/main..HEAD']]
git=[]
for args in commands:
 p=subprocess.run(['git']+args,cwd=R,capture_output=True,text=True); assert p.returncode==0
 git.append(dict(args=['git']+args,native_exit=p.returncode,stdout=p.stdout,stderr=p.stderr))
save('git-intake.json',git)
assert git[1]['stdout'].strip()=='161e7599e6c579c9bf0e09535d218d11934c8e88'
assert git[2]['stdout'].strip()=='main' and not git[5]['stdout'].strip()
paths=subprocess.check_output(['git','ls-files','-c','-o','--exclude-standard','-z'],cwd=R).decode().split('\0')
records=[]
for path in sorted(set(filter(None,paths))):
 p=R/path; target=N/'incoming'/path;target.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(p,target)
 records.append(dict(path=path,sha256=sha(p),bytes=p.stat().st_size))
save('entry-repository-manifest.json',records)
frozen=OLD/'review-package-r1'
manifest=json.loads((frozen/'repository-manifest.json').read_bytes())
save('frozen-repository-format.json',manifest[:1])
for x in manifest: assert sha(R/x['path'])==x['sha256'],x['path']
for name in ['preserved-m06-cold-manifest.json','disposable-cold-manifest.json']:
 for x in json.loads((OLD/name).read_bytes()): assert sha(x['path'])==x['sha256'],x['path']
 shutil.copyfile(OLD/name,N/name)
report=pathlib.Path('C:/Users/Tarahan/Documents/Codex/2026-12-08/tradecore-m06-full-reconciliation/sec07-runtime-independent-review-01a23df8/SEC07_RUNTIME_R1_INDEPENDENT_REVIEW.md')
assert sha(report)=='38af81ce9119f0cef914f79cec0873dd4f336dde047cf829c15d58a1a0055053'
shutil.copyfile(report,N/'ORIGINAL_INDEPENDENT_REVIEW.md')
shutil.copyfile('C:/Users/Tarahan/.codex/attachments/62457f0b-07e6-4f56-8b0d-955e2179e22f/Pasted text.txt',N/'USER_DIRECTIVE.txt')
save('SLOT_ACQUISITION.json',dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),owner='01a25b6e-33a2-7751-9fd4-881ae0af4696',status='ACQUIRED for new explicit SEC07 remediation/commit/push directive',prior_author='01a24d51-3d5c-7d30-b580-00038cfcc1aa',prior_author_completed=True,prior_author_finalization=json.loads((frozen/'FINALIZATION.json').read_bytes()),reviewer_completed_turn='01a25b41-b55c-76f3-a209-3d35b8cf4072',reviewer_not_dispatched=True,other_validators=0,owned_listeners=0,unrelated_postgres_untouched=True,entry_files=len(records),entry_index_sha256=sha(R/'.git/index'),prior_no_commit_rule_superseded_by_new_explicit_user_commit_push=True))
print(json.dumps(dict(files=len(records),current_bytes_match_frozen=True,old_clusters_cold_bytes_exact=True,slot='ACQUIRED')))
