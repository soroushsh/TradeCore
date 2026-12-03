# Stage 3B.1 first-slice implementation report — 2026-11-30

**STAGE 3B.1 FIRST SLICE IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REVIEW**

Author: Codex `/root`, implementing member of the existing interchangeable sequential team. This is an implementation/validation report, not independent acceptance. Owner authority: attachment `1eb89abf-9c49-4ece-b2f9-7cbf8389f093/Pasted text.txt`. [Bounded assignment and exact S1–S3 selections](PHASE5_STAGE3B1_FIRST_SLICE_ASSIGNMENT.md). The previous [ACCEPTED — OFFLINE STAGE 3B SLICE ONLY](PHASE5_STAGE3B_OFFLINE_FINAL_ACCEPTANCE.md) verdict, including P2-01/P2-02/F1/F2 closure, is preserved without reopening or broadening it.

Evidence root throughout this report: **E:\Development\TradeCore\bin\Stage3B1-20261130T0010Z-1eb89abf**. Directory names are evidence identifiers; actual UTC execution times are recorded in the JSON/TRX/log records. The report date uses Asia/Dubai.

## 1. Entry checkpoint and storage preflight

Actual root `E:\Development\TradeCore`, branch `main`, HEAD `bbdc76ef0367b3d3fd1f1f183334eae9da4ceb6e`, one worktree, zero staged paths, 275 tracked/untracked nonignored project files. Incoming work exactly matched four modified shared documents and two new assignment/acceptance documents. Their contents were snapshotted before edits. No unexpected implementation drift was found: 209 non-documentation paths in the retained F1/F2 final source manifest matched entry hashes. Broader Git/checkpoint documentation is retained separately; this comparison does not expand that older manifest's membership.

Fresh baseline: latest System record **179576**; recorded preflight C: **6,236,831,744 bytes**, E: **874,960,072,704 bytes**. This is the exact `preflight.json` sample; an earlier inspection sample and the in-progress milestone sampled slightly different C: values. The enforced invocation gate is **5,637,144,576 bytes** (5 GiB + 256 MiB). Task authorization explicitly acknowledges historical bad-block records through 179576. Guarded child execution monitors new relevant storage events and available space, stops on a gate failure, and terminates its child on an exception. No new matching error or encountered I/O/CRC/filesystem failure was observed. Final samples are in `storage-summary.json`; no disk-health or independent-backup certification is made.

Entry preservation: 275 source snapshots, accepted 1,448 runtime test identities, 880 existing DLL/PDB artifacts and a 4,419-file prior-evidence hash inventory. No earlier evidence directory was overwritten.

## 2. Approved decisions applied

| Decision | Owner-approved implementation boundary |
|---|---|
| S1 / D01 | Positive configurable minutes, existing default 30, exact half-open eligibility interval; deadline equality expires. Checked deadline addition; earliest supplied mandatory parent/stage deadline. Pin original receipt/configuration/evidence/operation; no automatic extension or re-origin. Expiration latches; backward/pre-origin/non-UTC evaluation blocks entry. Actual fills remain recordable. Expiration itself releases nothing. |
| S2 / D02 | Complete final owned order proof covers cumulative exact fills through effective cancellation. Requests/ACK/UNKNOWN/local absence or flatness cannot authorize release. Fill and cancellation arrival orders reconcile deterministically. Missing details hold; contradictions retain evidence and prevent additional financial effects. Stable operation IDs, receipt-first replay, altered-payload conflict, no duplicate consume/release. |
| S3 / D02/D09 | Host-supplied immutable exact per-fill/proven-unused vectors bound to admission/order/generation/epoch/domain and attribution revision. Validate quantity/identity coverage and four-dimensional conservation. Retain uncertain remainder and every protected-close unit. No quantity-proportional formula, pricing, fee invention or general financial attribution model. |

These approvals cover this first slice only. D06 retry budgets and D12 RPO/RTO remain unapproved proposals. Trusted-host consistency checking supplies no production authentication or provider-evidence verification.

## 3. Exact implementation scope

Pure immutable receipt and eligibility evaluation; immutable owned order/fill/cancellation/attribution facts; a pure validated lifecycle preparation; and integration into the existing synchronized **test-only** caller. No DI registration, endpoint, scheduler, worker, provider call, database transaction, schema, migration, production store or financial posting integration.

`EntryFacts<T>` copies input collections and implements ordered structural payload equality. `EntryLifecyclePlan` has private construction, get-only state/effects and independent `IsValidFor` recomputation against the current coherent snapshot. Zero vectors create no zero-amount reservation commands. The accepted reservation participant supplies all actual resource transitions and remains byte-identical.

## 4. Changed and new files

Compared with entry, six existing project files were edited:

- `tests/TradeCore.UnitTests/OfflineReservationTransaction.cs`: narrowly extend the existing backing/snapshot/publication with lifecycle state and receipts; retain its gate, closure, hooks, account CAS and writer fencing.
- `docs/PROJECT_STATUS.md`, `docs/ROADMAP.md`, `docs/DECISIONS.md`, `docs/DEVELOPER_HANDOFF.md`: additive authorization, milestone and final checkpoint records.
- `docs/PHASE5_STAGE3B1_FIRST_SLICE_ASSIGNMENT.md`: additive owner disposition and execution outcome; original proposal retained verbatim as a historical tail.

Five project files are new in this implementation assignment:

- `src/TradeCore.Application/FinancialArithmetic/Reservations/EntryEligibility.cs`.
- `src/TradeCore.Application/FinancialArithmetic/Reservations/EntryCancellationConformance.cs`.
- `tests/TradeCore.UnitTests/EntryEligibilityTests.cs`.
- `tests/TradeCore.UnitTests/EntryCancellationConformanceTests.cs`.
- This implementation report.

The incoming new `docs/PHASE5_STAGE3B_OFFLINE_FINAL_ACCEPTANCE.md` is byte-preserved. All 269 entry paths outside the six permitted existing-file edits are byte-preserved, including `ReservationParticipation.cs`, arithmetic, exchange contracts, paper state machine, settlement, retained tests, RiskCalculator, messaging and configuration. Exact hashes/inventory: `changed-project-files.json`, `final-source-manifest.json`, `preservation-summary.json`.

## 5. Contract and state transitions

| Facts/command | Result and provisional effects |
|---|---|
| Valid original receipt, time before deadline | Eligible unless cancellation or reconciliation prevents new entry. `CanEnter` combines local eligibility, no reconciliation hold and no cancellation request. |
| Equality/after deadline | Expiration latched; no financial effect. Invalid chronology reports a distinct eligibility hold and retains the latest trusted evaluation boundary. |
| Request, transport ACK, UNKNOWN | Record owned evidence; no release authority. Local caller flat flags cannot establish proof for the adapter. |
| Valid fill + exact attribution | Consume the difference from cumulative already-accounted attribution once. Eligibility expiration does not discard the execution. |
| Valid fill with missing/invalid attribution | Commit an explicit observation/hold receipt, retain the observation, stage no financial effect; this is not a financial-success receipt. |
| Final proof before covered details | Pending reconciliation; no release. Later complete detail can resolve the hold. |
| Complete final proof + exact attribution | Consume any reconciled unpaid allocation, then release only the independently verified nonprotected proven-unused delta. Retain all protected/uncertain obligations. |
| Stale/incomplete/contradictory facts | Hold/conflict/reject as appropriate; alien actual order facts reject, invalid attribution retains valid observations in hold. Altered duplicate fill/attribution or contradictory final revision latches reconciliation. |
| Contradiction after prior release | Preserve conflicting actual evidence; no new consume/release, no automatic collateral repair, no false flatness or entry growth. Separate reconciliation authority remains required. |
| Original operation replay | Historical immutable receipt before current time/version/direction checks, subject to ownership/fencing. Changed payload conflicts. |

Distinct command/consume/release IDs are pinned in receipts, including unused effect IDs from metadata-only commands. Metadata-only commits advance account version. Under the caller gate, preparation is recomputed before effects; the existing reservation participant revalidates every effect. Any mutation failure makes the whole caller rollback-only. Other-participant validation and dictionary allocations precede detached publication. Later unrelated financial effects inconsistent with lifecycle totals abort the whole caller at commit. Public staging/resolve/commit/rollback/fact mutation reject reentry during staging/validation and after closure.

## 6. Financial invariant analysis

For every applicable dimension, supplied classification must satisfy:

`Granted = Consumed + Released + Remaining`

`Granted = cumulative fill attribution + cumulative proven-unused entitlement + retained entitlement`

`Remaining before a new release = still-proven-unused + retained`

Previously consumed/released totals must match lifecycle receipts; classified deltas must be nonnegative and fit current remaining entitlement. Altered unused classification under the same cancellation proof cannot silently convert retained buffers into another release. Fill identity and quantity coverage bind allocation once; changed duplicates hold rather than consume again. Sum equality verifies consistency of supplied disjoint allocations, not their economic derivation.

Representative unequal resource fixture, in exact native units:

| Dimension | Granted | Consumed for quantity 4 | Proven unused for cancelled quantity 6 | Retained |
|---|---:|---:|---:|---:|
| Margin | 101 | 31 | 43 | 27 |
| Risk | 79 | 19 | 29 | 31 |
| Logical | 53 | 11 | 17 | 25 |
| ProtectedClose | 37 | 0 | 0 | 37 |

The tests also multiply these grants by `10^80` and partition fill quantities using unequal nonproportional allocation vectors; no decimal/float conversion or rounding is used. Consumption restores no availability; release restores only its exact vector. Availability remains nonnegative; original granted parent-risk totals remain charged after release. Domain/profile/epoch compatibility, immutable receipt history, account CAS, fencing, ONE-WAY V1, admission-only direction gates and unsupported successor rejection are inherited unchanged. No PR-16 extension boundary is implemented or weakened.

## 7. T01–T18 requirement-to-test mapping

Methods below are in the two new test classes; theories expand to actual runtime IDs. `requirement-test-mapping.json` gives every matching test name/ID/outcome, including methods spanning several requirement IDs.

| ID | Implemented test methods / substantive assertions |
|---|---|
| T01 | `T01_ExactTickBoundary`: default/custom minutes, one tick before/equal/after. |
| T02 | `T02_ProcessingCannotReplaceOrigin`, `T02_T17_EarliestMandatoryDeadline`: original anchor across delivery/approval/edit/activation/copy/retry/Play, earliest mandatory cap and attempted origin replacement rejection. |
| T03 | `T03_InvalidReceiptRejected`, `T03_BackwardClockBlocksAndNeverUnlatchesExpiry`, `T03_T10_T11_AlienFactsRejectBeforeMutation`: invalid duration/overflow/identity/evidence/configuration/revision/UTC, no grants/receipts changed. |
| T04 | `T04_ExpiryAndRequestChangeNoResources`: both request/expiry orders, protection and every balance/receipt checked. |
| T05 | `T05_T07_T12_ExactLatePartialFillAndUnusedRelease`, `T05_MissingAttributionAndBackwardClockRetainFillUntilExactAttributionArrives`, `T05_ExecutionAfterExpiryAndCancellationRequestStillConsumesExactlyOnce`: late observation and actual post-expiry/post-request execution, held accounting and exact eventual consume, no duplicate. |
| T06 | `T06_PreliminaryOrMissingProofNeverReleases`, `T06_LocalAbsenceTimeoutAndFlatFlagsCannotEstablishCancellation`: request/ACK/UNKNOWN/missing position/lease/forged local flat authority release nothing. |
| T07 | `T05_T07_T12_ExactLatePartialFillAndUnusedRelease`: exact 10/4/6 quantity reconciliation; unequal vectors, retained/protected resources and parent grant. LONG and SHORT. |
| T08 | `T08_FifthFillRequiresNewCompleteProof`: stale 4/6 holds against five fills, complete newer 5/5 reconciles. |
| T09 | `T09_BothObservationOrdersConverge`: proof-before-fill versus fill-before-proof, no early release, identical accounting. |
| T10 | `T10_IncompleteFinalEvidenceHolds`, `T10_AlteredFillAndOverfillAreRetainedInPermanentHold`, `T10_StaleProofAfterNewerIncompleteProofCannotRelease`, `T10_ContradictoryFinalRevisionRetainsBothFactsAndReleasesNothing`, alien-fact theory: coverage, duplicate IDs, revision, effective time, quantities, order generation and conflicts. |
| T11 | `T11_InvalidAttributionRetainsObservationsWithoutPosting`, `T11_PinnedUnusedRevisionCannotReclassifyRetainedResources`, `T11_AlteredDuplicateAttributionCannotConsumeAgain`, alien-fact theory: missing/negative/overlarge/overlapping/protected/spent-mix/quantity/profile/epoch/revision errors, retained valid observations. |
| T12 | `T12_NonproportionalFillPartitionsConserveSameExactGrant` plus T05/T07/T12 large fixture: four unequal dimensions, `10^80`, exact fill partitions and complete conservation. |
| T13 | `T13_ReplayPrecedesCurrentVersionTimeAndDirectionAndPayloadConflicts`, `T13_UnusedEffectIdsRemainReservedAcrossMetadataOnlyCommands`: original receipt, altered-payload conflict, duplicate consumption/release avoidance, reserved IDs. |
| T14 | `T14_ForcedFillCancelCompetitionAndFreshRetry` (both winners), `T14_MetadataOnlyPublicationContendsOnAccountCas`: barriers/events with bounded waits, exactly one stale caller loses publication, fresh retry reconciles. No sleeps. |
| T15 | `T15_EveryPartialMutationRollsBackWholeCaller`, `T15_FailureInsideSecondFinancialEffectRollsBackEarlierConsumption`: every reservation/lifecycle/receipt mutation, second effect and other participant failure; state/availability/receipt/marker/parent grant preserved, retry succeeds. |
| T16 | `T16_ReentryRejectsAndCannotPublish`, `T16_ValidationReentryAbortsWholeCaller`, `T16_StalePreparedPlansCannotPublish`, `T16_DetachedPublicationAndInputCollectionsCannotMutateHistory`, `T16_UnrelatedFinancialEffectsAfterLifecycleStagingCannotPublishInconsistentHistory`, `T16_AccountChangeAfterPreparationAndFenceChangeAfterStagingLosePublication`: closure/reentry, current facts/version/account/fence checks, private plan construction and detached publication. |
| T17 | `T02_T17_EarliestMandatoryDeadline`, `T17_ReleasedResourcesDoNotRecycleLifetimeParentGrant`: separate stage identities under supplied parent cap and no lifetime-grant recycling. |
| T18 | `T18_ReconstructedFactsReplayAndContradictionAfterReleaseLatchesHold`, `T18_ChangedFinalEvidenceIsRetainedAfterReleaseWithoutRepair`, `T18_ReconstructedCallerSnapshotRetainsOriginalReceiptsAndAccounting`: rebuilt immutable in-memory snapshot, original receipt/fills/cancelled quantity/totals/protection/history, contradictory evidence retained without automatic repair. No durable recovery claim. |

## 8. Focused and reservation regression results

Final `verified-first-slice-debug.trx`: **120 passed / 0 failed / 0 skipped**.

Final `verified-all-reservations-debug.trx`: **126 passed / 0 failed / 0 skipped**, preserving all accepted reservation participation/remediation/lifecycle tests and assertions. These and the focused tests overlap the complete unit suite; they are not additional unique suite totals.

## 9. Complete Debug/Release results

Final `verified-complete-debug.trx` and `verified-complete-release.trx`: **1,568 passed / 0 failed / 0 skipped each**. Only the complete authorized `TradeCore.UnitTests` project was run. Database-backed integration projects were not executed; no external trading provider was contacted. `validate.ps1`, `commands.jsonl`, `exits.jsonl` and corresponding logs retain exact commands/environment/exit codes.

## 10. Baseline and new identities

**1,448 prior runtime IDs retained; 120 new; zero missing.** Final Debug/Release runtime ID sets match exactly, with no duplicates, failed or skipped IDs. New tests are the two first-slice classes. `verified-test-summary.json`, `verified-complete-*-identities.json`, `*-new-identities.json`, `*-missing-identities.json`, original `baseline-identities.json` and raw TRXs provide the comparison. The initial 117-case focused / 1,565-case full runs are retained separately; the final three added cases explain the increase to 120 / 1,568.

## 11. Build warnings/errors and diagnostic history

Final `verified-debug-build.log` / `verified-release-build.log`: **zero warnings, zero errors**. No restore, install or SDK/dependency change. An earlier successful initial build had one CS8604 nullable warning; the proved nonnull unused vector is now pattern-bound before subtraction. Intermediate/final build logs preserve this history rather than replacing it.

One intermediate added test run (`final-first-slice-debug.trx`) recorded **119 passes / one failure / zero skips**. Its new late-execution fixture reused the same evidence ID for a cancellation request and a different final confirmation. The adapter correctly latched a changed-payload hold. The fixture now supplies a distinct request-evidence ID while preserving the cancellation identity; production rules were not relaxed. Failed source and binaries are retained under `fixture-failure-source` / `fixture-failure-artifacts`. The corrected run is the final 120/0/0 result. No unexplained failure or skip remains.

During implementation review, explicit guards/tests were also added for retained-buffer reclassification and unrelated post-lifecycle financial mutation. Those checks prevent additional unproved release or inconsistent caller publication; they do not replace accepted accounting behavior.

## 12. Source/artifact provenance

`final-verified-artifacts/Debug` and `/Release` contain final TradeCore DLL/PDB copies. `Debug-final-linkage-summary.json`, `Release-final-linkage-summary.json` and detailed document records verify **16 DLL/PDB pairs, 310 matching physical source-document occurrences, four explicit external/virtual generated-document exclusions** across both configurations. Portable PDB document checksums match current physical source; CodeView GUID/stamp/age match the paired PDB identity. Final source snapshots/hashes are in `final-source` and `final-source-manifest.json`.

Earlier `final-artifacts` and unsuffixed linkage records belong to the initial passing 117/1,565-case validation. Failed-fixture artifacts belong to the disclosed intermediate run. All are retained separately. These are local source/artifact consistency checks, not independent acceptance, immutable historical attestation or backup verification.

## 13. Evidence and preservation

`preservation-summary.json` verifies **4,419 prior evidence files unchanged**, **880 entry artifacts retained**, **275 entry source snapshots intact**, **269 unrelated entry paths unchanged**, **five full historical documentation tails intact**, the accepted reservation source and the incoming exact acceptance archive byte-identical. `sealed-evidence-manifest.json` inventories final evidence files except itself; the finalizer rehashes its entries and all final project paths. `final-checkpoint.json`, `changed-project-files.json`, `final-git-status.txt`, diff checks and `storage-summary.json` record closure.

Generated output/temp/CLI/test-only empty APPDATA remain on E: under the existing authorized configuration. No actual User Secrets were read, altered or invented. No obsolete repository, F: backup or legacy cleanup was accessed. No Git commit/push/reset/checkout, installation, database or trading action occurred.

## 14. Remaining limitations and blockers

New first-slice functionality remains **pending independent acceptance**. It proves consistency of trusted supplied facts and vectors, not provider authenticity or economic attribution. All protected resources remain retained even if apparently flat. Contradictory post-release evidence requires separately authorized reconciliation; no collateral reconstruction/ledger repair is implemented. In-memory reconstruction and caller atomicity do not establish PostgreSQL isolation, durability, crash recovery or production authentication.

Broader **3B.0** durable/certificate/provenance contracts remain incomplete. **3B.1** remains partial: successor failure, authenticated profile/history/replay/recovery, detailed resource/dependency and complete aggregate requirements remain. **3B.2** is design only; no schema/security implementation. **3B.3–3B.5** remain gated by accepted prerequisites, persistent authority, recovery/evidence and independent review. **Arithmetic Stage 4, exact financial posting/full store, integrated paper and Phase 5 remain incomplete.** D06/D12, runtime security/browser verification, physical/account-wide capacity, storage/backup limitations and all documented product requirements remain preserved.

No production scheduler, adapters, Telegram, Cross Margin, staged execution/allocation model, Hedge, Forex, live trading, credentials, database migration/write, Docker, Redis or RabbitMQ is enabled. Independent messaging/parsing, all six profit/loss period gates, Stop/Play, exact finance, protected reductions and paper-first/no-withdrawal/live-disabled requirements remain future gates.

## 15. Final repository and storage status

Final expected verified checkpoint: same root/main/HEAD, one worktree, zero staged paths; **five modified tracked / seven untracked project paths**, **280 project files**, **11 changed/new relative to entry**. Five existing document tails remain byte-preserved. No Git history mutation. `final-checkpoint.json` is authoritative for actual closure, and `storage-summary.json` records actual final C:/E: bytes, minimum sampled C: headroom, baseline/latest System record and new relevant error count. All sampled invocations stayed above the floor plus allowance; no new relevant error was observed. Preserve this evidence and all earlier evidence. Disk health and independent backup remain uncertified.

## 16. Exact recommended next independent-review assignment

Authorize an independently attributable nonauthor to review **only the bounded Stage 3B.1 first-slice implementation** in `E:\Development\TradeCore`, `main`, source HEAD `bbdc76ef0367b3d3fd1f1f183334eae9da4ceb6e` plus the final uncommitted snapshot identified by this evidence directory's `final-source-manifest.json`. Inspect both new production contracts, the extended existing test caller and both new test classes; verify S1–S3, T01–T18 actual coverage, immutable/private prepared construction, independent staging revalidation, exact attribution/protection/conservation, late-fill and cancellation ordering, observation-hold versus financial-success semantics, receipt-first replay/payload conflicts, account CAS/fencing, deterministic competition, reentry rejection, detached publication and whole-caller rollback. Check all 1,448 prior IDs, the 120 additions, final equal 1,568-ID Debug/Release sets, raw diagnostic disclosures, final build counts, source/DLL/PDB linkage and preservation/sealed manifests. Apply the governing storage preflight and task-specific continuation authorization; do not presume this implementation assignment transfers general execution authority. Issue an independent scoped verdict with concrete findings. Do not reopen P2-01/P2-02/F1/F2 without regression evidence; do not claim complete 3B.0/3B.1/Phase 5 acceptance or start a subsequent slice, database/security work, recovery worker or trading. Any fresh execution requires that review's explicit bounded authorization.

The implementation author stops after this report and evidence closure. No independent acceptance is issued and no next slice starts automatically.
