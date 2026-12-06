# TradeCore baseline audit

Recorded 6 December 2026, Asia/Dubai. Execution identity: `01a24c0b-4437-71d1-9890-fbd3f6bbba43`.

## Git and ownership

Existing repository: `E:\Development\TradeCore`. No clone or alternate worktree was created. Initial branch `main`; full HEAD `40cdcbb3673a56aa4e7d7c0d3c0506133fe536b4`. GitHub main returned the identical hash through `git -c http.sslBackend=openssl ls-remote origin refs/heads/main`. The parent is `96cc321425c24d903e2dc243f636849eddf62b84`. HEAD reports 153 files changed, 71,932 insertions and 1,551 deletions.

Initial staged files: none. Initial unstaged files: none. Initial untracked files: none. There are no incoming modifications to overwrite or include in a commit. The baseline manifest hashes all 446 tracked files. There is one existing worktree. Related local chats were idle/notLoaded, their latest author handoff explicitly releases the execution slot, and the process check found no dotnet/testhost/psql process. This audit acquires the sole modifier/validator slot after this baseline; no other chat is dispatched.

The first remote read failed with Schannel SEC_E_NO_CREDENTIALS. The command-local OpenSSL backend succeeded without changing Git configuration. Fetch attempts failed to open `.git/FETCH_HEAD` despite a filesystem grant; `fetch --no-write-fetch-head` subsequently succeeded and verified origin/main against the remote. Failed ordinary fetches are retained separately. Local commits remain contingent on actual Git metadata access.

## Implementation and evidence baseline

The solution contains eight production projects and three test/harness projects, targeting .NET 10. SDK pin: 10.0.404. Domain and Application contain exact financial contracts; Infrastructure contains PostgreSQL/EF persistence; API exposes identity, risk preview and messaging. Exchange abstractions and Paper components exist, but no complete signal-to-live-trade workflow is established. The frontend is Next.js/React/TypeScript.

M05 selected revision-3 retention acceptance and the earlier M06 IR-01 R1 acceptance remain historical bounded acceptances. The committed TAOD1 CreateData correction checks known proof and UTF-16 actor lengths before scanning/copying, then strict UTF-8 byte length before encoding. Its author reports 2,139 unit passes per configuration. Those results are not fresh execution or independent acceptance. Full M06/G02 remains incomplete; M07–M11 and G03 are outside this task.

Confirmed baseline documentation defect: active handoff prefixes still identify the parent HEAD and a 153-file dirty tree. Extensive repeated checkpoint prefixes obscure canonical requirements and contradict later sections. Historical reports and original evidence will be preserved.

## Database and validation boundaries

Only the identified localhost:5432/tradecore_paper_test development target may be inspected. Fresh read-only identity/catalog/data verification follows this baseline; historical PostgreSQL 18.7 / five migrations / 45 financial tables / 484 columns / 27 M05 functions / zero runtime EXECUTE are not yet reclassified as current facts here.

PostgreSQL fixtures include temporary role/grant changes and some committed synthetic records. Their execution is pending the owner's specific permission decision. No migration, permission change, extension installation, destructive test, schedule change or real exchange operation is authorized by this audit. Pure unit and safe read-only diagnostics can proceed.

## Evidence and next stage

`baseline.json` contains exact initial Git commands/exits and the tracked-file hash manifest. `documentation-inventory.json` inventories tracked Markdown documents and canonical headings. No repository source or documentation was edited before this baseline report. Next: contract-to-source/test inspection and direct compiled TAOD1 boundary/allocation validation; preserve acceptance as pending until an eligible nonauthor reviewer issues a bounded verdict.
