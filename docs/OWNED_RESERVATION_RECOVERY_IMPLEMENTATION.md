# TC-EX-G02-M01-A-R1 — ConfirmedFlat remediation — 2026-12-04

**IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REMEDIATION REVIEW**

Owner authorization: current TC-EX-G02-M01-A-R1 request expressly permits this narrow source correction, regression tests, complete bounded validation and additive synchronization of nine documents. No further owner approval was required. Remediation author: session `01a23de4-535f-7c60-9918-ac977e955405`, previously the independent reviewer of the original implementation. By implementing/testing/validating R1, this session is now a material R1 author and **cannot independently accept R1**. The previous REQUEST CHANGES verdict is retained; the author considers ORCV-IR-01 corrected, pending an eligible independent remediation review. No independent closure or stage acceptance is claimed here.

## Preflight and preserved checkpoint

Read root AGENTS.md, current status/roadmap/handoff, the complete implementation report and independent-review report, original shared-agreement archive, and current corrective unified-team governance amendments in TRADECORE_HANDOVER_CODEX_02.md. The same-team contribution-based review rule applies; no external or third team is required. User's current explicit restrictions and authorization govern this mission.

Actual repository: `E:/Development/TradeCore`, branch `main`, HEAD `96cc321425c24d903e2dc243f636849eddf62b84`, one worktree, zero staged files. Entry: 326 Git-enumerated files, seven modified tracked paths and ten untracked paths, all incoming work. Other recent local Codex sessions' last tasks were complete. Existing dotnet processes were MSBuild node-reuse servers from completed validation, not active test runs; no concurrent Codex work or validation was dispatched. All source edits finished before final validation, and all six scoped fingerprints were checked unchanged afterward. No source was changed while a validation process was running.

New evidence directory: `bin/OwnedReservationRecovery-R1-20261204/`. Entry inventory/checkpoint and hashes of all 97 files in the original author and previous independent-review evidence directories were captured before edits. The two touched source/test files also have exact `.before.cs` copies and additive-only code diffs there. Original evidence directories are read-only for this mission.

## Original P2, root cause and complete path

ORCV-IR-01 independently reproduced a valid two-event history whose first Consume snapshot had ReleaseAuthority=ConfirmedFlat. Exact ownership, ordering, receipt/effect membership, amounts and oracle facts were preserved; the changed snapshot was resealed and only the expected owned canonical head updated. Original Debug/Release Verify incorrectly returned an accepted observation, despite the contract's global prohibition on accepting ConfirmedFlat.

The path was Shape/profile resolution and bounded field projection, canonical recomputation and trusted-head comparison, per-event guards, then detached PreparedReservationChange.Prepare, receipt/effect comparison, final-state check, mandatory oracle and final observation construction. OwnedRecoveryFields.Snapshot faithfully serialized the authority but did not impose the wrapper's semantic prohibition. Verify checked authority only inside its ReleaseUnused branch. The general preparation helper intentionally checks release authority only when releasing; Consume therefore passed with ConfirmedFlat. Changing general participation semantics would exceed this recovery-only correction.

Exact source correction, `OwnedReservationRecovery.Verify`, immediately after the existing snapshot receipt/directions guard:

```csharp
Require(e.Snapshot.ReleaseAuthority != UnusedReleaseAuthority.ConfirmedFlat);
```

This unconditional event-level guard applies to both supported kinds. It precedes detached preparation of that event, oracle invocation and final publication. Existing ReleaseUnused=>ConfirmedEntryRemainder, zero ProtectedClose changes, ownership/state/epoch/fence, uniqueness, canonical, profile, resource and final-head checks remain intact. Failure uses the existing ArgumentException-to-invalid-evidence/null-observation path. A valid reconstructed prefix stays local and is discarded on rejection. No transaction participant, resource release, financial mutation or new authority is introduced.

This is one additional scalar predicate in the existing bounded event validation graph, with no allocation, callback, new traversal or arithmetic. Existing graph reservations/limits and the shared monotonic budget remain unchanged; no resource ceiling, safety factor or canonical grammar is weakened or retuned. CreateEvidence remains deterministic evidence authoring, not semantic acceptance, so adversarial histories can still be resealed for verification tests. Valid Consume histories with None or ConfirmedEntryRemainder retain their prior behavior.

## Regression coverage and pre-fix proof

Six deterministic cases were appended in three new test methods; no old test method, data row, ID or name was changed.

| New test | Cases and requirements covered |
|---|---|
| ConfirmedFlatConsumeRejectsWithValidOwnershipOrderingAndMembership | (2 events,index 0) reproduces the original scenario; (3,2) rejects after a valid prefix; (64,62) rejects near the maximum history size. Baseline acceptance and explicit owner/order/receipt/effect correspondence establish otherwise-valid facts. Resealing binds the changed flag, isolating semantic rejection. Asserts invalid-evidence, null Observation, zero FinalRecords/OracleCalls, identical repeated rejection, preserved input/origin/final-state references and unaffected baseline verification, zero observation resource release/consumption and retained ProtectedClose. Covers requested items 1–4 and 6–8. |
| ValidConsumeAuthorityPreservesExactRecoveryAndRepeatVerification | None and ConfirmedEntryRemainder both accept; identical repeated Verify, exact final state, four-vector conservation, consumed delta, unchanged released/protected amounts and zero new exposure/released/consumed authority. Covers items 5, 8–10. |
| ConsumeAppendReplayReceiptCannotPublishOrChangeValidRecovery | Both permitted and ConfirmedFlat authorities with an existing receipt remain rejected as append replay outside the canonical grammar. Null observation/zero FinalRecords and deterministic repeated rejection; valid original recovery is unchanged. Covers item 9 and atomicity/invariant preservation. |

Before applying the source fix, the three ConfirmedFlat rejection rows all failed with Expected False / Actual True in Debug. Raw `before-fix-regression-Debug.log`, TRX and command metadata retain this intentional red proof. They are new regression tests, not historical test regressions. After the one-line correction all three pass in both configurations. No final validation failure remains.

## Complete final validation

SDK 10.0.404; installed dependencies only, no install/restore requested. Every final command exits 0. `validate.ps1` and `commands.json` retain exact expanded argument arrays, UTC timestamps and exit codes; each command has its own log. Test results are separate focused/unit Debug/Release TRX files.

| Check | Debug | Release |
|---|---|---|
| Affected TradeCore.UnitTests project build --no-restore | zero warnings/errors | zero warnings/errors |
| Focused OwnedReservationRecoveryTests --no-build --no-restore | 87 passed, zero failed/skipped | 87 passed, zero failed/skipped |
| Complete TradeCore.UnitTests --no-build --no-restore | 1,912 passed, zero failed/skipped | 1,912 passed, zero failed/skipped |
| TradeCore.IntegrationTests project build --no-restore | zero warnings/errors, NOT EXECUTED | zero warnings/errors, NOT EXECUTED |
| Original independent probe against rebuilt assemblies | invalid-evidence; Accepted=false; null observation; zero final records/oracle calls | same safe rejection |

Scoped installed checks `dotnet format whitespace TradeCore.sln --no-restore --verify-no-changes --include` the two changed code files and `dotnet format analyzers TradeCore.sln --no-restore --verify-no-changes --severity warn --include` those files both exit 0. Compiler analyzers also execute with builds. No repository-wide rewrite or unrelated fix was made. Integration tests, database operations and application startup were NOT executed.

`reproduced-scenario.ps1 -Configuration Debug/Release` repeats the original reviewer fixture/reseal/reflection scenario without touching the old probe or its output. New `original-scenario-Debug/Release.json` records old accepted=true, corrected accepted=false, null output, zero final records/oracle calls, deterministic rejection and unchanged valid financial observation. ProtectedClose remains 40; valid observation release is zero.

`identity-audit.json` independently compares stable TRX testId, exact ordinal display name and outcome against the account-foundation 1,825-case baseline, original author 1,906-case suites and previous independent-review 1,906-case suites. **Every historical identity/name/outcome is preserved in each configuration**; all 87 focused cases are included within 1,912, exactly six cases are new, and Debug/Release identity/outcome sets match. `test-identities.csv` retains 3,824 full-suite configuration tuples. The deliberate pre-fix failures are retained separately and are not represented as final passing outcomes.

## Final source fingerprints

| Scoped path | R1 SHA-256 |
|---|---|
| src/TradeCore.Application/FinancialArithmetic/Reservations/OwnedReservationRecovery.cs | 4D54D5EFFC560739C3CA3411D8D46CA1C19FB5CCA8D5C35AA21C4C4ABE1CDFEF |
| tests/TradeCore.UnitTests/OwnedReservationRecoveryTests.cs | DB82A872DAC29416B7162A425A668CD3C1CE49A4AD5499663FA93FDD98FD39D9 |
| src/TradeCore.Application/FinancialArithmetic/Reservations/OwnedRecoveryBudget.cs | 9484B9E03D1700798CD20C1540308F0E6D73C76F0AFB8C0415BF348C964DE3F2 (unchanged) |
| src/TradeCore.Application/FinancialArithmetic/Reservations/OwnedRecoveryFields.cs | 6DD52791E83F48B96135966837743F251EDC643C317F66C6254B97F77B1FE9D7 (unchanged) |
| src/TradeCore.Application/FinancialArithmetic/Reservations/BoundedOwnedRecoveryOracle.cs | 6EBCFC8D5D5E83B770AE208DA26A76FDF24D9ECEEAC1D700327C0EEA8199CB84 (unchanged) |
| src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityOperationBudget.cs | B1CD6F79AFC0E057CE9049CE95A9DD8D9C63FB45E07EF80F962325685D209B00 (unchanged) |

Prior and R1 values are retained together in `source-fingerprints.json`. The historical fingerprints below remain the original implementation's fingerprints, not the current R1 values.

## Exact R1 changed-file inventory and preservation

Eleven existing files changed, relative to mission entry:

1. src/TradeCore.Application/FinancialArithmetic/Reservations/OwnedReservationRecovery.cs — one global authority guard.
2. tests/TradeCore.UnitTests/OwnedReservationRecoveryTests.cs — six regression cases in three appended methods.
3. docs/OWNED_RESERVATION_RECOVERY_CONTRACT.md — additive correction/status checkpoint, same contract boundary.
4. docs/OWNED_RESERVATION_RECOVERY_CONTRACT_REVIEW.md — additive correction/evidence handoff.
5. docs/OWNED_RESERVATION_RECOVERY_IMPLEMENTATION.md — this full additive R1 report.
6. docs/OWNED_RESERVATION_RECOVERY_INDEPENDENT_REVIEW.md — author-labelled R1 response above preserved original REQUEST CHANGES and complete review history.
7. docs/PROJECT_STATUS.md — additive R1 checkpoint.
8. docs/ROADMAP.md — additive R1 checkpoint, next mission remains gated.
9. docs/DECISIONS.md — narrow global authority-check decision and scope.
10. docs/DEVELOPER_HANDOFF.md — attributable validation and independent handoff.
11. docs/TRADECORE_EXECUTION_PHASES.md — additive R1 checkpoint, no G02-M02 authorization.

New ignored artifacts are confined to `bin/OwnedReservationRecovery-R1-20261204/`: scripts, logs, TRX, manifest/identity/probe/preservation JSON/CSV, original two-file copies and diffs. No new Git-enumerated path was created. Cumulative final Git status remains seven modified tracked/ten untracked paths, predominantly incoming changes; it is not the R1 changed-file list. All 315 entry files outside these eleven retain entry hashes; all nine documents retain their complete incoming bytes as suffixes; all 97 original author/independent-review evidence files retain their hashes. `preservation.json` and `final-status.txt` provide the closure audit. HEAD/branch/worktree are unchanged, staging is empty, total Git-enumerated files remains 326.

## Acceptance, limitations and exact handoff

Current acceptance status: **IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REMEDIATION REVIEW**. ORCV-IR-01 is author-corrected and validated, not independently closed. The preserved original REQUEST CHANGES verdict is not rewritten into acceptance. Author session `01a23de4-535f-7c60-9918-ac977e955405` cannot perform R1 independent acceptance, even though it was eligible for the original review. Another existing team member may review R1 after establishing actual nonauthorship of this new guard/tests/validation; no new team is needed and no candidate is declared eligible by label alone.

Next mission handoff: independently review the two R1 fingerprints/diffs, global guard placement, regression facts/atomicity/replay, unchanged four helper fingerprints, all final logs/TRX and identity/preservation evidence, then issue a separately attributable remediation verdict. Preserve source while reviewing. No review or new implementation is automatically dispatched here. Do not start G02-M02.

Existing supplied-trust/authentication/current custody, separate-history economic correspondence, physical resource calibration, broader O06–O10/D06/D12/S01–S04, MR-AT-29 and historical allocation-cause limitations remain. Account-foundation acceptance and other historical scoped acceptances are unchanged; Phase 5 remains incomplete. No DB/exchange/credential access, trade, deployment, disk diagnostics/repair, installation, cleanup/deletion, Git reset/stash, staging/commit or unrelated refactoring occurred. **Stop after remediation and handoff.**

---

Original implementation report (preserved verbatim):


# TC-EX-G02-M01-A — owned reservation recovery implementation

2026-12-04, Asia/Dubai. **IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REVIEW.**

## Authority, authorship and checkpoint

Owner attachment `04eb06d4-13a8-4e8e-8a2a-5245c4fe80d7/Pasted text.txt` explicitly authorizes implementation/testing and delegates the previously missing bounded engineering decisions. It supersedes the earlier resource-design stop for this mission only. The finite mission-specific rules below discharge RB-OD-01–03 and RB-SPEC-01–02 in author implementation; they are not independent acceptance of ORCV-AR-01/02.

Author: session `01a23d37-ae91-7201-aebb-ca5e8721d7e9`, which also authored the preceding resource-design addendum and now these source/tests and original validation artifacts. This session is **ineligible to independently accept this increment**. Instance identity is irrelevant. Any later reviewer must disclose actual scoped contributions, including design/remediation/original-validation contributions, before eligibility is determined.

Entry: E:/Development/TradeCore, branch main, HEAD `96cc321425c24d903e2dc243f636849eddf62b84`, one registered worktree, zero staged files, 319 Git-enumerated tracked/nonignored untracked files. Six modified shared docs and three untracked artifacts were incoming work. `bin/OwnedReservationRecovery-20261204/initial-inventory.json` retains entry paths/hashes/lengths and status; the later pre-build-status includes initial new author files. No branch switch, staging, commit, reset, deletion, cleanup or incoming-work overwrite.

## Final behavior and boundaries

`OwnedReservationRecovery.Verify` consumes an immutable owned payload, separately supplied original canonical evidence, separate exact capacity-journal evidence, immutable historical profile candidates and a separately supplied trusted expectation. It returns one complete detached observation or a rejection with null Observation. It has no provider/transaction callback, IO, runtime registration or financial mutation.

The trust anchor binds exact original owner/account/venue account, parent/stage/reservation/instrument/signal/direction/mode/leg, original epoch and accounting domain, explicit original capacity-profile string ID/version/hash, original checkpoint, final state/count and expected canonical head. Missing expectation/origin/history, unsupported grammar, contradictory membership, canonical tampering and stale head reject. Supplied trust is not authenticated here; local consistency never proves independent freshness.

Historical append events support only Consume or ReleaseUnused, with zero ProtectedClose changes; unused release needs original ConfirmedEntryRemainder. Admit/Grow/ReplaceEpoch, generated/accepted ConfirmedFlat and preexisting receipt append-replay reject. PreparedReservationChange.Prepare runs detached, never Stage/Commit/Resolve. Complete original snapshots, writer fences and direction facts are retained. Current direction policy is not newly imposed on historical reductions. Receipt-first financial replay and caller-owned atomicity remain unchanged in existing participants.

Output flags are AuthorizesNewExposure=false and zero ResourcesReleased/ResourcesConsumed. Historical totals in State remain historical facts. Pending/UNKNOWN/filled/protective obligations are never inferred terminated. No custody, writer promotion, grant recreation, live recovery or production integration is added.

## Exact mission limits and rationale

Authoritative source: `Reservations/OwnedRecoveryBudget.cs:10`. Callers may tighten every ceiling, never widen it. Existing pinned capacity limits still apply independently to the shared native primitive ledger.

| Dimension | Maximum | Derivation / limitation |
|---|---:|---|
| Owned events / receipts / effects | 64 each | A finite 64-entry offline recovery page; ordered one-to-one pairing. At most 2,016 uniqueness pairs, avoiding an uncalibrated tree/hash implementation |
| Profile candidates | 8 | Fixed small immutable retained-version table; at most 28 duplicate-candidate pairs and 8 inspections/lookup; no arbitrary registry enumeration |
| Oracle invocations | 1 | Exactly one supplied financial journal checked as part of successful Verify; never a callback or recursive call |
| Oracle records | 64 | Same bounded-page scale; at most 2,016 original-ID comparisons |
| Identifier bytes | 128 | min(original pinned IdentifierBytes,128), strict ASCII; follows existing synthetic profile's identifier capacity, not PDR-W1 |
| Canonical UTF-8 bytes/item | 1,048,576 (2^20) | 256 fields with up to 4,096-bit decimal numbers need < 256*(1,235+8) bytes before literal/string constraints; a 1 MiB finite buffer ceiling leaves room for fixed metadata. Every actual field projection sum is checked, so not every independent maximum is simultaneously attainable |
| Supplied scalar bits | 4,096 | Finite integer-input ceiling, additionally bounded by pinned IntegerBits. It bounds untrusted originals, not rational financial authority. Signed size uses GetBitLength plus negative-sign correction before formatting/negation |
| Work units | 1,125,899,906,842,624 (2^50) | Finite logical ceiling accommodating the existing conservative b-squared codec/numeric proof, up to 65 owned codec calls and 64 accepted numeric oracle steps; tighter profiles/counters may reject earlier |
| Cumulative input byte-visits | 2^50 | Independent logical processing-reservation ceiling, includes repeated passes and conservative native scratch/work visits; not peak DTO size |
| Cumulative compared byte-visits | 17,592,186,044,416 (2^44) | Finite native-comparison envelope plus explicit record/string/membership costs. Native WorkUnits are conservatively reserved again as potential comparison-byte visits |
| Cumulative copied/materialized bytes | 17,179,869,184 (2^34) | Independent logical scratch/materialization allowance; covers native conservative allocation estimates and explicit arrays/strings/metadata |
| Peak simultaneously-live temporary reservation | 2^34 | Conservative arena policy: retain all phase reservations through invocation end. No release/reuse credit or budget replenishment. This deliberately upper-bounds physical liveness rather than measuring GC/RSS |
| Final reconstructed result records | 1 | All-or-reject detached observation, no partial result stream |

These are owner-delegated mission-specific engineering ceilings, **not approved production defaults or physical allocation/time guarantees**. They are conservative finite rejection bounds, not a promise that any combination of maxima succeeds. The existing FX synthetic profile passes the full 64-event and 64-oracle-record fixtures. PDR-W1 retention quotas are not copied. General D06/D12, physical calibration, storage and broader financial policies remain unchanged.

## Authoritative scalar-accounting matrix

Sources: `OwnedRecoveryBudget.cs:48–85`, `OwnedRecoveryFields.cs`, `OwnedReservationRecovery.cs`, `BoundedOwnedRecoveryOracle.cs`; existing node/codec formulas remain in `Capacity/ResourceProof.cs` and `Capacity/BoundedCanonical.cs`.

One work unit is a logical inspection/transition or a conservative byte visit. One metadata reservation unit is 256 modeled bytes, reusing ResourceProof.NodeBytes' existing fixed metadata floor; it covers bounded record/boxing/list/ledger scaffolding, not an asserted CLR object size. Native bridge overhead reserves one additional 256-byte metadata unit and its byte visits per native debit. All additions/products use checked Int64 arithmetic; unsupported limits, negative charges and overflow reject.

Let W,I,Q,C,L,P denote work, cumulative input visits, comparison visits, copied/materialized bytes, live temporary reservation and peak reservation. For each nonnegative debit, P'=max(P,L'). A rejected debit leaves every counter unchanged. Usage is an immutable value record; candidate arithmetic allocates no heap usage record before the guard.

| Actual helper / operation | Delta W | Delta I | Delta Q | Delta C | Delta live temporary |
|---|---:|---:|---:|---:|---:|
| Visit(k), including record/leaf/collection inspection, validation, index/profile candidate visits | 1+k | 0 | 0 | 256k | 256k |
| Bytes(b): string Unicode/ID scan or bounded numeric storage read | 1+b | b | 0 | 0 | 0 |
| Compare(b): reserve full worst-case operand visits before equality | 1+b | b | b | 0 | 0 |
| Copy(b): explicit formatting/array/string/final materialization | 1+b | b | 0 | b | b |
| Native(r): precharged numeric/codec primitive including hash/formatting/trace/scratch | 257+r.WorkUnits | 256+r.WorkUnits+r.EstimatedBytes | r.WorkUnits | 256+r.EstimatedBytes | 256+r.EstimatedBytes |
| Shape/call/result structural debit | 0 | 0 | 0 | 0 | 0 |

Structural debit is preceded by its Visit and independently adds exact events/receipts/effects/profile candidates/oracle calls/records/final records. Constructor and field-array metadata are prepaid via Visit(256) before list/factory materialization. Visit and Copy may overlap conservative reserves; **no credit or refund is claimed for overlap**. “Exact boundary” means exact accepted accounting-state limit, not a byte-perfect CLR measurement.

Native r comes from actual existing algorithms: `NodeBytes(b,fA)=(256+32*ceil(b/8))*fA`, `NodeWork(b,fW)=(1+b²)*fW`; codec
`K(B,b)=(Operations=1, Gcd=0, EstimatedBytes=(65536+16B+32b*256)*fA, WorkUnits=(65536+32B+b²*256)*fW, InputBytes=0, OutputBytes=B)`.
Existing safety factors remain pinned, not lowered. The observer debits **before** the primitive/factory executes. Original capacity-profile Operations/GcdSteps/EstimatedBytes/WorkUnits/bit/peak limits remain enforced too.

For owned preparation, each successful appended transition has 17 raw integer nodes: conservation 8 additions, version 1 addition, remaining 4 subtractions, consumed OR released 4 additions. `PrepayArithmetic(17,b)` uses b+2 intermediate bits and the node formulas; Visit(256) covers the bounded fixed preparation/check/record graph, and Compare(512*(128+ceil(IntegerBits/8))) reserves its comparison graph. Initial conservation separately prepays 8 nodes, Visit(35), and its vector equality. No unpriced IsValidFor call repeats preparation.

Typed Same(a,b,k) reserves `2*k*(128+ceil(IntegerBits/8))` compared operand bytes before record equality; all underlying supplied scalars/strings are already bounded by the fixed projector. String Equal reserves `2*(a.Length+b.Length)` UTF-16 operand bytes before ordinal comparison. ValidateUnicode/GetByteCount reserves `2*Length` input visits first; ASCII ID validation charges another Length. GUID D formatting reserves 72 UTF-16 payload bytes before formatting and 16 original input bytes; fixed object/boxing metadata is also reserved. Encoded field-array copies reserve 16*F bytes before allocation.

## Peak buffers, cumulative bytes, evidence and final construction

The original CapacityOperationBudget internal Sum still uses maximum InputBytes/OutputBytes and adds native work/allocation/operations; its old public behavior is unchanged. The new internal observer constructor feeds every successful native debit into the same owned budget before work. There is one native ledger for the invocation, never a new ledger per event, profile lookup or oracle phase. PrepareWholeOperation remains a fit check, not fuel.

Owned I/Q/C counters are separate cumulative sums; repeated encoding, hashing, comparisons, copies and lookups debit again. C includes conservative native allocation/scratch estimates rather than pretending they are exact physical copy counts. I includes r.WorkUnits+r.EstimatedBytes to dominate native processing/scratch visits; Q includes r.WorkUnits to conservatively cover native comparisons in addition to explicit fixed-graph comparison reservations. No peak field is used as a cumulative byte limit.

P is maximum simultaneously-live **reserved arena bytes**. All temporary arenas stay reserved until return, so L and P are monotonic and may equal C on current paths. This is intentionally conservative: it grants no reuse credit for collection clearing, dead BigIntegers or GC. Separate counters/guards remain independently enforced and directly boundary-tested. Actual physical liveness and allocation are not certified.

Distinct owned evidence is header plus N original canonical items. With the per-item cap, distinct original canonical content is <=(N+1)*2^20 bytes; peak item is <=2^20. These are not I, Q or C: every repeated pass is charged. The original arrays contain immutable records/strings; no caller-owned byte buffer enters this API. A future decoder or mutable-wire adapter is outside this grammar.

Result construction follows all owned/head/oracle checks: Visit(1), exact final-record debit 1 and Copy(256) before new observation/result construction. The observation retains validated immutable final/OracleState references, not copied histories or a prepared change. The final Usage value and observation/result scaffolding are covered by the final metadata/copy reserves. Failure at this last phase returns null Observation; previous resource usage remains consumed.

## Frozen canonical grammar

Version tag: `owned-reservation-recovery-v1`, strict capacity-utf8-v2 flat length-prefixed UTF-8. Header has exactly **42** fields; each event has exactly **234**, both below 256.

Flatten order in `OwnedRecoveryFields` is authoritative and tested: owner=3 GUIDs; identity=13 slots including explicit nullable leg presence/value; epoch=4; domain=3; amounts=4; account state=35; change=25; receipt=60; snapshot=49 with present-state/absent-receipt tags; event original change/snapshot/writer-fence/directions=76; effect=96 including operation, full identity/epoch, before/after versions/heads, complete before/after states and derived availability delta. Event projection is ordinal, previous canonical digest, event76, receipt60, effect96 =234. Header is grammar, original profile ID/version/hash, domain3 and original state35 =42.

GUIDs use D; enum/bool/presence use integers; financial facts remain exact integers; hashes are uppercase SHA-256. No culture normalization or JSON/wire parsing. Per call:
`d(b)=max(1,ceil(30103*b/100000))`,
`q(x)=x+digits10(x)+1`,
`B=sum q(payloadUpperBytes_f)`,
with numeric upper d(b)+1, GUID 36, SHA hex64 and bounded literals/IDs. B is checked before Encode. Hash=true computes the digest in that same call. Header digest seeds the event chain; original canonical strings and final trusted head/count/state must all match recomputation.

CreateEvidence is separate deterministic evidence authoring, no trust establishment. It is not invoked to self-authenticate an image in Verify. Repeated Verify calls are separate invocations; no phase inside one invocation resets accounting.

## Complexity, bounded profile lookup and oracle contract

Owned traversal is lockstep over N<=64 events/receipts/effects: no unordered membership search, sorting, hash table, arbitrary IEnumerable or caller callback. Exact operation-ID uniqueness uses bounded pairwise GUID comparisons: N(N-1)/2<=2,016 pairs, 32 operand bytes/pair (<=64,512 compared bytes) plus Visit(1)/pair. The earlier trie proposal is historical; a tiny fixed page makes this simpler deterministic no-allocation algorithm defensible. All quadratic terms are charged, not mislabeled linear.

Historical profiles are an ImmutableArray of at most 8 concrete sealed CapacityProfile values. Construction validates every bounded ASCII ID, rejects duplicate exact (ID,version) pairs with at most 28 comparisons, and never invokes an arbitrary registry. Find scans the entire finite table, charging Visit and operand-byte comparison for every candidate. Exact ID/version and canonical hash must match; no latest fallback, substitution or migration. For this reduce-only path at most J+2 Find calls (initial selection, root certificate verification, one historical lookup/event), hence <=528 candidate inspections. Metadata/profile construction is trusted configuration supplied before invocation, not performed inside it.

The oracle is mandatory in successful Verify. It validates one supplied ReservationJournalImage against separately trusted AdmissionEnvelope and RecoveryExpectation. It supports the exact **same pinned profile and Reduce-only journal grammar**; rebases/migrations are explicitly outside this verifier, not newly executed through a recovery path. Original ReservationRecovery.Recover and other accepted public behavior remain unchanged.

BoundedOwnedRecoveryOracle reuses accepted CloseReservation.RestoreInitial, ReservationCheckpoint.Create, ResourceProof.Complete, ReservationCoordinator.HashRequest and Prepare with the **same native ledger/observer**. It rejects missing/contradictory/oversized evidence before comparing. Every certificate/envelope/checkpoint/request/receipt component passes a bounded projection before accepted record equality; original canonical buffers are size/Unicode guarded. It adds 8*CanonicalBytes compared visits before root/full-entry comparison work and 4*CanonicalBytes before final correspondence, plus actual ordinal string comparison reservations and native comparison bounds. Repeated node/copy/hash work reaches the shared observer.

Oracle uniqueness has J(J-1)/2<=2,016 bounded ASCII pairs. Each pair charges 2*(id.Length+other.Length)<=512 compared bytes, at most 1,032,192 bytes at J=64, plus visits. No ImmutableSortedSet or unbounded hash-collision path is introduced. Root plus J entries and final state are bounded; excess records reject before enumeration. Existing capacity-lifetime EvidenceBytes/LifetimeWorkUnits remain historical monetary/capacity reservation facts, not replenishable recovery fuel.

The owned four-vector journal and capacity journal each match their own supplied trusted original/head. No economic-disjointness proof, monetary-to-capacity conversion or synchronized production-store recovery is inferred from composing them.

## Validation and exact evidence

Evidence directory: `bin/OwnedReservationRecovery-20261204/`. Each validation command redirects both output streams to its matching .log and returns the captured LASTEXITCODE; commands/exits are retained in commands.json with the expanded authoring/audit ledger in commands-complete.json. Verified-* artifacts govern final source. No database-dependent integration suite was executed.

| Final command family | Debug | Release |
|---|---|---|
| dotnet build tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c CONFIG --no-restore | exit 0; 0 warnings/errors | exit 0; 0 warnings/errors |
| dotnet test same project -c CONFIG --no-build --no-restore --filter FullyQualifiedName~OwnedReservationRecoveryTests --logger trx;LogFileName=verified-focused-CONFIG.trx --results-directory bin/OwnedReservationRecovery-20261204 | 81 passed, 0 failed/skipped; exit 0 | 81 passed, 0 failed/skipped; exit 0 |
| dotnet test same project -c CONFIG --no-build --no-restore --logger trx;LogFileName=verified-unit-CONFIG.trx --results-directory same directory | 1,906 passed, 0 failed/skipped; exit 0 | 1,906 passed, 0 failed/skipped; exit 0 |
| dotnet build tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj -c CONFIG --no-restore | exit 0; 0 warnings/errors; NOT EXECUTED | exit 0; 0 warnings/errors; NOT EXECUTED |

SDK 10.0.404. Final whitespace check: `dotnet format whitespace TradeCore.sln --no-restore --verify-no-changes --include` the five new code files, exit 0. Final installed analyzer check: `dotnet format analyzers TradeCore.sln --no-restore --verify-no-changes --severity warn --include` those five plus CapacityOperationBudget.cs, exit 0. Existing compiler analyzers also run with the builds. No analyzer/dependency installation or repository-wide format rewrite.

Historical test audit compares each final full run with retained account-foundation unit-Debug/Release-final.trx: **all 1,825 previous stable TRX test IDs, ordinal names and outcomes are preserved**, all 81 focused cases are included in each 1,906 full run, and Debug/Release ID/name/outcome sets match. Exact IDs and parameterized names/outcomes are in verified-test-identities.csv; there are 3,974 final suite/configuration tuples, not 3,974 distinct tests. A preliminary name-only audit stopped on two duplicate display names from three existing truncated DbMigrator theory labels; it was corrected to stable distinct test IDs before acceptance of the identity audit. No test identity or test source was changed.

Initial authoring build succeeded with one nullable-flow warning, corrected by assigning the nonnull checked trust reference. Initial formatting verify exited 2 with whitespace diagnostics in new files; scoped formatter correction and final verification pass are retained. Earlier 66/79-case authoring and 81-case frozen/final runs remain historical artifacts; no failure is hidden. The native-comparison reservation was strengthened before final verified runs. An initial attempt to save the large entry JSON through a shell exceeded Windows command-line length; it wrote nothing and was replaced by a file-tool write. No historical test failure remains unexplained or reclassified by this mission.

## Focused test matrix

The 81 parameterized cases cover:

- Complete immutable reconstruction at 0/1/4/64 events; all four dimensions and zero new authority; repeated determinism.
- 20 resealed contradictory membership/owner/account/venue/instrument/epoch/fence/state/version/authority cases, plus five additional parent/stage/reservation/source/signal substitutions.
- 12 missing/malformed/stale/history/canonical/shape cases and missing trust.
- All five cumulative resource dimensions at required-usage minus one, exact usage, plus one; aggregate exhaustion across phases and result construction.
- Every 12 budget dimensions at maximum minus one, maximum and plus one, with failed transition immutability; overflow/negative charge rejection.
- 64 oracle records and +1; 8 profile candidates and +1; no latest fallback/duplicate candidate; 128-byte ID and +1.
- Canonical guard 1 MiB and +1, scalar 4,096 bits and +1, 256 fields and 257, exact 42/234 grammar counts.
- Duplicate/reordered/contradictory membership, common-prefix deterministic GUID IDs, preexisting receipt append-replay, invalid conservation/negative vectors and unsupported authority.
- Oracle tampering, absent history, invalid root and forbidden rebase; no arbitrary provider callback; native factory cannot run before successful outer debit.
- Rejection with null output, immutable original facts unchanged, no published receipt/grant/release/consumption/financial mutation.

Guard-only exact-maximum tests do not allocate enormous native models. Complete fixtures test feasible maxima under all simultaneous limits; success at one limit does not imply any arbitrary combination of maxima is valid.

## Source fingerprints

| File | Final SHA-256 |
|---|---|
| `src/TradeCore.Application/FinancialArithmetic/Reservations/OwnedRecoveryBudget.cs` | `9484B9E03D1700798CD20C1540308F0E6D73C76F0AFB8C0415BF348C964DE3F2` |
| `src/TradeCore.Application/FinancialArithmetic/Reservations/OwnedReservationRecovery.cs` | `087C346BE3E6CE400CAECB904CE003839F419691C4532CCACAEB4AF70404BF20` |
| `src/TradeCore.Application/FinancialArithmetic/Reservations/OwnedRecoveryFields.cs` | `6DD52791E83F48B96135966837743F251EDC643C317F66C6254B97F77B1FE9D7` |
| `src/TradeCore.Application/FinancialArithmetic/Reservations/BoundedOwnedRecoveryOracle.cs` | `6EBCFC8D5D5E83B770AE208DA26A76FDF24D9ECEEAC1D700327C0EEA8199CB84` |
| `tests/TradeCore.UnitTests/OwnedReservationRecoveryTests.cs` | `2965B9EA088CF6BD44AC41EA2D226DCDB4EB34FE426192F11DD3EED682D71623` |
| `src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityOperationBudget.cs` | `B1CD6F79AFC0E057CE9049CE95A9DD8D9C63FB45E07EF80F962325685D209B00` |

## Exact mission changed-file inventory and preservation

Created (six files):
- src/TradeCore.Application/FinancialArithmetic/Reservations/OwnedRecoveryBudget.cs
- src/TradeCore.Application/FinancialArithmetic/Reservations/OwnedRecoveryFields.cs
- src/TradeCore.Application/FinancialArithmetic/Reservations/OwnedReservationRecovery.cs
- src/TradeCore.Application/FinancialArithmetic/Reservations/BoundedOwnedRecoveryOracle.cs
- tests/TradeCore.UnitTests/OwnedReservationRecoveryTests.cs
- docs/OWNED_RESERVATION_RECOVERY_IMPLEMENTATION.md

Modified (eight files):
- src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityOperationBudget.cs — optional internal observer bridge; public callers unchanged.
- docs/OWNED_RESERVATION_RECOVERY_CONTRACT.md
- docs/OWNED_RESERVATION_RECOVERY_CONTRACT_REVIEW.md
- docs/PROJECT_STATUS.md
- docs/ROADMAP.md
- docs/DECISIONS.md
- docs/DEVELOPER_HANDOFF.md
- docs/TRADECORE_EXECUTION_PHASES.md

All seven documentation changes are additive, preserving complete incoming bytes; historical verdicts remain historical. The source addition grants InternalsVisibleTo only to the existing unit-test assembly for direct accounting guard tests; no project/package/config reference changes. Other incoming modified/untracked work, source/tests and retained evidence are preserved. Ignored build outputs and new raw evidence are additional generated artifacts, not staged source inventory.

Verified final checkpoint: main / unchanged HEAD, one worktree, empty staging, 325 Git-enumerated files. Cumulative status includes seven modified tracked paths and nine untracked paths; the incoming six-document/three-artifact status must not be attributed wholly to this mission. All 311 baseline files outside the eight explicitly modified paths retain their SHA-256 hashes, and all seven updated documents retain complete incoming bytes at offset 3,038 after the additive current checkpoint. Preservation checks and final hashes/status are retained separately in final-inventory.json and preservation.json.

## Independent review handoff and limitations

Mandatory next gate: eligible **nonauthor** review of exact fingerprints, accounting graph/ceilings, every callback/child-budget boundary, native observer coverage, adversarial input guards, canonical completeness, scalar/intermediate proofs, no authority output and retained original validation. The reviewer must assess contribution history, not instance labels. This author does not accept its own engineering choices or close ORCV-AR-01/02 independently.

No known failed validation or missing delegated owner decision remains for this implementation slice. Independent acceptance remains pending. Model coefficients and native bridge byte-visit domination are conservative logical assumptions requiring review; they are not a physical CPU/allocator certification. Reduce-only, same-profile oracle scope and 64-entry pages are intentional finite capability bounds. Input trust/authentication/current custody, production recoverability, production sizing, broader O06–O10/D06/D12/S01–S04 and historical allocation cause remain outside this result. Account-foundation acceptance remains unchanged; MR-AT-29 and broader planned acceptance rows are not converted to passes.

No DB/SQL, exchange/credential access, real trades, registration, deployment, software installation, disk/storage investigation, cleanup/deletion, staging/commit or later mission. **Stop after delivery: IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REVIEW.**
