# Stage 3B targeted F1/F2 remediation — 2026-11-29

**F1/F2 REMEDIATION COMPLETE — PENDING INDEPENDENT REVIEW**

Owner assignment: `6e53099c-6614-4900-b533-faff8f95bca4/Pasted text.txt`. Scope is only the latest independent review's F1 (P2 lifecycle closure) and F2 (P3 internal prepared construction), directly related deterministic regressions, bounded offline validation and additive documentation. This assistant implemented these corrections, tests, validation and report; it cannot independently accept them. Earlier findings, reports and evidence remain preserved. No next stage is authorized.

## 1. Repository and storage preflight

Active repository `E:\Development\TradeCore`, branch `main`, HEAD `e4a52f8c3658d695412f7fb11c3c91764a51df6e`. Entry matched nine modified tracked / 28 untracked / zero staged / one worktree / 263 project files. Read the exact recovered shared agreement, latest review in this conversation, current status/roadmap/decisions/handoff and previous remediation report. The agreement remains unchanged; both instances remain interchangeable sequential team members.

Fresh baseline System record **179564**, captured **18:13:37 UTC / 22:13:37 Dubai**. C: free **6,268,133,376 bytes**; E: free **875,123,081,216 bytes**. Retained historical disk Event 7 records **179560 / 179561**, both naming `\Device\Harddisk0\DR0`; they are historical, not new errors. Current bounded E: continuation is authorized under the existing agreement. The C: >=5 GiB plus 256 MiB invocation allowance and stop-on-new-storage-error requirements remain enforced. No disk reliability or independent-backup certification is claimed; the general investigation was not reopened.

## 2. Exact project files changed

| Path | Change |
|---|---|
| `src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs` | Private prepared constructor; move the unchanged evaluator into its validation-controlled factory boundary |
| `tests/TradeCore.UnitTests/OfflineReservationTransaction.cs` | Locked lifecycle, guarded participant facts, detached publication and deterministic scheduling hooks |
| `tests/TradeCore.UnitTests/ReservationLifecycleTests.cs` | New: 37 deterministic F1/F2 cases |
| `docs/PROJECT_STATUS.md` | Additive reproduction/final milestones |
| `docs/ROADMAP.md` | Additive reproduction/final milestones; independent review remains next |
| `docs/DECISIONS.md` | Additive lifecycle/construction decisions and actual validation |
| `docs/DEVELOPER_HANDOFF.md` | Additive shared checkpoint and review handoff |
| `docs/PHASE5_STAGE3B_F1F2_REMEDIATION.md` | New: this report |

The two previous reservation test files, previous remediation report, governing agreement, accepted arithmetic/provider, configuration and unrelated incoming changes are byte-preserved. Final expected inventory: nine modified tracked / 30 untracked / zero staged / one worktree / 265 project files; unchanged main/HEAD. Exact final inventory is retained in the new evidence root.

## 3. F1 root cause and correction

Old Stage checked `EnsureActive` before taking `backing.Gate`; Commit checked closure outside that lock; Rollback was unlocked. Commit also published transaction-owned dictionaries by reference. Thus a waiting Stage could pass its old check, resume after Commit, and mutate shared state without publishing matching availability/version. A waiting Commit could also publish after Rollback.

All lifecycle checks and dependent state changes now occur inside the same `backing.Gate` lock. Resolve captures coherent receipt/state/facts there. Exposure, release authority and synthetic financial-marker setters also require Active while holding that lock. Commit and Rollback cannot act on an already closed transaction. The participant continues to possess no independent commit authority.

## 4. Lifecycle state model

| Entry state | Operation | Result |
|---|---|---|
| Active | Successful Stage | Staging -> Active; changes remain provisional |
| Active | Exception during mutation | Staging -> Faulted; no publication |
| Active | Commit | Validating -> Committed, or Aborted on CAS/fence failure/validation exception |
| Active | Rollback | RolledBack |
| Faulted | Commit | Aborted; returns false without callbacks/publication |
| Faulted | Rollback | RolledBack |
| Staging / Validating | Reentrant lifecycle/fact mutation | InvalidOperationException before mutation |
| Committed / RolledBack / Aborted | Further lifecycle/fact mutation | InvalidOperationException |

Caught rejected reentry leaves the surrounding operation's state unchanged. An uncaught staging/validation exception faults/aborts the surrounding operation. There is no reopen path.

## 5. Synchronization and linearization

Calls on one transaction serialize with other calls on that transaction and account through the shared gate. Supported overlap corresponds to lock order: Stage first can finish provisioning before Commit; Commit/Rollback first closes the transaction and later Stage rejects. Concurrent Commit calls have one publisher and a closed-transaction rejection for the loser. Faulted transactions cannot publish regardless of overlap order.

Resolve linearizes at the locked snapshot capture. Its existing test-only AfterResolve observer runs after releasing that lock, preserving receipt-before-CAS interleaving tests. A concurrent close/change after capture cannot authorize later Stage because Stage checks lifecycle and preparation again under the gate. Init-only pre-lock hooks control deterministic schedules; they do not validate or authorize anything.

Commit enters Validating and checks account starting version/writer fence under the gate. It completes all callbacks and potentially throwing dictionary-copy allocations before shared replacement, then repeats account CAS/fencing. The replacement assignments and Committed transition run without intervening callbacks while the gate remains held. Rollback linearizes at its locked state transition. Concurrent raw access to mutable fixture backing fields is outside the transaction API; trusted test/host access must obey the gate. This is an in-memory simulation, not a production transaction manager.

## 6. Published ownership and aliasing

Commit publishes fresh dictionary copies. Transaction dictionaries retained after closure are not the backing dictionaries. Their values are immutable reservation/receipt records and nested immutable values. A regression deliberately obtains and clears the old dictionaries via reflection after publication; committed state, receipt identity, resources, version and marker remain intact. Reflection is only an aliasing probe, not an authentication boundary.

## 7. Callbacks and reentrancy

Staging and validation phases explicitly reject reentrant Stage, Resolve, Commit, Rollback and synthetic/fact mutation. Tests cover caught reentry, uncaught failure, and attempted mid-stage publication. Ordinary throwing second-participant validators close the transaction before any publication; the previous three failure cases remain passing.

Trusted validation callbacks must be synchronous, bounded, side-effect-free, and must not wait for operations needing the held gate. Arbitrary external writes cannot be rolled back by this model. Deliberate callback violations in two regressions verify that a changed fence or independently committed account version cannot be overwritten by the outer transaction. This defense is not a general production multi-participant protocol.

## 8. F2 root cause and correction

The former internal raw constructor accepted arbitrary next state/delta. It is now private. The sole internal preparation factory accepts owned request and coherent snapshot facts, derives next state/delta using the original evaluator, and invokes the constructor only on successful evaluation. It exposes no unvalidated next-state/delta factory parameters. No financial rule was duplicated: source comparison verifies the moved evaluator body is exactly unchanged.

`IsValidFor` invokes those same rules independently against the staging authority's current snapshot. Validation still precedes every provisional mutation. Reflection-based construction/tampering tests remain meaningful and passing. Privacy resists ordinary public/assembly misuse; it is not authentication or protection against malicious reflection/trusted-host replacement.

## 9. Deterministic reproduction and regression evidence

Before correction, added observer-only hooks immediately after the old checks and before their locks, without changing lifecycle logic. Bounded ManualResetEventSlim waits and dedicated workers force the two reported schedules. Fresh Debug reproduction: **0 passed / 3 expected failed / 0 skipped**. Both lifecycle cases failed because committed reservation state appeared when none should exist; the constructor-shape case failed because the raw constructor was nonprivate. Raw errors, instrumented source snapshots and linked binaries are retained. These were actually executed, not inferred failures.

Final 37 cases cover both corrected schedules; Stage-first overlap; overlapping commits; Stage/Resolve/participant changes after Commit/Rollback; concurrent rollback-only lifecycle paths; retained dictionary aliases; eight validation reentries; uncaught validation reentries; four mid-stage reentries; stale Resolve after closure; final fence/CAS defense; and private-factory rejection/replay behavior. Assertions include all four unequal resource dimensions, state/receipt counts and identities, version, marker, explicit lifecycle, conservation and appropriate fresh retry/replay. Every wait is bounded and release/join paths use finally blocks. No Thread.Sleep or probabilistic stress is used.

## 10. Preserved invariants and requirements

ReservationAccountingDomain ID/version/hash semantics and aggregate lifetime binding are unchanged. Same-domain distinct epochs, incompatible rejection, existing-state compatibility and receipt-first replay remain. No conversions or automatic rebinding exist. Exact BigInteger/Rational arithmetic, all four dimensions, nonnegative availability, grant conservation, immutable receipts/epochs, ownership, idempotency/conflicts, fencing, account CAS, parent lifetime grants/no recycling, protected release, admission-only directions, ONE-WAY and identity/PR-16 boundaries remain intact.

Staged entries, Cross Margin, future Hedge, Forex, exchange contracts, signal ingestion and execution remain future requirements. No deferred capability or production integration was implemented.

## 11. Exact validation commands and actual outcomes

Working directory: `E:\Development\TradeCore`. Evidence `$ev`: `E:\Development\TradeCore\bin\Stage3BF1F2-20261129`. Exact ordered argument arrays, timestamps, exits and stdout/stderr are retained in `commands.jsonl`, `exits.jsonl` and labeled logs. `validate.ps1` records storage before/after and approximately every second while its owned child runs; it terminates that child on a failed storage gate.

```powershell
dotnet build tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore -c Debug --nologo -p:UseSharedCompilation=false -nodeReuse:false
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Debug --nologo --results-directory $ev --logger 'trx;LogFileName=repro-f1f2-debug.trx' --filter 'FullyQualifiedName~ReservationLifecycleTests'
dotnet build tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore -c Debug --nologo -p:UseSharedCompilation=false -nodeReuse:false
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Debug --nologo --results-directory $ev --logger 'trx;LogFileName=focused-f1f2-debug.trx' --filter 'FullyQualifiedName~ReservationLifecycleTests'
dotnet build tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore -c Debug --nologo -p:UseSharedCompilation=false -nodeReuse:false
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Debug --nologo --results-directory $ev --logger 'trx;LogFileName=final-focused-f1f2-debug.trx' --filter 'FullyQualifiedName~ReservationLifecycleTests'
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Debug --nologo --results-directory $ev --logger 'trx;LogFileName=all-reservations-debug.trx' --filter 'FullyQualifiedName~ReservationParticipationTests|FullyQualifiedName~ReservationRemediationTests|FullyQualifiedName~ReservationLifecycleTests'
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Debug --nologo --results-directory $ev --logger 'trx;LogFileName=complete-debug.trx'
dotnet build tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore -c Release --nologo -p:UseSharedCompilation=false -nodeReuse:false
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Release --nologo --results-directory $ev --logger 'trx;LogFileName=complete-release.trx'
```

| Selection | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Pre-fix reproduction | 0 | 3 expected | 0 |
| Initial corrected focus, superseded | 34 | 0 | 0 |
| Final corrected F1/F2 focus | 37 | 0 | 0 |
| All reservation cases, Debug | 126 | 0 | 0 |
| Complete Debug | 1,448 | 0 | 0 |
| Complete Release | 1,448 | 0 | 0 |

Selections overlap; do not sum them. Four builds succeeded: reproduction Debug 7.93s / zero warnings; initial corrected Debug 16.74s / one CS8619 nullable warning; final Debug 10.59s and Release 21.47s / zero warnings/errors. The warning was corrected without changing assertions; three additional boundary cases were added before final validation. No corrected test or build failed. Only the three deliberate pre-fix reproductions failed. The intermediate 34-case evidence is retained as superseded; final source linkage applies to the final runs, not a claim of separate linkage for intermediate binaries.

Installed SDK/dependencies only, no restore/install. Task TEMP/TMP/CLI_HOME/APPDATA/LOCALAPPDATA use new E: directories; empty task APPDATA isolates configuration tests from actual User Secrets. No credentials, PostgreSQL, integration, API startup or browser tests occurred.

## 12. Comparison with the 1,411-ID baseline

Both previous complete TRXs have the same 1,411 passing IDs. Final Debug/Release have identical **1,448** distinct IDs: **1,411 retained / 37 new / zero missing / zero failed / zero skipped**. No previous test identity or assertion was removed. Exact new IDs, names, method/outcome rows and explicit empty missing/failed/skipped arrays are retained in the `complete-*-*-identities.json` files. Reproduction failed IDs are separately retained. `compare-tests.ps1` derives these directly from raw TRX; `test-summary.json` summarizes them.

## 13. Source/artifact provenance

Preserved **263 entry project files**, **928 entry build artifacts / 105,222,341 bytes**, and **264 instrumented pre-fix source snapshots**. Reproduction linkage verifies **8 DLL/PDB pairs / 151 source-document occurrences / 2 explicit SDK/virtual exclusions**. Final Debug/Release linkage verifies **16 pairs / 302 source-document occurrences / 4 explicit exclusions**. CodeView GUID/stamp/age match portable-PDB identities; document hashes match preserved pre-fix or current final sources as appropriate. Final artifacts, source snapshots/manifests, linkage details and reproducible verifier are retained. This is local provenance consistency, not immutable historical attestation or backup assurance.

## 14. Earlier evidence preservation

Verified **2,566 files** across both earlier Stage 3B evidence roots unchanged, **257 unrelated entry project files byte-preserved**, all four historical document tails preserved, all entry artifacts intact, unchanged domain/amount contracts and unchanged moved financial evaluator. See `preservation-summary.json` and `verify-provenance.ps1`. A new sealed manifest covers the new evidence, excluding itself. No older evidence was overwritten or deleted.

## 15. Storage monitoring

All recorded samples remained above C: 5 GiB plus 256 MiB allowance, with zero new relevant storage errors. Exact minimum/final bytes, sample count, baseline/closing System records and historical events are retained in `storage-summary.json`, `storage.jsonl` and `preflight.json`. Storage commands fail closed on event-query errors other than a successful no-matching-events result. These are sampled OS observations, not media/backup certification.

## 16. Remaining limitations and risks

Only the offline test authority is synchronized; no production transaction manager/persistence exists. Trusted callback restrictions and authority provenance remain host obligations. PostgreSQL atomicity/durability/isolation, crash recovery, authenticated financial authority, physical resource certification, independent backups, runtime permissions and deferred product capabilities remain unaccepted. No credentials/DB/migration/permission changes, installation, historical repository access, Git mutation/commit/push, destructive cleanup, trading or later stage occurred.

## 17. Readiness and next task

Both findings are remediated and required final offline validation passes. **F1/F2 REMEDIATION COMPLETE — PENDING INDEPENDENT REVIEW.** A separately authorized nonauthor review must examine lifecycle/closure/reentrancy, publication aliasing and boundaries, private validated construction, unchanged accounting semantics, regression substance and raw provenance. This assistant now authored the remediation and must not independently accept it. Stop here; await owner authorization.
