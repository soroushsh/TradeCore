# Phase 5 — Exact Settlement Replay Remediation

## Accepted offline checkpoint and supplemental coverage — 2026-11-28

The subsequent read-only Developer 2 audit issued five separate **ACCEPT** verdicts: P2 replay correctness; P3 fixture correction; offline replay/admission resource boundaries; retained evidence credibility; and the complete offline exact settlement contract within its documented ONE-WAY linear-USDT reduce-only scope. No unresolved P0/P1/P2 was identified there. This supersedes the pending-review labels in the historical entries below only for those five scopes. Complete Stage 3A.2.1 provider and Phase 5 remain unaccepted; no production authentication, durable replay, financial persistence or execution acceptance.

Independence disclosure: the reviewing Developer 2 authored the continuation documentation but not the audited production or test code. Review took place in this conversation/shared repository with prior continuation familiarity, not a separate blinded audit environment. That audit inspected retained Developer 1 execution artifacts and ran no tests. The 30 supplemental tests below are newly authored and executed after that audit; they are not represented as independently reviewed code.

Production behavior is unchanged. Added deterministic supplemental cases in ExactSettlementTests.cs:

| Supplemental method | Cases | Assertions |
|---|---:|---|
| SupplementalReplayAcrossSuccessiveRebases | 6 | LONG/SHORT; three actual coordinator rebases; historical/current/unrelated close profiles; repeated retries; spent close meter unchanged; provider state/checkpoint unchanged; original receipt and no financial/capacity/outbox plan |
| SupplementalSourceMissUsesNormalAdmission | 8 | Changed/original key, optional candidate and current/stale state; absent receipt cannot authenticate a candidate; ordinary admission is required for new proposals, stale commands reject |
| SupplementalChangedKeyCannotBorrowAnOriginalReceipt | 2 | Incorrect source returns old-key receipt; reject before verification computation, no plan or close consumption |
| SupplementalThrowingSourceCannotFallThroughToAdmission | 6 | Argument/overflow/capacity errors reject; InvalidOperation/IO/cancellation propagate as the same exception; no new-plan fallback or state/budget mutation |
| SupplementalReplayVerificationBudgetExactBoundaries | 8 | Exact estimated-byte/work quota succeeds; one unit short rejects; original/copy receipt paths; historical profile unchanged and fully spent close meter untouched |

Boundary tests use the same pinned profile for each baseline and constrained replay, precharging the existing meter rather than altering its profile/hash or creating a permissive replacement. An explicit finite synthetic work limit distinguishes quota rejection from Int64 counter overflow. The fixture factory accepts an optional test profile; all existing financial and conservation assertions remain. Source-miss/new-key proposals are pure plans, not committed duplicate fills; future database uniqueness and receipt-first CAS remain mandatory.

**Fresh execution for this checkpoint**, distinct from all historical audit/remediation evidence:

| Run | Passed | Failed | Skipped | Outside focused selection |
|---|---:|---:|---:|---:|
| Supplemental Debug | 30 | 0 | 0 | 1,081 |
| Complete settlement Debug | 229 | 0 | 0 | 882 |
| Complete unit Debug | 1,111 | 0 | 0 | 0 |
| Complete unit Release | 1,111 | 0 | 0 | 0 |

Full Debug and Release solution builds each compiled all 11 projects, zero warnings/errors. Both complete suites are unfiltered, contain the same actual TRX test IDs, and preserve all previous 1,081 IDs. No failed build/test or newly demonstrated production defect. Focused selections overlap; do not sum them or configurations. Integration project compiled but no integration/PostgreSQL/browser/frontend tests ran. No restore, dependency change or software installation.

Evidence root: `C:\Projects\TradeCore\bin\AcceptedSettlement-20261128T164941Z-1c042da3`: immutable incoming checkpoint/doc copies, source checksums, logs/TRXs, test-ID comparisons, reviewed diffs, security/inventory checks and final Git preservation evidence. Original remediation/continuation artifacts and both frozen recovery sources remain unchanged. Runtime-source authentication, committed provenance, bounded provider IO, atomic receipt/fill/capacity/ledger/outbox persistence, unique identities, crash recovery and real PostgreSQL acceptance are still required.

Current repository is C:\Projects\TradeCore/main over verified 32f2fb4. Original 2f332a696b150c572ddd5aa395b6dea13dec031b remains unavailable; a new checkpoint commit preserves transparently reconstructed content and does not recreate that identity/tree. The existing 30-path inventory below is the exact intended checkpoint inventory (11 previously modified plus 19 previously untracked), not generated evidence. Commit preparation additionally redacts user-profile directory names in three recovery reports; originals/hashes remain frozen locally. LF/CRLF differences and file modes are reviewed explicitly. The default staged whitespace check reported one pre-existing blank line at EOF in the recovered concurrency test (line 295). Its byte-exact evidence was preserved; an explicitly recorded EOF-blank-only exception passes the remaining whitespace checks. This is an advisory formatting finding, not a failed test or production defect; no source was reformatted to hide it. No generated outputs, local secrets or caches are included.

A single checkpoint commit and normal fast-forward push are authorized only after all validation, secret review, inventory and Git-integrity checks pass. The exact commit and independently verified remote-main SHA are recorded in the run evidence/final handoff, outside this self-referencing document. A source push does not back up excluded TRXs, logs, binaries, manifests or frozen recovery folders; these still require an independent healthy backup. No E:/F: access or deletion, database/security changes, Stage 3B/4/6, financial store, execution, trading or shutdown. Next gate: a separately approved complete Stage 3A.2.1 provider acceptance plan; do not proceed automatically.


## Developer 2 continuation after Developer 1 usage-limit interruption — 2026-11-28

The user reported Developer 1's usage-limit interruption and assigned Developer 2 to continue the same remediation. Inspection found that Developer 1 had already saved the implementation, required reports and complete build/test evidence before handoff. Developer 2 verified the permanent C: repository, main/32f baseline, unchanged 11 modified/19 untracked inventory, no staged changes, no active build/test process and no other active team agent. No implementation restart was necessary.

Developer 2 inspected the planner, replay contract, bounded canonical encoding, fixture/replay regressions, original control and actual Git inventory. All 235 files in Developer 1's final source manifest and all 50 retained artifacts matched SHA-256 before these additive documentation changes. Retained Debug/Release PDB source checks independently matched 38 non-generated test, 24 application and 42 infrastructure documents per configuration; the earlier 41/27/45 counts include three generated documents each. All 1,016 earlier passing test names remain in both identical 1,081-case final suites. The original financial graph is unchanged modulo line endings. No scoped correctness defect requiring another code/test change was identified; this is continuation verification, not independent acceptance.

**Execution attribution:** every build/test row below was executed by Developer 1 during remediation and verified from retained logs/TRX/hashes by Developer 2. Developer 2 ran no build or test, because neither source nor test code changed and no missing/stale validation was found. The four expected control failures are pre-fix evidence; there are no unexpected final failures. Integration/PostgreSQL/browser/frontend tests were not run by either developer in this remediation. Source, tests, project/configuration files, RiskCalculator, Phase 4 and recovery sources were not modified during continuation.

Developer 2 completed the interruption/continuation records in this report, the settlement contract, handoff, status, roadmap and decisions. Before-edit document copies, checkpoint verification, after-edit hashes and complete final inventory are retained at `C:\Projects\TradeCore\bin\SettlementReplayContinuation-20261128T162936Z-0fc7b2c8`. Original validation manifests remain unchanged historical evidence; only these six documents intentionally differ from that source checkpoint. C: headroom was 8.05 GiB at takeover, above the 5 GiB floor; the continuation summary records final bytes. No E:/F: access, database work, later-stage implementation, commits, deletion or shutdown.

**Next gate:** manual assignment of an independent acceptance review of P2/P3 and these artifacts. Trusted replay-source authentication/durable integrity remains an unimplemented host/provider responsibility; an interface or unkeyed fingerprint alone does not establish it. Complete Settlement, Stage 3A.2.1 and Phase 5 remain unaccepted. Preserve all existing security, permission, deferred-browser and recovery blockers.


2026-11-28, Developer 1. `C:\Projects\TradeCore`, main, HEAD `32f2fb435423c223dd699829d650ee4410a6582e` unchanged. **P2/P3 remediated and validated offline; PENDING INDEPENDENT REVIEW.** No complete Settlement, Stage 3A.2.1 or Phase 5 acceptance.

## Original defect and failing control

The original planner validated its close budget against the current reservation profile and computed `exact-reduce-fill-v1` request hashes using that profile before examining the retained receipt. A legitimate profile rebase therefore changed the hash of an unchanged old request. Retrying with the old profile instead failed the current-profile check.

Before production edits, added `OriginalCommandReplaysAfterSuccessfulProfileRebase` and executed four deterministic cases: LONG/SHORT x current/historical budget. Each fixture successfully committed a simulated partial reduction and rebase through the actual offline ReservationCoordinator and checked the expected checkpoint before retrying.

| Pre-fix control | Passed | Expected failures | Skipped | Actual result |
|---|---:|---:|---:|---|
| Original command after rebase | 0 | 4 | 0 | Current budget: 2 IdempotencyConflict; original budget: 2 Rejected |

Control artifact root: `C:\Projects\TradeCore\bin\SettlementReplay-20261128T155700Z-8b0c2b80`.
Exact TRX filename: `results/replay-prefixed-control.trx`. Exit code 1; all failures were the expected Replay assertion. `build-control.log` passed with zero warnings/errors. Original planner/contracts and the exact failing test source are retained under `control-source/`, with `control-source-hashes.json`. No rollback or mutated production control was substituted. Post-fix controls retain the four same test identities/assertions, adding the explicit trusted receipt-retention arrangement required by the hardened API and asserting unchanged close-budget usage.

## Selected correction and rejected alternatives

**Preserve original immutable replay grammar/profile provenance.** Do not change v1 request hashes or reinterpret a historical command using current admission policy.

- `ExactSettlementPlanner.cs:52`: after owner validation, resolve the trusted account-scoped historical receipt before current admission/version checks.
- `SettlementReplay.cs:8`: archived original profile ID/version/hash.
- `SettlementReplay.cs:13`: versioned record containing original request grammar, receipt, profile provenance and expected receipt fingerprint.
- `SettlementReplay.cs:21`: ISettlementReplaySource, read-only trusted authority contract; no production/persistent implementation or DI registration.
- `SettlementReplay.cs:34`: bounded, invariant, domain-separated complete receipt fingerprint using a separately supplied verification budget.
- `SettlementReplay.cs:77`: verify archived registry/profile, record format/grammar, user/account/key, integrity and any supplied receipt copy; hash the candidate command with the ORIGINAL profile. Equal returns original Receipt and no Plan; changed financial identity returns IdempotencyConflict.
- `ExactSettlementPlanner.cs:62`: a bare receipt DTO cannot authenticate itself; absent valid source evidence it rejects.
- `ExactSettlementPlanner.cs:63`: new plans retain all existing current profile/certificate/version checks and close-budget accounting.
- `ExactSettlementPlanner.cs:178`: extracted frozen v1 request hashing with unchanged field order, length prefixes, invariant formatting and domain.

Rejected: dropping profile fields from the v1 hash (changes legacy identity); recomputing an old command under the latest profile (the defect); accepting caller checksums as authentication; rebuilding a financial write-set on replay; silently inventing missing historical provenance; resetting the close budget; adding database storage or a durable provider.

## Three distinct boundaries

1. **Stable semantic command:** authenticated user and owned user/account/position/order/fill identity, key, original expected versions, exact price/quantity, product/instrument, trusted specification/frame/fee/slippage versions, tick/step/multiplier/rate. The existing v1 hash also binds the operation's immutable ORIGINAL admission profile. That historical profile must not be replaced when the position later rebases.
2. **Historical authority:** ISettlementReplaySource must be a trusted application-owned dependency returning authenticated committed facts and their expected fingerprint from one immutable account-scoped snapshot. It must never use client receipt data or derive a supposedly trusted expected fingerprint from an untrusted response. ReceiptFingerprint is an integrity check, NOT a signature, commitment proof or authorization capability. A malicious in-process source/principal violates the host trust boundary; the API does not claim to defend against arbitrary code controlling those trusted dependencies.
3. **Current admission policy:** applies to new plans only. Old/missing/unregistered/mismatched current profiles still reject new requests. Historical replay requires the archived profile to remain available and unchanged, but does not require it to equal the current reservation profile.

No public raw receipt or self-consistent unkeyed hash bypasses the trusted lookup. Tests cover no authority, forged raw DTO even with a recomputed checksum, modified authenticated-read contents against the retained expected fingerprint, wrong scopes and unsupported provenance. This is interface-level/offline verification; actual authenticated persistent-provider enforcement remains unimplemented and unverified.

## Replay resource and result invariants

- Caller supplies a separate, bounded historical-profile verification meter. Missing, aliased-to-close, wrong-profile or exhausted verification meters fail closed; production code creates no replacement meter and never silently resets limits.
- Verification spends logical CPU/encoding/hash resources on that explicit meter. **The protected close budget and reservation state/usage remain unchanged on replay, conflict and replay rejection.** Physical memory reservation and provider lookup calibration are not proven.
- Source lookup keys are bounded before calling the source. Future providers must enforce bounded lookup/IO and authenticate archival provenance; this offline interface does not certify provider-owned work or buffering.
- Receipt formatting/hash allocations are reserved before field materialization/encoding. Every stored numeric component is bounded before formatting. No decimal, float or double intermediary.
- Replay evaluates no PNL, margin or fee formula and produces no new financial write-set, capacity event or outbox intent. The returned immutable receipt is the original historical result, including its original versions/balances; current state is not rewritten to those values.
- Repeated retries share an explicitly retained verification meter in regression tests. Later partials, profile upgrades and full closure preserve replay. A missing source record cannot convert a supplied old receipt into new authority.

The existing graph from `var e = s.TrustedEnvelope` through financial/capacity/posting/receipt/outbox creation is unchanged modulo line endings compared with control source. LONG/SHORT PNL, mathematical floor, rational residuals, exact fees, prefix margin release, deficit policy and complete write-set validation are unchanged. Shared close accounting still meters all new-plan primitives after the hash helper extraction.

## Compatibility and future persistence/versioning

The `SettlementReceipt` DTO and financial plan schema are unchanged. Existing v1 request hashes remain byte-compatible; two independent test encoders reconstruct the pre-remediation field sequence and compare exact SHA-256 values.

The Plan method retains existing parameters and adds optional trusted source/verification-budget parameters. **Behavior is deliberately tightened:** supplying only the old receipt argument now rejects. Callers must provide authenticated archived provenance; there are no production callers/integration in this slice. Do not guess missing profile metadata from the current position or silently backfill it from caller claims.

New replay evidence format 1 (`settlement-receipt-evidence-v1`) binds every receipt component, original profile and frozen request grammar through canonical UTF-8 length-prefixed fields. Unknown formats/grammars/profiles reject. Changing financial policy or receipt/fingerprint schema requires a new explicit format/grammar and retained readers for historical versions; never reinterpret old records under new rules.

A future separately approved persistent source must atomically retain the exact receipt, original profile ID/version/hash, request grammar and expected fingerprint with its committed fill, financial postings, capacity transition and outbox. Authenticate the committed root/head and read snapshot; retain archived profiles and bounded lookup configuration. If trusted metadata is absent for a legacy v1 receipt, replay is blocked pending audited recovery, not silently upgraded. Unique account/key and fill identity constraints, transactional receipt-first resolution/CAS, rollback, cross-worker replay and crash recovery remain future PostgreSQL acceptance work. An unkeyed hash alone never establishes these guarantees.

## P3 fixture correction

`ExactSettlementTests.cs:89` Advance now derives a fresh deterministic FillId from the fixture's next order version and sets it in both the proposed snapshot identity and request. Each distinct fill in three-partition tests is distinct; retry helpers preserve the exact original command/FillId. The prior arithmetic/conservation assertions remain unchanged. Two explicit LONG/SHORT tests verify distinct identities and same-fill replay.

The deterministic test-only receipt source retains multiple user/account/key records rather than overwriting an earlier receipt when later fills are retained. Retention occurs after complete offline write-set validation and is a SIMULATED trust authority, not a durable database/provider implementation. No persistent uniqueness constraint is added.

## Added regression inventory (65 cases)

| Test method | Cases |
|---|---:|
| OriginalCommandReplaysAfterSuccessfulProfileRebase | 4 |
| HistoricalReplaySurvivesLaterStateAndNeverSpendsCloseCapacity | 8 |
| ChangedOriginalFactsConflictAfterRebaseWithoutNewIntents | 18 |
| CorruptAuthenticatedReadIsRejectedWithoutSpendingCloseBudget | 16 |
| BareOrForgedReceiptCannotSupplyItsOwnAuthority | 2 |
| CrossScopeReceiptReplayIsRejected | 2 |
| HistoricalReplayDoesNotRelaxAdmissionForNewPlans | 3 |
| ReplayVerificationRemainsExplicitPinnedAndBounded | 5 |
| DistinctFillsHaveDistinctDeterministicIdsWhileRetriesRetainIdentity | 2 |
| OriginalV1RequestHashRemainsByteCompatible | 2 |
| TrustedLookupReplaysWithoutCallerReceiptAndAcceptsAnIdenticalDeserializedCopy | 1 |
| FullCloseReceiptRemainsReplayableWithoutReopeningThePosition | 2 |

Coverage includes LONG/SHORT, before/after partials, actual offline rebase, later retained fill, repeated retries with shared verification meter, an exhausted close meter, full closure, original-v1 compatibility, changed fill/position/order/version/market/fee facts, cross-owner/account, corrupt and oversized receipts, missing/unsupported historical metadata, missing/aliased/wrong/exhausted verification budgets, absent authority, identical deserialized copies and current new-plan rejection.

## Fresh validation evidence

No dependency/version changes, restore, database access or software installation. Existing installed SDK/packages/assets were reused with explicit C: CLI/temp/cache paths and automatic certificate generation disabled. Every operation checked SSD headroom above the 5 GiB minimum; observed space stayed above 8 GiB. Earlier Disk Event 7 entries refer to Harddisk0; no E:/F: access or disk repair.

| Run | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Pre-fix P2 control | 0 | 4 expected | 0 |
| Initial post-fix settlement | 138 | 0 | 0 |
| Expanded post-fix settlement | 194 | 0 | 0 |
| Final targeted replay/identity/compatibility | 65 | 0 | 0 |
| Complete final settlement Debug | 199 | 0 | 0 |
| Exact arithmetic Debug | 105 | 0 | 0 |
| Capacity/reservation filter Debug | 256 | 0 | 0 |
| Provider/lifecycle/concurrency Debug | 413 | 0 | 0 |
| Complete unit project Debug | 1,081 | 0 | 0 |
| Complete unit project Release | 1,081 | 0 | 0 |

Full Debug and Release solution builds: all 11 projects, **0 warnings / 0 errors**. No unexpected build/test failures. Expected control exit code 1 is not a final regression failure. Both complete suites use zero filters/exclusions; they have identical 1,081 passing names, including every previous 1,016 name, all 199 settlement cases and all 26 concurrency cases.

Focused runs overlap; do not sum them or Debug/Release totals. The broad capacity/reservation filter includes eight new settlement cases containing Capacity in their method name: all previous 248 names plus those eight, not 256 unique capacity-only tests. Relative to the final unit catalog, targeted 65 omits 1,016; settlement 199 omits 882; arithmetic 105 omits 976; capacity filter 256 omits 825; provider filter 413 omits 668. These are intentional selection coverage differences, not skipped cases. Complete suites exclude zero unit cases. Integration project compiled but no integration/PostgreSQL/browser/frontend tests executed; prior five ledger skips are not fresh results.

`test-summary.json` records exact TRX counters/hashes. Original control source/hashes/logs/TRX, all incremental/final logs/TRXs, before/after manifests and final core/application/infrastructure/test DLL/PDB copies are preserved under the run root. Standard bin/obj outputs were refreshed by authorized builds; previous immutable run logs/TRXs/source manifests and frozen recovery sources remain unchanged. No historical test execution is claimed as fresh.

## Files and status

Task changes: existing ExactSettlementPlanner.cs and ExactSettlementTests.cs; new SettlementReplay.cs; additive current checkpoints in PHASE5_EXACT_SETTLEMENT_CONTRACT.md, DEVELOPER_HANDOFF.md, PROJECT_STATUS.md, ROADMAP.md and DECISIONS.md; this new report. Existing contracts, accepted arithmetic/capacity/provider implementation, RiskCalculator, Phase 4, project/package configuration, model/migrations and all database/security configuration are preserved.

Full final tracked/untracked inventory (pre-existing reconstruction changes retained; nothing staged or committed):

```text
 M docs/DECISIONS.md
 M docs/PROJECT_STATUS.md
 M docs/ROADMAP.md
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderDataReader.cs
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactTypeMappingSource.cs
 M tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj
 M tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj
?? docs/DEVELOPER_HANDOFF.md
?? docs/PHASE5_EXACT_SETTLEMENT_CONTRACT.md
?? docs/PHASE5_EXACT_SETTLEMENT_REPLAY_REMEDIATION.md
?? docs/PHASE5_STAGE3A21_CONCURRENCY_VALIDATION.md
?? docs/PHASE5_STAGE3A21_FOLLOWUP_REMEDIATION.md
?? docs/PHASE5_STAGE3A21_P3_LIFECYCLE_REMEDIATION.md
?? docs/PHASE5_STAGE3A21_PROVIDER_REMEDIATION.md
?? docs/REPOSITORY_RECOVERY.md
?? docs/REPOSITORY_RECOVERY_INVENTORY.json
?? src/TradeCore.Application/FinancialArithmetic/Settlement/ExactSettlementContracts.cs
?? src/TradeCore.Application/FinancialArithmetic/Settlement/ExactSettlementPlanner.cs
?? src/TradeCore.Application/FinancialArithmetic/Settlement/SettlementReplay.cs
?? tests/Shared/ExactTextObservationReader.cs
?? tests/TradeCore.IntegrationTests/ExactProviderTextNullPostgresTests.cs
?? tests/TradeCore.UnitTests/ExactProviderBeginLiteralTests.cs
?? tests/TradeCore.UnitTests/ExactProviderConcurrencyValidationTests.cs
?? tests/TradeCore.UnitTests/ExactProviderLifecycleTests.cs
?? tests/TradeCore.UnitTests/ExactProviderTextNullTests.cs
?? tests/TradeCore.UnitTests/ExactSettlementTests.cs
```

## Remaining gates and recommended next review

Request an independent review of historical replay provenance, trusted source responsibilities, unchanged v1 hash semantics, complete receipt fingerprint bounds, zero close-meter/reservation changes on replay, P3 identity fixtures and the exact four-fail/65-pass control evidence. Remediation is **PENDING INDEPENDENT REVIEW**, not accepted.

No production replay authority, durable reservations/idempotency, financial ledger/store, transaction atomicity, PostgreSQL verification, execution integration or trading. Complete Settlement/Stage 3A.2.1/Phase 5 acceptance remains separate. Preserve database permission freeze, runtime credential-security blocker, deferred browser verification, unavailable original-commit provenance and backup/legacy-cleanup gates. No E:/F: access, recovery deletion, commits/pushes, Stage 3B/4/6 or shutdown. Stop for manual approval.
