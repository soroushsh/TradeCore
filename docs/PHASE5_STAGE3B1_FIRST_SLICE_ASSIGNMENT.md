## Stage 3B.1 first slice implemented and validated — 2026-11-30 (current checkpoint)

**STAGE 3B.1 FIRST SLICE IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REVIEW**

Owner-authorized S1–S3 first-slice implementation and offline validation are complete; no self-acceptance. [Full 16-part implementation report, T01–T18 mapping, exact file inventory and next-review assignment](PHASE5_STAGE3B1_FIRST_SLICE_IMPLEMENTATION.md). Pure original-receipt eligibility and owned cancellation/fill/attribution contracts now integrate into the existing test-only atomic caller. Expiry releases nothing, actual late fills are retained, complete final proof gates exact nonprotected unused release, uncertain/protected obligations remain, and inconsistent facts hold. Existing `ReservationParticipation.cs` stays byte-identical; prior **ACCEPTED — OFFLINE STAGE 3B SLICE ONLY** and P2-01/P2-02/F1/F2 closure remain unchanged.

Final fresh results: **120 focused / 126 retained reservation / 1,568 complete Debug / 1,568 complete Release passes**, zero final failures/skips. Subsets overlap. All **1,448** prior IDs retained, **120** new, zero missing, identical Debug/Release IDs; final builds zero warnings/errors. Initial one-warning build and an intermediate 119-pass/one-failure fixture run are disclosed and preserved: the fixture reused a request-evidence ID for changed final evidence; correcting the fixture ID preserved production conflict rules. Final provenance: **16 DLL/PDB pairs, 310 matched source-document occurrences, four explicit exclusions**. Evidence: `E:\Development\TradeCore\bin\Stage3B1-20261130T0010Z-1eb89abf`; final `verified-*` logs/TRXs, `verified-test-summary.json`, `requirement-test-mapping.json`, final linkage, preservation/source/sealed inventories and storage/checkpoint records. Earlier evidence remains retained.

Same authoritative root/main/HEAD `bbdc76ef0367b3d3fd1f1f183334eae9da4ceb6e`, one worktree, zero staged paths; final closure checks target five modified tracked/seven untracked paths and 280 project files (11 edits/new relative to 275-file entry). Five historical document tails and incoming acceptance archive preserved. Fresh storage baseline **179576**, exact preflight C: **6,236,831,744 bytes**; guarded invocations preserve >=5 GiB +256 MiB. No new relevant storage/I/O/CRC/filesystem failure observed; final actual bytes/record/samples are in `storage-summary.json`. Disk health/independent backup remain uncertified. No installation/restore, real secrets, database/integration/provider/trading, cleanup, legacy/F: access or Git history mutation.

**Next gate: separately authorized, independently attributable nonauthor review of this bounded slice and its evidence, using report section 16. Stop here; no next slice automatically.** Broader 3B.0 remains incomplete; 3B.1 is partial and newly implemented subset unaccepted; 3B.2 design only; 3B.3–3B.5, arithmetic Stage 4/full finance, integrated paper and complete Phase 5 remain gated/incomplete. D06 retry budgets/D12 recovery objectives remain unapproved. All deferred product, runtime/browser, permission, capacity, durability and storage/backup requirements are preserved. Team members remain interchangeable/sequential, with no author accepting their own implementation.

---
## Stage 3B.1 first slice authorized and under implementation — 2026-11-30

Owner assignment `1eb89abf-9c49-4ece-b2f9-7cbf8389f093/Pasted text.txt` explicitly approves implementation/offline validation of [the bounded assignment](PHASE5_STAGE3B1_FIRST_SLICE_ASSIGNMENT.md). S1, S2 and S3 are OWNER APPROVED for this first slice only: exact deadline equality, original trusted receipt and earliest mandatory deadline/no automatic extension; complete owned final cancellation/fill proof with UNKNOWN retaining resources; pinned exact attribution with every protected-close component retained and no inferred financial proportions. D06 retry budgets and D12 recovery objectives remain unapproved. This supersedes the historical pending-S1–S3/next-authorization labels only for this bounded work.

Entry matched `E:\Development\TradeCore`, `main`, `bbdc76ef0367b3d3fd1f1f183334eae9da4ceb6e`, one worktree, 275 files and precisely four modified/two new documentation paths. Incoming work preserved. Fresh storage baseline System record 179576, C: 6,237,765,632 bytes; preserve >=5 GiB plus 256 MiB invocation allowance and stop on new relevant storage/I/O/CRC/filesystem errors. Historical bad blocks are acknowledged under this task-specific authorization; disk/independent backup remain uncertified. Evidence root: `bin/Stage3B1-20261130T0010Z-1eb89abf` (entry source/identity/prior-evidence inventories, existing artifacts, guarded validation). No cleanup/storage configuration change.

Pure eligibility/evidence/attribution contracts and test-only atomic caller integration are implemented provisionally; checks are in progress, with no implementation-complete or independent acceptance claim. Accepted `ReservationParticipation.cs` remains byte-identical. No PostgreSQL, production authentication/persistence, financial formulas/postings, scheduler, trading, installation, credentials or Git mutation. Prior **ACCEPTED — OFFLINE STAGE 3B SLICE ONLY** remains unchanged; broader 3B.0/3B.1 and Phase 5 remain incomplete; 3B.2 design only and 3B.3–3B.5/Stage 4 remain gated. Team members remain interchangeable/sequential; authors cannot independently accept their changes. Next: complete bounded validation, document results, then separately authorized nonauthor review; no next slice automatically.

---
# First bounded Stage 3B.1 assignment proposal — 2026-11-30

**PROPOSAL ONLY — READY FOR SCOPED OWNER AUTHORIZATION. No implementation or Stage 3B.1 acceptance has occurred.**

Authority for this document: Owner assignment `4e4b14c0-6a6b-4baa-8f33-64d1e6ca639b/Pasted text.txt`, documentation only. Entry repository `E:\Development\TradeCore`, `main`, HEAD `bbdc76ef0367b3d3fd1f1f183334eae9da4ceb6e`, clean, 273 project files. The [exact prior independent report](PHASE5_STAGE3B_OFFLINE_FINAL_ACCEPTANCE.md) accepts the delivered offline reservation slice, including P2-01/P2-02 and F1/F2. It does not accept all broader 3B.0 requirements or complete Stage 3B.1.

This narrows the [design-preparation conformance matrix](PHASE5_STAGE3B_DESIGN_PREPARATION.md) and [pending register](PHASE5_STAGE3B_PENDING_DECISIONS.md). It does not repeat the Phase 5 assessment, rewrite the shared agreement, or approve any new policy. Two interchangeable team members continue sequentially in the same repository; implementation authors cannot independently accept their resulting changes.

## 1. Smallest coherent boundary

Propose one pure entry-lifecycle evaluator plus integration into the existing **test-only caller transaction**. Its bounded subject is one owned parent/stage/order/reservation in one exact accounting domain and pinned epoch, ONE-WAY V1. Existing multi-parent reservation behavior remains protected by the retained suite. No new resource domain, financial pricing model or production service is introduced.

The evaluator receives immutable trusted host facts, determines local entry eligibility, retains actual fill observations, and prepares only the exact nonprotected unused release supported by reconciled cancellation evidence. It never begins/commits a transaction. The test caller stages lifecycle state, evidence/receipts and accepted reservation changes together and publishes them once under its existing gate/CAS/fence discipline.

Deadline logic without cancellation/fill facts could incorrectly imply that expiration frees resources. Cancellation logic without exact attribution could refund spent amounts. Include those checks together, but **retain every protected-close allowance** in this first adapter. Successful protected release, certified flatness and general financial attribution remain later work. This restriction adds no weaker path to the accepted participant.

The result is a meaningful partial 3B.1 deliverable: typed deadline/evidence contracts, deterministic interleaving semantics, rejection of unproved release, and simulated whole-caller atomicity. It is not an economically complete entry-fill adapter or full 3B.1 conformance.

## 2. Approved constraints reused without reconfirmation

- Configurable positive expiration in minutes, default **30 minutes from trusted validated signal receipt**, with no automatic extension. Repeated delivery, delayed approval, retries, stage activation, restart and Play cannot create a new origin.
- Confirmed unused remainder may be released; filled exposure, actual fees/history and protection survive cancellation/expiry. UNKNOWN does not authorize release.
- Stable original command/operation identity, ownership, receipt-first replay and changed-payload conflict; ONE-WAY V1 with no implicit legs, reversal, mode conversion or unrelated-parent merge.
- Parent lifetime risk grants include filled/pending/UNKNOWN commitments and prior released grants. Account availability restoration cannot recycle parent allocation.
- Exact ProfileId/ProfileVersion/ProfileHash compatibility and pinned reservation epoch; four nonconvertible dimensions and exact arithmetic. No decimal/float approximation or dimension conversion.
- Caller owns all publication. Preserve lifecycle closure, reentry rejection, rollback-only staging failures, detached dictionaries, account CAS and writer fencing.

Approved defaults elsewhere, including Follow Signal/Isolated fallback/reject-notify and 30/70 or 20/30/50 stage allocations, remain approved but are not implemented by this slice. The slice introduces no expiration opt-out, settings precedence, stage-trigger or allocation model.

## 3. Only owner decisions needed for this slice

All three selections below are **PROPOSED — PENDING OWNER APPROVAL**. Record explicit dispositions with the scoped implementation authorization. Existing approved defaults above need no reconfirmation.

| Selection | Precise recommendation | Why this slice needs it |
|---|---|---|
| **S1 — D01 deadline boundary and trusted time** | Entry eligibility is the half-open interval `[validated receipt UTC, effective deadline UTC)`: expire at `now >= deadline`. Compute the original deadline by checked addition of the selected positive minute duration; take the earliest explicitly supplied mandatory parent/stage deadline. A stage cannot extend its parent deadline. Pin origin/configuration identity; reject extension/re-origin requests in this first scope. Expiration latches. A backward evaluation time or time before the origin blocks new entry eligibility until trusted chronology is resolved; it never rejects recording an actual fill. No guessed skew tolerance. | Equality, parent/stage cap and clock behavior must have deterministic expected results. UTC representation is an implementation choice; the eligibility/clock behavior is the proposed policy selection. |
| **S2 — D02 authoritative cancellation/fill proof** | Require a host-validated final order revision/watermark covering the exact owned order instance and its cumulative actual fills. A cancellation request, transport acknowledgement, local timeout, lease expiry, absent position row or client flat flag is insufficient. Release waits until all covered fills and their exact attribution reconcile. Unknown/incomplete evidence holds resources. A later-arriving covered fill is retained and reconciled, never discarded because local eligibility expired. Contradictory final facts enter reconciliation-required hold; no additional release or growth. | The evaluator must distinguish cancelled entitlement from unresolved execution, including delivery-order races. The restricted fixture uses an explicit authoritative monotonic revision; it does not assume every exchange supplies such a sequence. |
| **S3 — D02/D09 restricted resource attribution** | For this pure slice, accept explicitly pinned, host-supplied exact per-fill and confirmed-unused attribution vectors, bound to original admission/order/epoch/domain and a retained attribution revision. Verify disjointness, fill identity/quantity coverage, retained uncertainty and every conservation equation. Do not calculate financial attribution as `quantity fraction × total grant`, infer fees, round residuals or invent reallocation. Missing/unsupported attribution holds release. All `ProtectedClose` components remain untouched by the new adapter, even when apparently flat. | This makes the first release adapter executable without selecting a general entry pricing, fee-buffer or staged-risk formula. Approving this restricted input model does not certify its economic provenance or finish the full fill-to-resource bridge. If economic derivation is required now, that larger D09 model must be designed/approved first instead of silently enlarging this assignment. |

S2's assumption is explicit: an authentic final cancellation proof covers every fill preceding effective cancellation. Without that evidence class, no unused release is supported. A bare larger sequence number is not proof. If a previously trusted proof is contradicted after publication, preserve the conflicting actual evidence, block growth/further release and require separately authorized reconciliation; this slice cannot reconstruct a missing financial ledger or retroactively repair released collateral.

D03 needs no new protected-release choice because this adapter releases none. D06 retry budgets and D12 recovery objectives are **not prerequisites for this pure slice**; no retry controller, persistent restart, witness or disaster restore is built. Their published numerical budgets/RPO/RTO remain unapproved proposals. Cross Margin, full staged allocation, periodic accounting and Stop/Play implementation decisions are not requested here.

## 4. Exact source plan and proposed contracts

Paths below are relative to `E:\Development\TradeCore`. Names describe the proposed implementation boundary; none of these new C# files exists as a deliverable of this documentation task.

| File | Proposed change and contracts | Invariants, dependencies and tests |
|---|---|---|
| `src/TradeCore.Application/FinancialArithmetic/Reservations/EntryEligibility.cs` — **new** | Immutable `ValidatedEntryReceipt` (full ownership, source/signal/revision, parent/stage, origin operation and validation-evidence identity, UTC anchor, configuration revision); `EntryDeadlinePolicy`; `EntryEligibilityState` and a pure checked evaluator taking explicit evaluation time. Result distinguishes eligible, expired and held-invalid chronology. | S1; existing `ReservationIdentity`/`SignalOrigin`; no system clock calls or schedulers. T01–T05/T17. |
| `src/TradeCore.Application/FinancialArithmetic/Reservations/EntryCancellationConformance.cs` — **new** | Immutable `EntryOrderFacts`, `EntryFillFact`, `EntryCancellationEvidence`, `EntryResourceAttribution`, `EntryLifecycleState`, command/result and validated `EntryLifecyclePlan`. Owned order instance/revision, exact `QuantityUnits`, unique fill IDs, pinned domain/epoch, expected lifecycle version/head and stable operation/effect identities. States distinguish local eligibility from cancellation NotRequested/Requested/UNKNOWN/Confirmed and reconciliation hold. A private validation-controlled plan constructor prevents arbitrary next-state/release substitution. | S2/S3; exact types and accepted participant; T06–T16/T18. Collections must be immutable; no mutable dictionary alias in plans/receipts. Proposed facts are trusted-host inputs, not authentication or a verified venue adapter. |
| `tests/TradeCore.UnitTests/OfflineReservationTransaction.cs` — **existing, narrowly extend in future assignment** | Add provisional entry-lifecycle state, original-input/result receipts and observation references to the same backing snapshot/publication, not a second transaction manager. Revalidate plans under the gate; stage any accepted `Consume`/`ReleaseUnused` through `ReservationParticipant`. Metadata-only committed changes also advance the account version so competing snapshots cannot overwrite them. Complete validation/allocations before detached publication; preserve all existing phases/hooks/guards. | Existing caller transaction authority; T13–T18 and every retained lifecycle/remediation test. Any later failure discards earlier reservation and lifecycle effects together. No production implementation. |
| `tests/TradeCore.UnitTests/EntryEligibilityTests.cs` — **new** | Inject explicit times; exact boundary/overflow/clock/identity/replay cases. | S1, T01–T05/T17; no sleeps, wall-clock waiting or timezone-dependent assertions. |
| `tests/TradeCore.UnitTests/EntryCancellationConformanceTests.cs` — **new** | Owned fact fixtures with separate quantity and unequal resource dimensions; forced ordering, immutable evidence, rollback, retry/replay, stale authority and malicious-plan regressions. | S2/S3, T06–T18; bounded barriers/events and independent caller transactions. |

Read/reuse without changing accepted behavior:

- `src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs`: existing identities, amounts, accounting domain, epoch, `ReservationChange`, participant, private preparation/revalidation and original `Consume`/`ReleaseUnused` rules. Keep this accepted source byte-identical for the proposed first slice; no new enum member or weakening of `ConfirmedFlat` requirements.
- `src/TradeCore.Application/FinancialArithmetic/Units.cs`, `Rational.cs` and `FinancialPrimitives.cs`: existing exact representations/primitives only. No new financial formula is needed for the restricted attribution validator.
- `tests/TradeCore.UnitTests/ReservationParticipationTests.cs`, `ReservationRemediationTests.cs`, `ReservationLifecycleTests.cs`: preserve existing assertions and test identities; expand through the two new test classes.
- `src/TradeCore.Exchange.Abstractions/ExchangeContracts.cs` and `src/TradeCore.Exchange.Paper/PaperOrderStateMachine.cs`: reference boundaries only. Their decimal DTOs/terminal order enum are not authoritative cancellation proof; do not change or wire them into a production adapter.
- `src/TradeCore.Application/FinancialArithmetic/Settlement/ExactSettlementContracts.cs` and `ExactSettlementPlanner.cs`: preserve accepted reducing-settlement scope; do not repurpose its reduction formulas for entry entitlement or make expiry close a position.

Future documentation changes: update the four shared status/roadmap/decision/handoff files, this proposal's disposition and a scoped implementation report after execution. Keep the accepted archive immutable.

## 5. Required transition semantics

**Origin and eligibility.** Validate nonempty owned identities and evidence/configuration revisions. Use a host-created immutable receipt; caller-supplied timestamps/IDs cannot establish provenance. Require explicit supported time/duration inputs; reject nonpositive duration and unrepresentable deadline before admission. Preserve the same origin across copies, retries and reconstructed test state. Recompute eligibility from original facts under S1. Local expiration only blocks new entry eligibility and may prepare a cancellation intent; it is neither evidence of external cancellation nor permission to release, consume or close exposure.

**Fill facts and ordering.** Quantities use exact nonnegative `QuantityUnits`; accepted order quantity is immutable in this scope. Enforce unique fill identity and full payload equality: identical facts replay, altered duplicates conflict. Track actual cumulative quantity and original evidence separately from local entry eligibility. An execution that occurred before effective cancellation but is delivered after expiry/cancel request remains a real fill. If valid attribution is unavailable, retain its immutable observation and reconciliation hold; do not claim its financial posting succeeded. Overfill, alien identity or contradictory authority must not silently clamp quantities or fabricate a balancing release.

**Cancellation and unused entitlement.** Requested/UNKNOWN/transport-acknowledged cancellation changes no resource availability. Confirmed proof must bind owner/account/venue, parent/stage/order instance, reservation/epoch/domain, original cancellation identity and authoritative final revision. Covered fill identities, cumulative quantity and exact attribution must agree before release. A proof arriving before a covered fill leaves release pending until that fill's detail/attribution arrives. A fill that arrived first gives the same reconciled outcome. Cancellation terminality never implies position flatness.

**Attribution.** For each dimension, require:

`Granted = Consumed + Released + ProvenUnusedRemaining + RetainedRemaining`

`Remaining = ProvenUnusedRemaining + RetainedRemaining`

The vectors are disjoint classified entitlements with retained provenance, not freely supplied desired deltas. Bind each fill attribution once to its original fill and quantity; include prior consume/release receipts. Confirmed cancelled quantity must exactly equal the original quantity minus authoritative filled quantity; pending/UNKNOWN quantities cannot be counted as cancelled. Actual fees/already consumed resources cannot enter unused entitlement. Retain uncertain fee/operational buffers. Quantity equality does not establish equality of financial/resource ratios.

The new adapter may emit only the independently verified nonprotected proven-unused amount, at most current remaining entitlement. Its `Consume` and `ReleaseUnused` changes have `ProtectedClose = 0`; all existing protected allowances remain pinned. Zero-vector financial effects create no invalid zero-amount reservation command. No resources are moved between dimensions or profiles. Retain accepted grant conservation, nonnegative availability and parent lifetime accounting after every provisional/committed transition. This proves consistency of supplied attribution, not that a trusted host priced it correctly.

**Identity and caller atomicity.** Keep the original lifecycle command identity/payload through retry. Each distinct reservation effect has its own stable operation ID linked to the original lifecycle command; do not reuse an admission ID for a release or regenerate IDs per attempt. Resolve original receipts before current expiry/version checks, subject to valid ownership/fencing. Replays return the historical result without new effects; changed payloads conflict. Fresh commands require current versions/facts. A stale plan cannot commit after a competing fill/cancel revision, account update or fence change.

Lifecycle/fill evidence, metadata changes, all reservation effects and provisional receipts share one caller-owned atomic test publication. The participant never commits. Invalid releases publish no financial effect. Valid observations held for reconciliation must be explicitly represented as observation/hold results, never committed financial-success receipts. Existing rollback-only and reentrancy restrictions apply to the extended test authority.

## 6. Deterministic acceptance scenarios — specifications, not executed cases

These extend design cases A01–A05/A07/A10/A11/A17/A18 for the restricted scope. They do not claim completion of those broader cases.

| ID | Deterministic setup and required assertions |
|---|---|
| T01 | Trusted receipt at a fixed UTC instant; approved 30-minute default and an explicit custom positive duration. Immediately before deadline is eligible; exact equality/after is expired under S1. Test supported precision without a guessed tolerance. |
| T02 | Duplicate delivery, delayed approval, edit, stage activation, copied/reconstructed state, retry and Play preserve original anchor/deadline. Earlier mandatory parent/stage deadline wins; a later one cannot extend it. No production restart claim. |
| T03 | Nonpositive duration, deadline overflow, missing evidence/revision and mismatched owner/source/parent/stage reject without grants/receipts. A backward clock blocks eligibility and cannot unlatch expiry. |
| T04 | Expiry before/after cancellation request leaves all resource balances and existing protection unchanged; only local eligibility/cancel intent changes. |
| T05 | Expiry followed by a valid late fill observation retains that fact and supplied attribution; no entry reopen, automatic position close, discarded fill or duplicate resource debit. |
| T06 | Cancellation request, transport ACK, UNKNOWN, missing position, lease timeout and a forged flat assertion each authorize zero release. |
| T07 | Order quantity 10, actual fills 4, final cancellation 6: accept exact covered fill identities and pinned attribution; release only the proven unused nonprotected vector. Preserve spent/retained amounts, parent lifetime grants and every protected unit. **Six quantity units are not automatically six resource units.** |
| T08 | A fifth fill precedes effective cancellation: final authoritative fill total 5/cancel total 5. A stale 4/6 proof cannot release; a consistent newer proof and complete attribution can. |
| T09 | Deliver final cancellation proof before covered fill detail, then reverse delivery order. No release before completeness; same final exact state/availability, one result per original identity, and unchanged protected allowance. |
| T10 | Missing/duplicate/altered fill, wrong order instance/generation, stale proof revision, mismatched cumulative quantity and contradictory finality produce conflict/hold; never infer absence of fills from local arrival ordering. |
| T11 | Missing/overlapping/overlarge/negative attribution, different profile component, changed epoch, unspent/spent fee mix and nonzero protected delta cannot release. Preserve raw valid observation evidence separately from rejected financial preparation. |
| T12 | Unequal amounts in all four dimensions and values beyond CLR decimal conserve exactly. Partial-fill partitions reconcile to the same supplied allocation without rounding or an assumed proportional formula. Missing fractional/economic attribution remains held rather than approximated. |
| T13 | Same command after expiry/later fill/current direction change replays its original result. Same operation ID with altered payload conflicts; retries do not generate new effect IDs, receipts or releases. |
| T14 | Force both fill-versus-cancel publication orders and metadata-only update competition using barriers. Exactly one stale snapshot loses CAS, retries from a fresh caller, and revalidates; no overwrite or double release. |
| T15 | Inject failure after each new provisional state/fact/receipt/reservation mutation and another participant's validation. Committed state, availability, receipt history, parent budget and marker remain unchanged; fresh retry/replay succeeds. |
| T16 | Same-transaction Stage/Resolve/Commit/Rollback/fact mutation reentry rejects during staging/validation. Closed/faulted transactions cannot publish. Retained dictionary references cannot change publication. Fence changes and changed account/lifecycle versions reject stale plans. |
| T17 | Two stages under one supplied parent deadline retain their own identities but cannot manufacture fresh origins or recycle a released stage's lifetime risk grant. No stage scheduler/trigger/allocation model is implemented. |
| T18 | Reconstructed immutable test state preserves original time, fill identities, cancelled entitlement, consumed/released totals, protected allowance and receipts. Contradictory final evidence after earlier release retains the evidence and holds further growth/release; no automatic repair or false flatness. This is conformance, not durable recovery certification. |

Use explicit clocks, immutable fixture facts, bounded barriers/events and dedicated workers where necessary. Do not use sleep-based races or probabilistic stress as proof. Exercise LONG/SHORT where applicable without weakening ONE-WAY. Keep all 1,448 retained baseline IDs/assertions; new counts must come from actual future results, not this scenario count.

## 7. Execution instructions after separate authorization

1. Confirm S1–S3 dispositions and that the owner authorizes **implementation plus bounded offline builds/tests**, not merely this proposal. Read current shared documentation/actual Git state; preserve all incoming work. Perform the storage preflight and establish only a baseline permitted by that future assignment. Do not inherit the prior review's task-specific storage exception.
2. Introduce immutable contracts/evaluator and focused deterministic cases in the exact file boundary above. Reuse the accepted reservation evaluator unchanged. Keep proposed behavior behind pure APIs with no DI registration, routes, scheduler or host activation.
3. Extend the existing offline caller to atomically stage observations/lifecycle/reservation effects. Revalidate plans and every affected version/domain/fence before mutation; preserve failure/publication semantics. Metadata-only changes must participate in CAS.
4. Run only the subsequently authorized focused and complete Debug/Release unit-project checks using installed dependencies, no restore/install, and E: outputs/caches. Retain the 1,448-ID baseline, raw TRXs/logs/commands, deterministic failure explanations, source/DLL/PDB linkage and warning/error counts. Do not overwrite prior evidence. Test identity totals and expected deltas are reported from execution.
5. Update shared milestones additively and report exact implementation/exclusions/evidence. Request a separately attributable nonauthor review; the author may not accept its own implementation/tests/evidence. Stop before a later slice.

If the accepted source must change or an economic/provenance model is missing, report the exact scope dependency instead of silently weakening accepted rules or inventing policy. An implementation assignment must resolve that specific change before proceeding outside the approved boundary.

## 8. Independent acceptance criteria and remaining milestones

The future reviewer must inspect source, immutable API construction, S1–S3 traceability, actual deterministic schedules/assertions, conservation, rejected/held versus financially staged results, receipt-first behavior, account/lifecycle CAS/fencing and whole-caller rollback. Require no unresolved acceptance-blocking defect within the authorized slice; all baseline tests retained, raw result identities equal across configurations, warning/error disclosures and current source/artifact linkage. Passing conformance examples alone cannot authenticate a provider or certify financial attribution.

| Milestone after this documentation task | Status / dependency |
|---|---|
| Delivered offline reservation/P2/F1/F2 slice | **ACCEPTED — OFFLINE STAGE 3B SLICE ONLY**, at `bbdc76e`; exact archive retained |
| Broader 3B.0 contracts | Incomplete: durable/certificate/provenance obligations outside delivered slice remain |
| 3B.1 pure conformance | Partial; this first subset is proposed, unimplemented and unaccepted. Remaining successor failure, authenticated profile/history/replay/recovery, detailed resource/dependency and full aggregate cases remain after it |
| 3B.2 schema/security | Design only; accepted applicable conformance/contracts, exact compatibility, one reviewed protocol/security package and separate authorization required |
| 3B.3 PostgreSQL participant | Blocked/unimplemented; accepted schema/security and separate deployment/identity/write-test/storage prerequisites |
| 3B.4 recovery/concurrency | Blocked; persistent authority, relevant approved D06/D12 and separately authorized fault scope |
| 3B.5 full independent reservation acceptance | Blocked pending preceding requirements/evidence; not supplied by the limited offline verdict |
| Arithmetic-program Stage 4 / complete finance | Separate later authority after reservation prerequisites; exact cash/residual posting, joint seals and complete financial store remain |
| Integrated paper / Phase 5 | Incomplete; complete finance/security/recovery, trusted risk/frames/protection and end-to-end independent evidence remain |

No production persistence, PostgreSQL/credentials/permissions/migrations, exact writer, authenticated ingestion, canonical durable encoding, crash/restore protocol, retry controller, physical capacity certification, exchange calls or trading are included. No Cross settlement, staged execution/reallocation, Hedge, Forex, fee/funding/PNL/deficit posting, active protection modification, protected release, scheduler, signal parser, Stop/Play or period-gate implementation. No new platform dependency is required.

All future product requirements remain preserved: cryptocurrency/future Forex, exchange-specific contracts and verified LBank/Ourbit adapters, staged shared-risk entries, Cross Margin, future Hedge, daily/weekly profit and loss plus monthly/yearly loss gates, Stop/Play, protected reductions, automatic SL/TP and revisions, signal ingestion/Telegram, independent parsing/messaging and user/channel settings, indicators/strategies/backtesting/Discover/analytics, exact finance, paper first, Persian/English RTL/LTR, no withdrawals and live disabled. No capability is implemented by documenting it.

**OFFLINE ACCEPTANCE RECORDED — STAGE 3B.1 READY FOR SCOPED AUTHORIZATION**

This status means the assignment is concrete and reviewable. S1–S3 and scoped implementation/execution authority are still required. Stop after documentation delivery; do not start implementation.
