# Stage 3B first offline reservation contract slice

## Final parent-gate correction and validation — 2026-11-29 (current result)

Final inspection corrected one new-slice guard: parent headroom constrains **new admission only**, so a caller's tightened current parent limit cannot deny existing consumption or an otherwise authorized unused release. Added two deterministic cases; existing immutable epoch/protected-release/ownership checks remain. New growth still rejects insufficient parent headroom and no automatic recycling is allowed.

**Final results supersede the earlier 48/1,370 checkpoint below:** **50 targeted Debug passes; complete Debug and Release each 1,372 passed / 0 failed / 0 skipped**, identical IDs and all prior 1,322 retained. Six unit-project dependency builds in total: initial Debug two analyzer warnings, all five subsequent builds zero warnings/errors; no build/test failed. No integration/DB/browser execution. Final labels: parent-gate-debug-build, targeted-debug-parent-gate, complete-debug-parent-gate, parent-gate-release-build, complete-release-parent-gate. Exact arguments and all previous passing logs/TRXs are preserved, not overwritten.

Current source/binary evidence: **final-artifacts-v2**, **source-linkage-summary-v2.json**, **source-linkage-documents-v2.json**, **validation-summary-v2.json**, **test-summary-v2.json**, **final-source-manifest-v2.json** under E:\Development\TradeCore\bin\Stage3BOffline-20261129. Portable-PDB/CodeView verification again matches **16 DLL/PDB pairs and 298 repository source occurrences**, with the same four external/virtual exclusions. Reproducible verifier: verify-final.ps1. Earlier artifacts/linkage remain retained; prior-sources-48 contains the three earlier source versions reconstructed from this task's deliberate patch and verified exactly against their preserved PDB checksums, with its own manifest.

The implemented scope is still one new pure application file and two new test files, plus the report and seven additive project-document edits. Final inventory remains **nine modified tracked / 26 untracked / zero staged / one worktree**, unchanged main/HEAD. No accepted provider/arithmetic or pre-existing test/configuration source changed. Current result is **OFFLINE VALIDATED, INDEPENDENT REVIEW PENDING**, not self-acceptance or durable financial acceptance.

No new policy/default, production persistence, permissions/DB/credentials, API/exchange operation, integration, Stage 4/Phase 6+, install, commit/push, deletion or repair. The next action requires nonauthor review and explicit follow-up authorization; stop here after final evidence/inventory checks.

2026-11-29, Asia/Dubai. **IMPLEMENTED AND OFFLINE VALIDATED; INDEPENDENT REVIEW PENDING.** No self-acceptance, production durability or complete Stage 3B/Phase 5 acceptance is issued.

## Authority and checkpoint

Owner assignment `cc2dffaf-2d51-45bf-91e5-d9e4923ba3db/Pasted text.txt` approves explicit defaults/high-level D01–D12 directions and only the dependency-safe first offline contract slice. Approved directions and PR-16 are recorded additively in [product requirements](PRODUCT_REQUIREMENTS_ADDENDUM.md), [decision package](PHASE5_STAGE3B_DECISION_PACKAGE.md), [architecture](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md), status/roadmap/decisions/handoff. Historical proposals remain preserved and are superseded only in the exact approved scope.

Verified active `E:\Development\TradeCore`, main, HEAD `e4a52f8c3658d695412f7fb11c3c91764a51df6e`; incoming nine modified tracked / 22 untracked files, zero staged, one worktree, 257 project files. E: risk is explicitly acknowledged; stop on new storage/integrity errors, no historical repository access/repair. Entry C: free 6,313,570,304 bytes; >=5 GiB plus 256 MiB invocation allowance and E: >=2 GiB checks passed throughout all builds/tests. No matching new storage errors observed. These observations do not certify disk health or independent backups.

Approved defaults include Follow Signal, missing Isolated, unsupported reject/notify, configured leverage, signal stages subject to configuration, increasing monetary-risk allocations (two 30/70; three 20/30/50), one parent risk budget, 30-minute validated-receipt expiration without automatic extension, confirmed-remainder cancellation, and automatic prices/minimum Reward:Risk. Optional momentum/break-even/trailing capabilities are not algorithm implementation approval. D10's default growth halt/cancel unfilled/retain protection is approved; net realized economics remains a **proposed primary technical accounting contract**, with currencies/calendars/residuals/reset unresolved.

## Exact implemented scope

| New file | Responsibility |
|---|---|
| `src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs` | Pure immutable record contracts, participant/transaction interfaces and nonpersistent preparation evaluator |
| `tests/TradeCore.UnitTests/OfflineReservationTransaction.cs` | TEST ONLY caller-owned in-memory transaction, account CAS/fencing, independent parent/stage/signal binding and conservative ONE-WAY conflict enforcement |
| `tests/TradeCore.UnitTests/ReservationParticipationTests.cs` | 48 deterministic offline contract cases; schedule-controlled competing workers and invariant assertions |

No existing source/test/project/configuration file changed. No production adapter, service registration, API route, hosted execution or accepted provider modification. The tests compile through existing project globs/references without package or project changes.

The participant accepts a trusted host-owned transaction view. It verifies owner/account/venue scope before reading; resolves original request receipts before present version/epoch/direction checks; prepares exact per-dimension transitions; checks expected version/head, current writer fence, account availability and parent headroom; and invokes Stage on that same caller view. It exposes no Begin, Commit or Save authority. Prepared results are provisional and must never be acknowledged as financial commitment. Only the test caller's Commit publishes staged reservation and synthetic financial-marker state; rollback publishes neither.

Stable identity includes source/signal, parent/stage/reservation, instrument/direction/mode/leg and owner/account/venue. Epoch identity includes epoch/profile ID/version/hash. New ONE-WAY intents require no leg; Hedge is unsupported. The participant preserves pinned epoch on consume/release. Grow and ReplaceEpoch are explicitly unsupported until certified successor/replacement contracts exist; failure leaves old state unchanged. No unapproved certification or financial rebase policy is selected.

Receipt payload identity is complete immutable request-record equality, not a persistent hash grammar or a client receipt. ExpectedHead is an opaque Guid lineage token, not a cryptographic seal. Original accepted `exact-reduce-fill-v1` hashing, exact settlement and capacity journals are untouched. Profile hash syntax/identity validation is not certificate verification or authentication. Production provenance, canonical persistent encoding, resource metering and profile/certificate integration remain separate work.

Margin and monetary risk are distinct fields using existing scale-112 MoneyUnits; logical and protected-close allowances are separate opaque pinned-profile units. They do not substitute for the accepted detailed resource vector or physical provisioning. This pure evaluator requires host-bounded trusted inputs; it is not an untrusted input endpoint, financial risk calculator, collateral model, metered capacity proof or execution authority.

AggregateAdmissionRequirement declares future user/account/venue/instrument/channel/strategy/direction scope, policy identity and disjoint existing/proposed/ceiling obligations. Only fixture account and parent projections are implemented. Full multi-scope caps, maximum positions, directional exposure, periodic gates, multiple collateral currencies/groups and UNKNOWN external-state ingestion are not implemented; future authority must include all filled/pending/UNKNOWN obligations. No numerical product defaults are chosen. LONG_ONLY/SHORT_ONLY apply only to new admission; reductions are not denied by those direction settings. Opposite directions across different ONE-WAY instruments are exercised.

## Conservation and conservative boundaries

- For each dimension: Granted = Remaining + Consumed + Released; amounts remain nonnegative. Consumption does not refund account availability; only explicitly authorized unused release does. This is reservation-entitlement accounting, not cash/PNL settlement or a fee journal.
- Parent headroom retains **all prior stage grants, including released amounts**. Release may restore account availability without automatically granting a replacement stage budget. A separate reviewed reallocation contract is required to recycle allocation. Filled consumption never resets parent risk.
- Release requires trusted caller facts: confirmed entry remainder or confirmed flat. Protected allowances cannot be released while dependent exposure exists, or merely on an entry-remainder confirmation. UNKNOWN cancellation has no release authority.
- Test authority binds source/signal to one parent, stage to one reservation and parent to source/instrument/direction. Unrelated same-instrument ONE-WAY parents are conservatively rejected without merging/reversing or sharing protections, even after a simulated reservation is exhausted; attribution/reactivation policy is not invented.
- Account CAS prevents stale concurrent test transactions from publishing two pledges. A conflict needs a fresh caller transaction/revalidation; same original key resolves one receipt. Current fence is checked before staging and again at test publication. No fence value is a recovery RPO/witness or authenticated disaster-restore authority.

Trusted ownership, release facts, parent limits and ledger-wide admission must be established by the future financial caller. Caller-supplied UUIDs, profile hashes or booleans cannot authenticate them. The test double demonstrates expected semantics only; it is not registered as a production implementation.

## Actual validation and evidence

Evidence root: `E:\Development\TradeCore\bin\Stage3BOffline-20261129` (ignored, retained locally; not backed up by Git). Existing output evidence was preserved before rebuilding: **840 DLL/PDB/deps/runtimeconfig artifacts** copied with matching hashes to `entry-artifacts`, with `entry-artifacts-manifest.json`. Existing ignored AUD-01/native evidence was not overwritten.

| Execution | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Initial targeted Debug selection, before two additional cases | 46 | 0 | 0 |
| Final targeted Debug | 48 | 0 | 0 |
| Complete Debug unit project | 1,370 | 0 | 0 |
| Complete Release unit project | 1,370 | 0 | 0 |

Selections overlap; do not sum them. Debug/Release have identical IDs, all **1,322** previous AUD-01 unit IDs retained and zero full-suite exclusions. Cases include cross-user/account/venue denial, provisional rollback and synthetic caller atomic publication, receipt-first replay/changed payload, stale version/head, immutable epochs, dimension conservation, UNKNOWN/live-protection release denial, unsupported growth preserving old obligations, independent parent/stage/signal binding, account/parent budget exhaustion and no recycling, direction gates and future Hedge rejection, stale-writer fencing, forced competing publication, lost-ack-equivalent replay and beyond-decimal exact amounts.

Four unit-project dependency builds ran: initial Debug succeeded with two analyzer warnings in the new test (blocking task wait and Assert.Single filtering); corrected Debug and revised final Debug plus final Release all succeeded with **zero warnings/errors**. Fixes preserved assertions; no build or test failed. Initial logs and both targeted TRXs remain. Nine projects build through references; this is not a full solution/API build. No integration/PostgreSQL/browser/exchange tests ran.

Exact argument arrays are in `commands.jsonl`; invocation/environment/storage guard in `validate.ps1`; stdout/build diagnostics in labeled `.log`; results in `targeted-debug*.trx`, `complete-debug.trx`, `complete-release.trx`; test comparison in `test-summary.json` and `validation-summary.json`.

Command forms (working directory active repository):

```powershell
dotnet build tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore -c Debug --nologo -p:UseSharedCompilation=false -nodeReuse:false
dotnet build tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore -c Release --nologo -p:UseSharedCompilation=false -nodeReuse:false
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Debug --nologo --results-directory E:\Development\TradeCore\bin\Stage3BOffline-20261129 --logger 'trx;LogFileName=targeted-debug-final.trx' --filter 'FullyQualifiedName~ReservationParticipationTests'
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Debug --nologo --results-directory E:\Development\TradeCore\bin\Stage3BOffline-20261129 --logger 'trx;LogFileName=complete-debug.trx'
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Release --nologo --results-directory E:\Development\TradeCore\bin\Stage3BOffline-20261129 --logger 'trx;LogFileName=complete-release.trx'
```

Only installed SDK 10.0.404/dependencies were used; no restore/download/install. Child invocation TEMP/TMP, DOTNET_CLI_HOME, APPDATA and LOCALAPPDATA point to new E: evidence subdirectories; first-run certificate/workload notifications/telemetry are disabled. Unit configuration-provider tests therefore see an empty task APPDATA, not real User Secrets. HOME/CODEX_HOME and credentials were not read/reassigned.

Final output snapshots in `final-artifacts/Debug` and `Release` retain **16 verified DLL/PDB pairs**. Portable-PDB/CodeView checks match **298 repository source-document occurrences** across both configurations, including all new code. Four exclusions are explicit: external Test SDK Program and virtual DbMigrator generated Program, each twice. No external/virtual file was opened for checksum verification. See `source-linkage-summary.json` and `source-linkage-documents.json`. Source snapshots/hash manifests and final working-tree/evidence inventories are retained in the evidence directory. This establishes present source/build linkage, not immutable attestation or independent backup assurance.

## Remaining blockers and independent review

Review by a nonauthor should assess ownership/trusted-input boundaries; full request equality and receipt-before-CAS ordering at both participant and caller; epoch immutability; amount conservation; parent lifetime grant accounting and release authorization; duplicate/parent/stage/ONE-WAY boundaries; whole-caller rollback/publication and fencing; fixture-only concurrency; source/PDB/TRX/manifest linkage and retained earlier test IDs. No self-acceptance is issued.

Still missing: authenticated production transaction/aggregate/release authority; certified successor capacity; exact persistent encoding/immutable history; all financial ledger/fee/PNL/residual/protection participants and outbox; authenticated durable receipt/fencing/recovery and independent anti-rollback; approved schema/runtime permissions/committed PostgreSQL financial/concurrency/fault tests. Offline publication cannot prove PostgreSQL isolation, durability, network exactly-once execution, process recovery, physical/account-wide provisioning or the complete financial transaction.

Deferred requirements remain: multi-account/full multi-scope limits, actual Cross/Isolated financial integration, Hedge, same-instrument parent attribution, expiry scheduler, periodic accounting/calendar/currency/residual/reset, retry budgets, emergency certified workflow, source ingestion/Discover/analytics, ratio basis, configured SL/TP resolution, break-even/momentum/trailing algorithms, Forex and later phases. No unspecified financial policy/default or runtime identity/permission is selected. Preserve all current blockers including browser verification and independent backup assurance.

**Stop after this offline slice and validation. Next is independent review and explicit authorization of any follow-up. Stage 3B production persistence, arithmetic-program Stage 4, Phase 6+, APIs, database/exchange operations, commits/pushes and file deletion/repair remain unauthorized.**
