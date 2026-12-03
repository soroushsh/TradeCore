# Stage 3B.1 B1/P1 remediation — 2026-11-30

**B1/P1 REMEDIATION COMPLETE — PENDING INDEPENDENT REVIEW**

Assignment: `TC-P5-S3B1-B1-REMEDIATION-01`. Implementing/validating author: Codex chat `01a22de7-d5a3-7893-85a2-45c3e18df20c`, an interchangeable member of the shared sequential TradeCore team. This report is not independent acceptance. The independent first-slice verdict remains **REQUEST CHANGES** until a separately authorized nonauthor review. Prior **ACCEPTED — OFFLINE STAGE 3B SLICE ONLY**, including P2-01/P2-02/F1/F2, remains unchanged.

Evidence root: `E:\Development\TradeCore\bin\Stage3B1B1-20261130T1922Z-resume`. Actual UTC timestamps and exact commands are retained in JSON/JSONL/TRX records; dates in this report use Asia/Dubai. The earlier first-slice evidence root remains unchanged.

## 1. Owner authorization and storage

The original targeted assignment is retained as `original-owner-assignment.txt`. The owner subsequently authorized bounded continuation despite the historical D: NTFS 55/98 events at 23:06:24. Initial remediation preflight established System baseline **179597**, C: **6,176,673,792 bytes**, required floor **5,637,144,576 bytes**. The pre-fix reproduction, provisional correction and early validation followed that authorization.

The guard then stopped on genuinely new System record **179611**, Microsoft-Windows-Ntfs Event 98 at **23:30:37 Dubai**, requesting an offline Spot Fix on D:. No repair was attempted. The owner explicitly acknowledged that record and authorized this final-validation continuation on E:. Resume preflight at **23:37:43 Dubai** checked all relevant events newer than 179611: **zero**. Fresh baseline **179612**, C: **6,148,370,432 bytes**, E: **874,789,675,008 bytes**. `resume-preflight.json` records that authorization boundary; the original `preflight.json` and stop sample remain intact.

All subsequent guarded validation and verification use baseline 179612. `storage-summary.json`, `resume-storage.jsonl` and the resumed portion of `storage.jsonl` retain actual final/latest records and sampled free-space minima. No newer relevant event, encountered I/O/CRC error or floor violation was observed during this authorized continuation. The historical one-event stop sample is retained and is not reported as a new resumed-run event. No disk repair, CHKDSK, surface scan, cleanup, deletion, D:/F: project work or storage configuration change occurred. Disk health and independent backup integrity remain uncertified.

## 2. Repository and incoming work

Authoritative root `E:\Development\TradeCore`, branch `main`, HEAD `bbdc76ef0367b3d3fd1f1f183334eae9da4ceb6e`; one worktree and zero staged files throughout. Original remediation entry matched five modified tracked/seven untracked paths and **280** project files. All 280 matched the retained first-slice final source manifest. Original entry source snapshots are retained.

This final-validation resumption found five modified tracked/**nine** untracked paths and **282** files. The added paths were the B1 regression class and exact review archive from the preceding remediation turn. `resume-source-manifest.json` and 282 resume snapshots preserve that checkpoint. All **274** original entry files outside the six authorized existing-file edits match. No implementation or existing-test edits were made during this final-validation turn.

Final expected/verified inventory is **283 project files**, five modified tracked/**ten** untracked paths, zero staged files, one worktree and the same HEAD. The final new path is this report. Exact inventories are in `final-source-manifest.json`, `changed-project-files.json`, `final-git-status.txt` and `final-checkpoint.json`. No commit, push, reset, checkout, clean, branch/worktree creation or destructive synchronization occurred.

## 3. Exact independent review archive

[The complete original first-slice review](PHASE5_STAGE3B1_FIRST_SLICE_INDEPENDENT_REVIEW.md) is archived verbatim, including reviewed checkpoint, attribution, verdict, B1/P1, limitations and evidence references. Source: chat `01a22925-221e-70c1-a250-e3287020e005`, message `msg_0f24060036679939016b0c96053e0887d2940a3b87849db23f`. Archive labels are distinct from the original text. Its statically traced reproduction was executed in this remediation; no historical execution is invented.

## 4. Actual pre-fix reproduction

`B1_R01_ExactThreeCommandPostReleaseReproduction` was added before modifying production logic and exercised actual caller staging and publication with fresh command/effect IDs and current lifecycle versions:

1. Publish the existing complete fixture: consumed `(31,19,11,0)`, released `(43,29,17,0)`, remaining `(27,31,25,37)`.
2. Publish the same unused attribution with only `CancellationEvidenceId` changed to an unrelated fresh ID. The observation is held, but the defective source replaces `State.Unused`.
3. Publish a fresh attribution revision under the original final proof: proven unused `(44,30,18,0)`, retained `(26,30,24,37)`.

The actual assertion failed: expected released `(43,29,17,0)`, actual `(44,30,18,0)`. Result: **0 passed / 1 expected failed / 0 skipped**, exit 1. The caller had published the unauthorized extra `(1,1,1,0)`. `pre-fix-b1-r01.trx`, its raw log, `repro-source`, `repro-artifacts` and the Reproduction linkage records preserve source, failure and artifacts. No pre-fix failure was fabricated or overwritten.

## 5. Root cause and correction

The old evaluator compared only the previous `Unused` record with the incoming record, then assigned the incoming record to the next state even when held. An unrelated proof ID bypassed the direct-pin comparison and erased the effective pin. A later numerically conserving reclassification could then pass. The caller checked financial totals but did not independently verify historical canonical attribution.

`EntryLifecycleState.Unused` now contains **validated canonical authority only**. `UnusedObservations` retains detached immutable candidate observations, `ValidatedUnusedHistory` retains validated pins, and `UnusedSupersessions` records a known older candidate resolved by a legitimate newer complete proof before any release. A held candidate cannot replace canonical authority. Same-proof revision/content conflicts compare against validated history, independently of intervening commands. Unresolved unrelated candidates remain held across metadata-only commands and canonical resubmission.

Delayed details can validate the original candidate when complete proof and allocation arrive. Existing newer-proof reconciliation remains usable; its specific supersession provenance persists after release and on later commands. Unknown candidates do not disappear by numerical balancing or an empty command. Existing permanent contradictions remain latched. This supplies no general production reconciliation policy or economic attribution engine.

The test-only caller retains each staged plan and its snapshot for commit revalidation. Before detached publication, commit checks receipt/version/head chains, monotonic observation/validated/supersession histories, permanent holds, canonical membership, unique per-proof validated binding, supersession provenance, lifecycle/resource totals and final-state/receipt equality. Existing private plan construction, staging recomputation, account CAS, fencing, rollback-only failure, reentry protection, ownership and effect validation remain.

## 6. Financial and contract preservation

Both equations remain exact independently for margin, monetary risk, logical allowance and protected-close allowance:

`Granted = Consumed + Released + Remaining`

`Granted = cumulative fill attribution + cumulative proven-unused entitlement + retained entitlement`

The corrected three-command sequence retains `(27,31,25,37)`, releases only `(43,29,17,0)`, preserves the original canonical pin and account availability, and publishes held observation receipts without consume/release receipts for the attempted bypass. Protected-close consumption/release stays zero. Parent lifetime grants remain charged; release does not recycle the parent budget.

Conservation is necessary but does not confer authority. Every actual release still requires valid complete canonical evidence, allocation coverage and matching identity/domain/epoch. No proportional quantity allocation, decimal/floating-point conversion, fee/pricing formula or new production persistence was introduced. Accepted `ReservationParticipation.cs`, existing T01–T18 tests, P2/F1/F2 regression files, eligibility source, arithmetic, RiskCalculator, messaging and configuration are byte-preserved relative to entry. The test-only caller is the specifically authorized extension point.

## 7. B1-R01–R15 regression mapping

All methods below are in `tests/TradeCore.UnitTests/EntryAttributionPinRemediationTests.cs`. `b1-requirement-test-mapping.json` links each requirement to actual runtime IDs, names, definitions and outcomes. Every mapped row passed in the final focused Debug selection and both full suites.

| ID | Runtime cases | Substantive coverage |
|---|---:|---|
| B1-R01 | 1 | Exact three-command published post-release failure; original pin, resources, hold, availability and receipt count |
| B1-R02 | 1 | Validated zero-release canonical pin before financial effects; alien replacement and reclassification held |
| B1-R03 | 1 | Three unrelated candidates; metadata and canonical resubmission cannot clear hold; all observations retained |
| B1-R04 | 5 | Missing, empty revision, null amounts, wrong proof and wrong generation preserve canonical pin |
| B1-R05 | 1 | Changed attribution revision after held update retains historical binding and permanent conflict |
| B1-R06 | 1 | Reconstructed immutable in-memory state, copied history, original replay and later bypass |
| B1-R07 | 4 | Independent margin/risk/logical attacks and unequal combined `(1,2,3,0)` |
| B1-R08 | 1 | `10^80` grants/allocations, including attempted one-unit exact changes |
| B1-R09 | 1 | Protected-close reclassification attempt retains all 37 protected units |
| B1-R10 | 1 | Held outcome, no effect receipts, resource version unchanged, metadata account version advances |
| B1-R11 | 1 | Receipt-first original replay preserves state/version; altered payload conflicts |
| B1-R12 | 1 | Delayed attribution; fifth fill and legitimate newer complete proof; persisted supersession survives next command |
| B1-R13 | 3 | Stale account CAS, writer fence and lifecycle versions cannot publish |
| B1-R14 | 3 | Entry-state/receipt mutation failures and participant validation failure roll back the whole caller |
| B1-R15 | 3 | Raw unauthorized effect rejected at commit; balanced forged pin rejected at staging; post-stage plan tamper rejected at commit |

The reflection tamper probes test defensive revalidation; they are not production reconciliation APIs. Existing deterministic bounded concurrency tests remain unchanged and passing. All previous T01–T18 assertions and runtime identities remain intact.

## 8. Final offline validation

| Final selection | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Expanded B1, Debug | 28 | 0 | 0 |
| Complete existing first slice, Debug | 120 | 0 | 0 |
| Accepted reservation regressions, Debug | 126 | 0 | 0 |
| Complete TradeCore.UnitTests, Debug | 1,596 | 0 | 0 |
| Complete TradeCore.UnitTests, Release | 1,596 | 0 | 0 |

Selections overlap; they are not additive unique totals. `resumed-final-*` and `resumed-complete-*` logs/TRXs are final. Complete Debug ran 23:40:27–23:40:36 Dubai; complete Release 23:41:44–23:41:57. Raw TRX times and counters take precedence over rounded descriptions. Final nonincremental Debug and Release builds each report **zero warnings/errors**, no restore, shared compilation and node reuse disabled. Commands, arguments, timestamps and process exit codes are in `commands.jsonl` and `exits.jsonl`. No database-backed integration test project or provider connection was run.

## 9. Runtime identity comparison

Raw final TRXs were parsed against definitions and the earlier raw Debug/Release baseline, not just displayed totals. All **1,568** previous IDs, names and methods remain; all **1,448** earlier foundation IDs remain. Exactly **28** new IDs equal the complete B1 focused selection. Final unique total **1,596**, zero missing/duplicate/nonpassing IDs, identical complete Debug/Release sets and metadata. Existing 120 first-slice and 126 accepted reservation selections retain exactly their prior identity sets. See `final-test-summary.json`, final `*-identities.json`, explicit new/missing inventories and B1 mapping.

## 10. Intermediate failures and stale-artifact diagnostic

All original and intermediate evidence remains. Besides the expected pre-fix failure, initial provisional runs passed 27 B1 and 120 first-slice cases before the last refinements. Those are historical intermediate results, not final-source validation. The record-179611 storage stop prevented final checks on that turn.

On resumption an incremental Debug build succeeded, but provenance correctly failed on `EntryAttributionPinRemediationTests.cs`: compiled PDB checksum `9BFD6C2C081C24415A111AB9512F41CA5470D9783EA2E270C142CFF451DDC182` versus current source `854F6C8AD3F6EC40DDEE64E343F4E413DB688F26EDA3F6AC3C1BB81DDC60A6F0`. The previous turn had overlapping Debug build invocations while the last test case was being added; its successful logs alone did not establish final-source provenance. The resumed incremental build left that stale artifact in place. No final tests ran against it.

`resumed-initial-provenance-failure.json` and `final-verified-artifacts/Debug` retain the mismatch. A serial **nonincremental** Debug rebuild corrected it, followed by verified linkage and all final Debug tests. Release was also rebuilt nonincrementally, linked and tested serially. Final source was not modified to obtain passing results. No test assertion was removed or weakened. All process exits and verification diagnostics are disclosed.

## 11. Source/DLL/PDB provenance

Final `final-resumed-artifacts/Debug` and `/Release`: **16 DLL/PDB pairs**, **312 matched physical source-document occurrences**, **four explicit exclusions**. Each pair's PE CodeView GUID/stamp/age matches its portable PDB identity; each physical document checksum matches actual compiled source. The two exclusions per configuration are the external Test SDK program and virtual generated DbMigrator program. There are no unexplained exclusions. Final build-output artifacts match retained artifact hashes, and the final project-source hashes match the final snapshots.

Pre-fix reproduction: **8 pairs / 156 matched occurrences / two exclusions**, checked against `repro-source`, including generated sources preserved before production changes. Linkage records distinguish pre-fix source from current source. Final generated document snapshots are retained separately from the 283 project-file inventory. These checks establish local source/artifact/evidence consistency, not immutable historical execution attestation, authenticated provider evidence or backup certification.

## 12. Preservation and evidence sealing

All **7,491** inventoried pre-existing evidence files were rehashed with **zero hash/length mismatches and zero inventory-membership differences**. This includes first-slice directory **1,632 files**, whose **1,631-entry** seal excludes its own seal file. The earlier referenced **4,419** original/P2/F1F2 evidence files also match. Other inventoried directories and exact counts are in `prior-preservation-summary.json`; these are E: evidence files, not historical repositories accessed elsewhere.

All 280 original source snapshots and 282 resume snapshots remain retained. **274 unrelated entry project paths** remain byte-identical; four shared document tails are preserved additively. The accepted reservation source, earlier acceptance archive, existing T01–T18 test files and P2/F1/F2 tests are unchanged. `source-preservation-summary.json` and `changed-project-files.json` record the exact permitted differences and additions. Raw failures, original TRXs and all intermediate artifacts are retained.

`final-source-manifest.json` inventories project files and `final-source` contains their snapshots; generated compiled documents have a separate manifest. `sealed-evidence-manifest.json` inventories the completed evidence tree excluding its own seal; `seal-summary.json` records the resulting count and seal hash and is necessarily excluded to avoid self-reference. The final sealing check rehashes each sealed member and checks exact membership. Final repository/storage records and source/artifact verification results are included. Exact final counts and samples are in the sealed JSON records; no independent backup claim follows.

## 13. Exact remediation changes

Six existing entry paths changed during the complete remediation assignment:

- `src/TradeCore.Application/FinancialArithmetic/Reservations/EntryCancellationConformance.cs`: canonical attribution, candidate/history/supersession separation and held-observation authority checks.
- `tests/TradeCore.UnitTests/OfflineReservationTransaction.cs`: staged-plan and immutable attribution-history validation before publication.
- `docs/PROJECT_STATUS.md`, `docs/ROADMAP.md`, `docs/DECISIONS.md`, `docs/DEVELOPER_HANDOFF.md`: additive authorization, progress, stop/resume context and final checkpoint.

Three project paths were added: `tests/TradeCore.UnitTests/EntryAttributionPinRemediationTests.cs`, the exact independent-review archive, and this report. Existing incoming untracked implementation, assignment and acceptance documents were preserved. Evidence additions remain ignored under the existing `bin` rule. No dependency, configuration, migration, production writer or messaging changes.

## 14. Remaining boundaries

No implementation or validation blocker remains within this bounded remediation. **Independent acceptance remains mandatory** and cannot be performed by this author. Current REQUEST CHANGES is not silently replaced by acceptance. Trusted-host evidence validation remains pure/offline; no production authentication, durable persistence/recovery or economic attribution policy is certified.

Broader 3B.0/3B.1 remain incomplete outside the delivered subset. 3B.2 remains design only; 3B.3–3B.5, arithmetic-program Stage 4/full finance, committed financial and integrated paper acceptance remain gated. D06 retry budgets and D12 recovery objectives remain unapproved. No Cross/Isolated implementation or later stage begins.

Future user-level Cross/Isolated safety controls remain requirements/proposals: selected stop-loss conditions blocking additional exposure, aggregate open/pending risk, free-margin buffers, liquidation-distance safeguards, stop-progress and separate stop/resume thresholds, and isolated-margin protection policies. No illustrative threshold becomes a production default. Staged entries, Hedge, Forex, six period profit/loss gates, Stop/Play, independent messaging/signal parsing and all preserved product requirements remain unchanged. No provider, exchange, trading, database, credential, installation, cleanup or Git-history operations occurred.

## 15. Next separately authorized action

Authorize an independently attributable **nonauthor B1 remediation acceptance review** of this final working tree and sealed evidence. Review the exact prior B1 finding, actual failed reproduction, canonical/history/hold rules, all B1-R01–R15 assertions, preserved P2/F1/F2 and T01–T18 behavior, raw final TRXs/identities, source/DLL/PDB linkage, stale-artifact diagnostic and preservation/seal records. Verify the actual current checkpoint and establish the applicable owner-authorized storage baseline before work. This author must not accept their own correction. No subsequent implementation slice follows automatically.
