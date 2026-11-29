# Stage 3B targeted P2 remediation — 2026-11-29

**REMEDIATION COMPLETE — PENDING INDEPENDENT REVIEW**

Owner assignment: attachment `5256ec8b-ffa4-4f99-a40f-6d0da37a796c/Pasted text.txt`. This report covers only P2-01, P2-02 and the requested offline transaction-failure evidence. It issues no acceptance. The previous independent REQUEST CHANGES verdict requires fresh nonauthor review. No subsequent stage or production integration was started.

## Repository, storage preflight and gate decision

Active repository: `E:\Development\TradeCore`, branch `main`, HEAD `e4a52f8c3658d695412f7fb11c3c91764a51df6e`. Entry inventory matched: nine modified tracked files, 26 untracked files, zero staged files and one registered worktree. There were 261 tracked/untracked project files. Read the current status, roadmap, decisions, shared handoff, shared agreement reproduced in `TRADECORE_HANDOVER_CODEX_02.md`, and earlier offline contract/evidence records before changing code. Both Codex instances remain interchangeable members working sequentially in this same repository; the agreement was not rewritten.

**Gate: continuation permitted.** The agreement's storage rule is to check accessibility, preserve evidence, stop immediately on new I/O/CRC/filesystem/storage errors, and retain the C: 5 GiB floor. Its verified independent-backup requirements apply to separately authorized checkpoint/retirement/deletion work; no additional verified-backup prerequisite for this explicitly authorized remediation was found. The current Owner direction supplies the required bounded continuation authority. This decision does not certify the disk or independent backups, waive other gates, or authorize a checkpoint synchronization/repair.

Exact shared-agreement rule, section 3 of `TRADECORE_HANDOVER_CODEX_02.md`: “Check storage accessibility and stop immediately if new I/O, CRC or filesystem errors occur.” Section 6 also states: “If any storage error occurs, stop immediately.” The handoff's checkpoint synchronization is expressly a separate authorization, not a prerequisite silently added to this scope.

Fresh baseline: System record **179562**, captured at **17:40:39 UTC / 21:40:39 Asia/Dubai on 2026-11-29**. Preflight C: free **6,310,199,296 bytes**, E: **875,258,793,984 bytes**. C: maps to Disk 1, BIOSTAR S100-120GB; E: maps to Disk 0, ST3000DM001-1CH166. OS health/online flags do not establish reliable media. The two known November 29 disk Event ID 7 bad-block events remain explicitly retained: record **179560 at 17:52:29 +04:00**, and **179561 at 17:52:32 +04:00**, both naming `\Device\Harddisk0\DR0`. The preflight also retains older accessible disk Event 7 history; those records were not newly attributed to this task.

Observed no new matching System storage errors or diagnostic I/O failures. All recorded C: samples exceeded 5 GiB plus the retained 256 MiB invocation allowance; the pre-report minimum was **6,283,718,656 bytes (5.852 GiB)**. Final observations are in `storage-summary.json` and `storage.jsonl`. Every build/test had entry/exit storage checks; the final Release test additionally used approximately one-second checks while its owned child process ran, with termination on a failed gate. These are sampled checks plus event-log inspection, not continuous physical-media certification. No legacy repository, recovery checkpoint, or F: was accessed. No existing evidence was deleted.

## Exact project files changed

| Path | Change |
|---|---|
| `src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs` | Validated immutable preparation, staging integrity validator and exact accounting-domain contract |
| `tests/TradeCore.UnitTests/OfflineReservationTransaction.cs` | Immutable aggregate domain, validation before mutation, rollback-only staging faults, other-participant validation before publication |
| `tests/TradeCore.UnitTests/ReservationParticipationTests.cs` | Existing fixtures now explicitly use one compatible profile/domain; all original 50 test identities/assertions retained |
| `tests/TradeCore.UnitTests/ReservationRemediationTests.cs` | New: 39 deterministic regression cases |
| `docs/PROJECT_STATUS.md` | Additive reproduction/final milestones |
| `docs/ROADMAP.md` | Additive reproduction/final milestones; independent review next |
| `docs/DECISIONS.md` | Additive gate/design/validation decisions |
| `docs/DEVELOPER_HANDOFF.md` | Additive shared checkpoint and review handoff |
| `docs/PHASE5_STAGE3B_P2_REMEDIATION.md` | New: this report |

The first three paths were already untracked incoming work and were preserved before editing. Final expected inventory: nine modified tracked / 28 untracked / zero staged / one worktree, unchanged branch/HEAD; 263 project files. Incoming provider, API/IDE configuration, shared reader, accepted arithmetic and other test work were preserved. Additional scripts/manifests/logs/binaries are ignored evidence under the new evidence root, not project or dependency changes.

## P2-01: prepared transition integrity

Root cause: the public positional `PreparedReservationChange` record allowed construction and `with` replacement of arbitrary request/next/delta fields. The test authority checked version/fence and nonnegative resulting availability without proving transition correspondence. The reported grant of 10 with a **positive 100** availability delta published availability **200** from an initial 100. The pre-fix regression failed exactly on that result.

The smallest correction retains the existing participant/transaction boundary. `PreparedReservationChange` is now a sealed immutable class with an **internal constructor**, get-only properties and no record clone/public constructor. The participant's existing preparation rules are extracted into one internal pure evaluator. It captures the previous state, request, next state, delta, domain, aggregate version and fence. Ordinary public API callers cannot substitute those components.

`IsValidFor` recomputes preparation against the staging authority's current coherent facts and compares previous/next/delta/domain/version/fence. The offline Stage implementation must, and now does, run this check after ownership/fence, receipt-first duplicate handling and aggregate CAS, and **before any mutation**. A receipt is created from the validated request and next state. Existing parent/stage/signal/ONE-WAY checks still apply. A changed previous state with the same version/head is rejected. Matching completed requests still replay before current-state CAS/policy validation; changed payloads conflict.

The ordinary API shape is asserted directly. Defense-in-depth regressions deliberately invoke the nonpublic constructor via reflection to reproduce the original +100 forgery and to substitute request, identity, epoch, version/head, grant/remaining/consumed/released and each of the four resource deltas. Every such staging attempt rejects without publication. Reflection is a testing bypass, not a supported caller API or an authentication boundary.

The participant still only resolves/prepares/stages. It has no Begin, Commit, Save, transaction ownership or autonomous publication authority. Production Stage implementers remain responsible for honoring this explicit contract; no production implementation is supplied.

## P2-02: aggregate accounting-domain compatibility

Root cause: aggregate availability was an untyped scalar four-vector while logical/protected units were defined by a pinned profile. Distinct profile identities could consume the same balances with no compatibility proof. The pre-fix regression confirmed that a different-profile second admission returned Prepared instead of Rejected.

`ReservationAccountingDomain` identifies the **entire four-dimensional accounting domain** by exact immutable **ProfileId + ProfileVersion + ProfileHash** equality. It is present in each coherent snapshot and held readonly by the test backing authority. Different reservation epoch IDs may use that domain; epoch IDs identify reservation lifetimes, not interchangeable resource units. The domain persists for the aggregate's lifetime, including empty/restored balances. Admissions must match before any resource consumption. Existing consume/release operations keep their pinned epoch and must match its domain; original receipts replay before present-domain checks.

Conservative rules: a changed profile ID rejects even with the same version/hash; changed version rejects even with the same ID/hash; changed hash rejects even with the same ID/version; changing all rejects. Separately created epoch objects with equal profile triples and distinct epoch IDs are compatible. Tests exercise those admissions, subsequent consumption/authorized release and replay of each original receipt. Incompatible admissions leave availability, aggregate version, reservation objects and receipt objects unchanged.

The trusted host must bind this immutable profile revision to the actual currency/book quantum and logical/protected resource definitions. A UUID/hash is neither authentication nor proof of physical capacity. No assumption is made that differently named profiles have equivalent units. No conversions, rounding, decimal approximations or automatic rebinding are introduced. Future simultaneous profile revisions require separate domain balances or an explicitly reviewed compatibility/conversion proof; profile migration, shared resources across domains and certified physical provisioning remain deferred.

## Offline transaction failures and financial invariants

Nine cases inject exceptions after provisional **state**, **receipt**, or **availability/version** mutation, for each of Admit, Consume and ReleaseUnused. Each also stages an earlier valid reservation within the same caller. A staging fault marks that entire caller rollback-only: catching the exception cannot permit a later Stage or Commit. Committed balances, prior reservations, receipt history, version and synthetic financial marker remain unchanged; neither the failed operation nor the earlier provisional operation publishes a receipt. Fresh retry prepares/commits normally and the original identity subsequently replays exactly one committed receipt.

Three other cases use an explicit offline financial participant alongside the reservation participant. It stages a synthetic caller financial marker and fails its validation during caller Commit. All participant validation finishes before any shared replacement is published. Failure ends the transaction, prevents partial reservation/receipt/marker publication and preserves prior balances/state/version. A fresh transaction with a successful participant commits both, and replay returns the new committed receipt rather than the discarded provisional receipt.

These are in-memory offline simulations with a global lock and synthetic financial marker, **not PostgreSQL durability, isolation or rollback certification**, and not a general production multi-participant commit protocol. No external financial writer is invoked by the validation callbacks.

Regression assertions verify `Granted = Remaining + Consumed + Released`, nonnegative entitlements, and `Available + sum(Remaining + Consumed) = Initial availability` in **each of the four dimensions**. Existing tests retain exact beyond-decimal BigInteger values, rational/provider coverage, immutable receipts, receipt-first replay, writer fencing, optimistic account CAS and barrier-controlled competition, parent lifetime grants/no recycling, protected-release restrictions, admission-only directions, ONE-WAY and all parent/stage/source/mode/leg identities. No accepted arithmetic/provider implementation, financial model or product requirement changed. PR-16, staged entries, Hedge, Cross Margin, Forex, exchange adapters and live execution remain preserved future boundaries.

## Commands and actual results

Working directory for every invocation: `E:\Development\TradeCore`. Evidence root (`$ev` below): `E:\Development\TradeCore\bin\Stage3BP2-20261129T1741Z`. Exact ordered executable argument arrays/timestamps are retained in `commands.jsonl`; environment/storage wrappers and labeled logs are also retained.

```powershell
dotnet build tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore -c Debug --nologo -p:UseSharedCompilation=false -nodeReuse:false
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Debug --nologo --results-directory $ev --logger 'trx;LogFileName=repro-p2-debug.trx' --filter 'FullyQualifiedName~ReservationRemediationTests'
dotnet build tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore -c Debug --nologo -p:UseSharedCompilation=false -nodeReuse:false
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Debug --nologo --results-directory $ev --logger 'trx;LogFileName=targeted-debug.trx' --filter 'FullyQualifiedName~ReservationParticipationTests|FullyQualifiedName~ReservationRemediationTests'
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Debug --nologo --results-directory $ev --logger 'trx;LogFileName=complete-debug.trx'
dotnet build tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore -c Release --nologo -p:UseSharedCompilation=false -nodeReuse:false
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Release --nologo --results-directory $ev --logger 'trx;LogFileName=complete-release.trx'
```

| Execution | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Pre-fix P2 reproductions (expected failures) | 0 | 2 | 0 |
| Corrected targeted Debug, including all prior reservation cases | 89 | 0 | 0 |
| Complete Debug UnitTests | 1,411 | 0 | 0 |
| Complete Release UnitTests | 1,411 | 0 | 0 |

All three builds succeeded with **zero warnings / zero errors**: reproduction Debug 9.89 seconds, corrected Debug 31.38 seconds, corrected Release 25.44 seconds. Full-suite console durations were approximately 4 seconds Debug and 5 seconds Release; exact TRX timestamps/durations are retained. Selections overlap and must not be summed. The only failed test execution was the deliberately retained pre-fix two-finding reproduction, with methods `ForgedPositiveAvailabilityDeltaMustNotPublish` and `DifferentProfileCannotShareOpaqueAggregateUnits`. Both final identities now pass. No corrective build/test failed.

Retained SDK 10.0.404 and installed dependencies only; no restore/download/install. Child TEMP/TMP, DOTNET_CLI_HOME, APPDATA and LOCALAPPDATA were redirected into new E: evidence directories; configuration tests used empty task APPDATA rather than real User Secrets. No credentials were inspected. No full-solution/API, integration, PostgreSQL or browser execution occurred. `git diff --check` passed for tracked changes; its LF/CRLF advisories were retained as non-build formatting notices, not storage failures.

An initial final-inventory guard miscounted porcelain prefixes because PowerShell treats `?` as a wildcard. Its failed 0/37 metadata is retained as `initial-inventory-counter.json`; ordinal `StartsWith('??')` counting confirms the actual unchanged nine modified tracked / 28 untracked inventory. This was an evidence-tool counter correction, not a source/build/test failure or repository drift.

## Baseline, evidence and provenance

Both retained parent-gate baseline TRXs contain identical **1,372** runtime test IDs. Final Debug/Release IDs are identical: **1,372 retained, 39 new, zero missing, zero failed, zero skipped**. All final rows include exact ID, display name, method and outcome in `complete-debug-identities.json` and `complete-release-identities.json`; new-ID lists and empty missing-ID lists are separate files. `baseline-identities.json`, `test-summary.json` and `compare-tests.ps1` make the comparison reproducible. Targeted selection exclusions are not full-suite missing tests.

Before rebuilding, preserved **261** entry source files and **928** existing build artifacts totaling **105,108,213 bytes**, with SHA-256 verification. Preserved pre-fix probe source and TradeCore DLL/PDB copies in `repro-source`/`repro-artifacts`; original application/transaction source is in `entry-source`. Entry and current source versions are retained separately, never reconstructed by changing the original evidence.

`verify-reproduction.ps1` additionally verifies **eight pre-fix DLL/PDB pairs and 150 source-document occurrences**, using the preserved entry sources/probe rather than substituting the remediated source. Two external/virtual documents are explicitly excluded. Details are in `repro-linkage-summary.json` / `repro-linkage-documents.json`.

`verify-final.ps1` matches **16 final DLL/PDB CodeView/portable-PDB identities and 300 repository source-document occurrences** across Debug/Release. Four exclusions remain explicit: external Test SDK Program and virtual DbMigrator generated Program, once per configuration. `source-linkage-summary.json` / `source-linkage-documents.json` record hashes and exclusions. This proves current source/build linkage, not immutable attestation of historical execution or independent backup.

`check-preservation.ps1` verifies **254 unrelated project files byte-identical**, all four historical document tails intact, **990 earlier Stage3B evidence files unchanged**, and all 928 entry artifact snapshots intact. Entry/final source manifests and snapshots, complete working-tree metadata, exact test identities, repro/final TRXs and logs, storage observations and a new evidence checksum manifest are retained under the new root. Earlier provider/native/Stage3B evidence was neither overwritten nor deleted. The ignored evidence remains local to E:; no independently verified backup/restore assurance is claimed.

## Remaining limits and next action

Ready for a **fresh independently attributable nonauthor review** of the public construction boundary, staging revalidation, exact domain rules, ownership/replay/CAS/fencing, failure tests and linked evidence. This assistant authored the remediation/tests/report and does not independently accept them.

Still unimplemented/unaccepted: authenticated production transaction authority, persistent financial/receipt/ledger/outbox integration, actual PostgreSQL multi-participant atomicity/durability/isolation/crash recovery, immutable recovery high-water authority, physical resource certification, cross-domain compatibility/migration and full multi-scope financial policies. Existing permission/runtime-identity/browser/backup gates remain. No database write/migration/security change, real trade, live integration, historical repository access, installation, Git mutation/commit/push, cleanup or repair occurred. The roadmap stays at this Stage 3B slice, with Phase 5 incomplete.

**Stop after this report. Await authorization for fresh independent review; no acceptance or later-stage progression.**
