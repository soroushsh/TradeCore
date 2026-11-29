# Phase 5 Stage 3B — durable reservation architecture draft

2026-11-28. **PROPOSED DESIGN ONLY — NOT APPROVED, NOT IMPLEMENTED.**

Stage 3A.2.1 final independent acceptance remains outstanding, blocked by reviewer independence in the preceding review. This document neither changes that status nor authorizes Stage 3B, Stage 4, persistence deployment or execution. The offline exact settlement contract retains its previously granted scoped acceptance. Phase 5 remains incomplete.

## 1. Checkpoint, evidence and precedence

Preparation checkpoint: C:\Projects\TradeCore, main, HEAD `e4a52f8c3658d695412f7fb11c3c91764a51df6e`; six modified tracked and eleven untracked paths preserved. All 246 checkpoint file hashes matched before this documentation assignment. No application/test/configuration changes, builds, tests, PostgreSQL access or secret inspection.

Retained execution, not new validation: complete Debug/Release units 1,228 passing each; provider units 530; PostgreSQL core 217 and older controls nine; 226 unique PostgreSQL cases; zero failures/skips in those final selections; clean solution builds. See [final native revalidation](PHASE5_STAGE3A21_FINAL_NATIVE_REVALIDATION.md), [typmod remediation](PHASE5_STAGE3A21_TYPMOD_REMEDIATION.md) and their ignored evidence directories. Optional citext remains unqualified; actual unknown-OID delivery unverified; five installed-ledger cases excluded. None establishes financial persistence or durability.

The preceding read-only preparation report supplies this draft's proposals. Historical transaction/ledger documents describe decimal and locking alternatives that are not automatically current policy. The later exact arithmetic/settlement contracts constrain this proposal, but do not approve its new durable design. Conflicts are listed below rather than silently resolved.

## 2. Current components: reuse and missing authority

Paths below are relative to C:\Projects\TradeCore.

| Existing source | Reusable capability | Missing durable responsibility |
|---|---|---|
| `src/TradeCore.Application/FinancialArithmetic/Units.cs`, `Rational.cs`, capacity `BoundedArithmetic.cs` | BigInteger scale-28 price/quantity, scale-112 money, canonical rational and metered primitives | No persistence, ownership or physical resource reservation |
| `Capacity/CapacityProfile.cs`, `CapacityCertificate.cs` | Version/hash-pinned profiles, bounded admission/close proof and verification | Registry is in memory; no durable historical profiles or account-wide encumbrance |
| `Capacity/CloseReservation.cs` | Pure partial reduction, prefix release, allocation, deficit and prospective rebase | A simulation cannot consume an authoritative financial reservation |
| `Capacity/ReservationJournal.cs` | Atomic receipt/state contract, receipt-first CAS, sealed events and bounded replay | No production provider; scope string does not establish authenticated account ownership |
| `tests/TradeCore.UnitTests/DeterministicReservationJournal.cs` | Deterministic shared test authority and simulated crashes | Not PostgreSQL, disk durability or cross-process authority |
| `Risk/PositionActionCoordinator.cs` | Ownership-aware validation and optimistic retry contract | Standalone position commit cannot safely become a separate financial commit |
| `FinancialArithmetic/Settlement/ExactSettlementContracts.cs` | Complete immutable limited settlement plan and `SettlementCapacityIntent` | No transaction owner, persisted receipt or ledger implementation |
| `FinancialArithmetic/Settlement/SettlementReplay.cs` | Original grammar/profile replay and separate bounded verification | Trusted persistent replay source and committed-head authority missing |
| `src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialDbContext.cs` | Isolated opt-in SELECT provider | SaveChanges/non-query refusal remains intentional; no writer to reuse unchanged |
| `src/TradeCore.Application/Paper/PaperTransaction.cs` | Complete-transaction intent/interface | Decimal draft cannot persist the exact settlement model unchanged |
| `src/TradeCore.Domain/PaperLedger.cs`, existing EF mappings/migrations | Ownership/ledger scaffolding | Legacy nominal decimal schema, not exact component/residual persistence |

No production implementation of `IReservationJournal`, `ISettlementReplaySource`, `IPositionActionStore` or `IPaperTransactionStore` was found during preparation. Interfaces and tests are not evidence of durable behavior. Preserve existing public/offline contracts; introduce explicit new boundaries rather than changing accepted semantics under existing names.

## 3. Five distinct obligations

| Dimension | Meaning | Proposed authority | Must not be confused with |
|---|---|---|---|
| Financial margin | Owned funds encumbered for an order/position | Exact ledger and balance projections | Computational work allowance or a guaranteed maximum loss |
| Risk exposure | Versioned policy measure of potential loss/notional/open commitments | Risk calculations and locked aggregate state | Cash, margin or a capacity certificate |
| Logical computational capacity | Modeled operation/GCD/bit/work/input/output/evidence/counter requirements | Pinned profiles and durable capacity-pool accounting | Physically reserved RAM, CPU time, disk or database availability |
| Operational retry budget | Bounded attempts, elapsed time, I/O and operational work for processing/recovery | Separately configured operational policy | Permission to repeat financial consumption or reset protected close capacity |
| Protected-close resources | Retained logical allowances and supporting operational provision for remaining reducing actions | Reservation epoch plus account/system provisioning | Spendable margin, general entry allowance or an expiring worker lease |

These dimensions need separate units, owners, limits, records and reconciliation. No conversion rate between them is implied. A failed transaction does not refund CPU/memory already used, although uncommitted financial changes roll back. Failed growth admission must not drain an admitted position's protected allowance. Physical provisioning and retry-overhead certification remain unverified prerequisites, not guarantees supplied by this draft.

## 4. Owned identities, provenance and lifecycle

Proposed identity chain:

`User -> TradingAccount -> VenueAccount -> Product/Instrument -> Position/Leg -> Reservation -> Epoch`

Use stable IDs plus composite ownership keys. Include purpose, asset, position mode/leg and optional entry-plan/stage, source/channel and configuration revision. Venue references are internal account identities, not client credentials or invented exchange endpoints. Resolve user ownership from authenticated application authority; a caller-supplied UserId, UUID or scope string is not proof.

### Separate reservation purposes

| Purpose | Candidate transitions |
|---|---|
| Pending entry | Proposed -> Active -> PartiallyConsumed -> Consumed; only verified unfilled remainder eligible for Cancelled/Expired |
| Protected close | Active -> PartiallyConsumed -> Consumed; old epoch may become Superseded only with an atomically established replacement |

**Proposed safety invariant: protected-close resources do not expire or become cancellable while live exposure still depends on them.** This preserves the existing pinned-close intent; durable policy approval is still required under D03. A worker lease can expire without releasing the position's protected capacity. A reservation linked to a flat position releases only proven unused obligations; financial release and retained-history accounting remain distinct.

Every transition uses expected version/head and records its cause. A reduction consumes only actual filled quantity. Pending-order cancellation does not close a position, refund charged fees or release filled-position margin. Terminal records remain available for replay.

Profile history is immutable by `(Id, Version)` with canonical bytes, hash, grammar, cost model, codec and calibration provenance. Publishing a new profile never edits an existing admitted epoch. Rebase retains historical counters/fees/evidence, proves new obligations separately and replaces the active epoch atomically. Failure leaves the previous epoch unchanged. Old-profile receipts remain replayable using their original grammar/provenance.

## 5. Transaction-participant boundary

Recommended responsibility split, names provisional:

- Domain transition evaluator: deterministic proposed state, invariants and complete capacity intent.
- Owned reservation reader: bounded account-scoped committed receipt/state snapshot.
- Durable reservation participant: load/check/stage changes inside a caller-owned connection and transaction; **no autonomous commit**.
- Financial transaction coordinator: own lock acquisition, validation, complete write-set, retries and final commit.
- Recovery/reconciliation services: verify retained facts and report mismatches without silently repairing history.

Current offline `ReservationCoordinator.Consume`/journal `TryCommit` must not be wired as an independently committed preliminary step before settlement. Preserve them as offline contracts/oracles; design a transaction-aware participant explicitly. Keep the SELECT-only `ExactFinancialDbContext` refusal intact. Any future write adapter needs separate review and authorization, not a bypass around the sealed methods.

Why one transaction: a committed capacity decrement followed by a failed fill would destroy valid close protection; a committed fill without capacity/receipt/ledger changes could duplicate execution or conceal liabilities. A successful operation must atomically commit:

`order + fill + position + margin + fee + PNL + deficit + rational residuals + reservation event/head + balanced journals + receipt + financial outbox`

The accepted `SettlementCapacityIntent` is preparation data for that same write-set. It is not commit authority. Reuse accepted fixed-anchor/prefix allocations, signed residual deltas, original replay grammar and fee/slippage-once semantics. Active protections, pooled Cross Margin and broader products are outside the accepted isolated settlement scope and require extensions, not relaxed checks.

## 6. Candidate concurrency strategy and historical conflicts

| Strategy | Benefit | Limitation |
|---|---|---|
| CAS alone | Detect stale versions | Does not alone protect account-wide predicates or multi-row financial state |
| Account locks under Read Committed | Simple serialization of a proven single-account aggregate | Future shared pools/predicates can escape the proof |
| Serializable + deterministic aggregate locks + CAS | Detect predicate anomalies while explicitly serializing financial authorities | Whole-transaction retries, lock contention and consistent participation required |

**Recommended candidate, NOT APPROVED:** Serializable transactions with aggregate row locks, deterministic ordering and explicit version/head checks. Compare throughput only after correctness tests; do not weaken isolation to make a test pass.

Historical conflicts:

- `PHASE5_TRANSACTION_ARCHITECTURE.md` section 6 specifies frames -> accounts -> policies -> orders -> positions -> protections.
- Its close/protective workflow summaries also contain position/order sequencing that must be reconciled with that global sequence.
- The preceding Stage 3B preparation proposed shared authorities -> account -> capacity pool -> position -> reservation -> order -> protection.

These are competing descriptions, not concurrently valid protocols. Do not deploy code following different orders.

Candidate hierarchy for review:

1. Shared aggregate authorities required by the operation: user-wide policy/loss state, system resource pool, mutable shared market-liquidity/frame-consumption authority. Order by fixed authority category and stable scoped ID.
2. Accounts, sorted by `(UserId, AccountId, VenueAccountId)`.
3. Account capacity pools and margin/risk groups, sorted by kind/ID.
4. Positions/legs, sorted by stable ID.
5. Reservations/epochs, sorted by stable ID.
6. Orders, sorted by stable ID.
7. Protections, sorted by `(PositionId, Sequence, Id)`.
8. Remaining mutable financial heads, sorted by declared category/ID; append-only inserts follow validated state.

Immutable versioned metadata can be read without pretending it is a mutable consumption authority. Never discover a need for an earlier lock and acquire it out of order: abort/restart with the complete lock set. Lock the parent authority for absent child rows; uniqueness remains a final database guard. All writers, administrative flows and future reconciliation changes must obey one approved order. Cross-account actions are future scope, not implicitly enabled.

Deadlock/serialization retry means a new transaction, fresh state and full revalidation, preserving command identity. No retry of only SaveChanges or the final statement. Retry limits/timeouts/backoff and reducing-exit exhaustion handling are unresolved under D06.

## 7. Persistent idempotency and recovery

Proposed transaction workflow:

1. Authenticate and resolve owned account; begin the caller-owned transaction and acquire the required locks.
2. Resolve receipt and state coherently. Identical committed command returns the original receipt; changed payload under the same key conflicts.
3. Only when no matching receipt exists, evaluate current versions, risk, market provenance and remaining obligations.
4. Prepare/validate all financial and capacity changes, enforce uniqueness, stage them and commit once.
5. Acknowledge only committed results. Publish external effects later from committed outbox records.

Receipt lookup precedes rejection for stale versions, closed positions or changed current profile. Preserve `exact-reduce-fill-v1` bytes/profile semantics; new command families receive explicit grammar versions. Account-scoped persistent uniqueness and fill-source identity prevent replay using a different request facade. A digest is an integrity check, not authenticated storage or proof of commitment.

| Failure | Required proposed outcome |
|---|---|
| Before transaction or before any write | No durable financial change |
| After any staged component, before commit | All staged financial/reservation components roll back |
| After commit, before acknowledgement | Same-key retry returns original receipt, no new consumption |
| Connection lost during commit | Unknown outcome; resolve original key against trusted storage before another mutation |
| Crash during rebase | Old epoch or complete new epoch, never a partial replacement |
| Restart | Recover committed state/profile/head, never fabricate a fresh reservation |

Recovery uses bounded ordered history from a verified checkpoint, with retained profiles and receipt authority. Snapshot compaction must not delete committed evidence or lose replay lookup. Reject missing, duplicated, altered or truncated transitions. Hash chains do not detect restoration of an entirely older self-consistent database; D12 must establish a trusted restore/high-water policy before recovery can authorize new exposure.

## 8. Conceptual PostgreSQL schema — no DDL

| Proposed logical entity | Responsibility / key and constraints |
|---|---|
| CapacityProfileHistory | Immutable canonical profile; unique `(ProfileId, ProfileVersion)`, retained hash/grammar/model/codec provenance |
| ReservationCapacityPools | Explicit scoped ceilings, encumbered/consumed quantities and version; nonnegative dimension-specific values |
| DurableReservations | Stable owned ID, purpose, lifecycle, active epoch and committed head/version |
| ReservationEpochs | Immutable certificate/admission provenance and predecessor; unique `(ReservationId, EpochId)` |
| ReservationEvents | Immutable transition, previous/next head and sequence; unique reservation/version and operation identity |
| ReservationCheckpoints | Immutable exact projection anchored to an event/head; unique reservation/checkpoint version |
| FinancialOperationReceipts | Account-scoped key, versioned request identity, original profile, result/fingerprint and committed provenance |
| RecoveryCheckpoints | Verified bounded replay anchor and high-water expectations; not a second independently committed financial authority |
| FinancialOutbox | Owned immutable financial event identity linked to its operation; mutable delivery bookkeeping separated from financial payload |

All owned links must carry corresponding UserId/AccountId/VenueAccountId/PositionId components where applicable. Separate primary UUIDs and composite alternate keys support composite FKs; UUID uniqueness alone cannot prevent cross-owner linkage. No cascade deletion of historical financial records. Specify nullable-key semantics explicitly, especially before introducing Hedge Mode or unbound entry reservations.

Required indexes: owned account/key receipt lookup; active reservations by account/position/purpose; ordered event/checkpoint replay; fill-source duplicate lookup; pending outbox delivery. Unique constraints are authoritative even when application locks are correct.

Represent exact integral price/quantity/money components as unconstrained NUMERIC, rational values as separate normalized n/d components, and counters with an approved finite integer format. Enforce finite/integral/sign/magnitude rules before coercive casts. No universal numeric(28,10), decimal fallback, fractional division materialization or silent rounding. Supported quantum/profile/provider ceilings remain explicit. Do not reinterpret existing nominal columns as units or overwrite legacy history; the 46-column/frozen-legacy migration impact needs separate review.

Invariant ownership:

- Domain: quantity conservation, alignment, normalized rational transitions, exact calculations and lifecycle legality.
- Application: principal binding, trusted market/policy facts, complete write-set and resource-budget selection.
- Database constraints: owned FKs, idempotency/fill uniqueness, valid integer/sign/version domains and immutable history enforcement.
- Transactional persistence: lock/CAS checks, atomic heads/projections/receipts/journals/outbox and commit outcome.
- Reconciliation: independently derive projections and compare events, fills, fees, PNL, deficit, residuals and resource encumbrance.

Cross-row conservation cannot be established by a row CHECK alone. Future controlled operation routines and deferred seals need their own exact implementation/privilege review. Existing decimal ledger SQL admits only limited administrative templates and is not this exact schema.

## 9. Conservation and reconciliation

For a finite granted logical obligation, reconcile its remaining, consumed and explicitly released portions in its own units. Retained evidence continues occupying storage after a close; do not report it as freed merely because exposure is flat. Operational work spent on failed attempts is separate from committed economic events and needs its own bounded accounting.

Financial invariants include:

- Quantity before = quantity after + actual reducing fill; no reversal or over-close.
- Cancellation releases at most the verified unfilled order reservation; fees already charged are not refunded by default.
- Financial margin, entry risk and logical capacity remain independently reconciled.
- Rebase retains historical consumption; failed admission leaves the old close reservation intact.
- Economic PNL = posted book PNL + exact rational residual. Signed residual changes do not fabricate cash.
- Cash and subsidiary residual postings balance, preserve lineage and reconcile to immutable fills/receipts.
- No duplicate fill, fee, release, receipt or financial outbox event.
- Deficit cannot silently fund new exposure; valid reducing exits are not rejected solely for insufficient available cash under the approved policy.

Reconciliation compares pool totals, reservation history/head, order/fill/position quantities, margin, cash journal projections, fee/PNL attribution, deficits, residual claims, receipts and outbox completeness. Inconsistency stops additional exposure and opens an incident; no automatic history rewrite or unsupported assertion that all exits remain computable under corrupt state.

## 10. Financial safety decision register — all new choices unresolved

Recommendations below are **not selected policies**. Explicit approvals must identify scope/version and acceptance criteria. Previously approved deficit/ONE-WAY/deterministic-frame decisions remain binding; this register does not reopen them implicitly.

### D01 — Pending-entry expiration

- **Current behavior:** order states include Expired, but no durable expiry scheduler/reservation policy is implemented.
- **Options:** no automatic expiry; explicit instrument/order time-in-force with server deadline; inactivity-based expiry.
- **Financial risks:** racing fills, client-clock manipulation and premature release of commitments.
- **Recommendation:** explicit versioned time-in-force/deadline from trusted server policy; lock and release only proven unfilled obligations. No guessed default timeout.
- **Dependencies:** trusted clock policy, matching/cancellation state machine, idempotency, transaction boundary.
- **Required approval:** deadline authority, allowed time-in-force modes and expiry/fill race semantics before implementation.

### D02 — Partial-fill cancellation

- **Current behavior:** pure partial-fill/state/position validators exist; no durable cancellation transaction.
- **Options:** cancel only unfilled remainder; cancel plus separately requested reducing close; automatic flatten.
- **Financial risks:** double release, unintended liquidation, refunding consumed fees or breaking SL/TP coverage.
- **Recommendation:** cancel the unfilled remainder only; preserve fills, live position margin and close protection. Closing requires a distinct validated command. Fee-buffer release must use exact remaining entitlement.
- **Dependencies:** fill uniqueness, complete order state, protection coverage and margin/ledger allocation.
- **Required approval:** cancellation/fee-buffer allocation policy and residual treatment; no automatic flattening without separate authorization.

### D03 — Protected-close capacity

- **Current behavior:** pinned offline reservations survive prospective profile changes; there is no durable pool or protected physical allocation.
- **Options:** non-expiring close obligation; expiring/reclaimable obligation; replacement only after re-certification.
- **Financial risks:** reclaiming resources from live exposure can make a legitimate close impossible; unbounded retention can exhaust admission resources.
- **Recommendation:** no expiry/reclamation while dependent exposure exists; replacement only with an atomic proven successor, release only proven unused obligations. Bound additional entries and fund recovery/operational overhead separately.
- **Dependencies:** account/system resource pools, retained profile availability, recovery/evidence quotas and physical calibration.
- **Required approval:** durable non-expiry/release rules, pool ceilings and provisioning obligations. A logical certificate alone is not an uptime guarantee.

### D04 — Market prices or fees exceed the certified domain

- **Current behavior:** `CloseReservation.Reduce` rejects positive prices above MaximumPriceUnits or rates outside the pinned fee envelope. Admission is conditional on that bounded domain.
- **Options:** reject out-of-domain simulation frames under an explicitly bounded paper product; re-certify before broader execution; define a separately certified emergency settlement path.
- **Financial risks:** clamping falsifies economics; unchecked widening breaks capacity proofs; blanket rejection could block a needed risk-reducing exit.
- **Recommendation:** approve an explicit deterministic paper market/fee domain before exposure; allow prospective widening only after proof/provisioning. Do not enable exposure while the required exit domain has no proven supported path. Keep a separate emergency decision under D05.
- **Dependencies:** trusted/versioned frames and fee schedules, certificate bounds, retry/recovery and emergency policy.
- **Required approval:** supported domain and behavior on violation. No price/fee clamp, guessed cap or assertion of universally possible closes.

### D05 — Emergency risk-reducing exits

- **Current behavior:** approved deficit handling allows valid reducing exits despite loss/fee shortfall; numeric-domain, provenance and infrastructure failures remain distinct unresolved cases. No emergency execution path exists.
- **Options:** independently certified reducing-only emergency path; operator-assisted recovery with new entries halted; unchecked arithmetic/budget bypass.
- **Financial risks:** bypass can corrupt quantities/ledger; stopping indefinitely can strand exposure; invented prices/funds falsify settlement.
- **Recommendation:** design and independently certify a narrowly bounded reducing-only recovery/emergency path before claiming general exit availability. Until approved/proven, keep execution disabled; operators must not manufacture fills or funding.
- **Dependencies:** D03/D04/D06/D12, trusted market source, ownership/OCO controls and atomic exact posting.
- **Required approval:** triggers, authority, permitted instruments/actions, evidence and operating procedure. Unchecked bypass is not recommended.

### D06 — Retry-budget exhaustion

- **Current behavior:** logical operation budgets and deterministic replay exist; no production transaction retry policy or durable operational attempt authority.
- **Options:** bounded whole-transaction retries with escalation; indefinite retries; consuming protected close allowance on every failed attempt.
- **Financial risks:** retry storms, duplicate work after unknown commit outcome and exhaustion of resources needed to close.
- **Recommendation:** separate bounded operational retries from protected close commitments; preserve the original key, resolve ambiguous commits first, and escalate exhaustion under an approved reducing-exit policy. Never retry just the final write or reset capacity invisibly.
- **Dependencies:** SQLSTATE classification, timeouts/backoff, outcome resolution, operational headroom and emergency procedures.
- **Required approval:** retry/time budgets, escalation ownership and reducing-exit behavior. No retry counts/timeouts are selected here.

### D07 — Cross Margin

- **Current behavior:** flags/previews are not a pooled-margin implementation; accepted settlement models segregated position margin.
- **Options:** retain isolated margin; introduce separately modeled pooled equity/maintenance/liquidation; treat all available cash as reusable per position.
- **Financial risks:** double pledge, correlated losses and one position draining another's exit resources.
- **Recommendation:** retain current limited settlement scope until an explicit margin-group model, aggregate locking, collateral allocation and resource protection are approved. Do not equate cash sharing with Cross Margin support.
- **Dependencies:** exact pooled ledger, mark/funding policy, liquidation semantics, loss limits and account-wide capacity proof.
- **Required approval:** collateral pool, allocation, liquidation/deficit and recovery policies; separate implementation authorization.

### D08 — Hedge Mode

- **Current behavior:** approved V1 is ONE-WAY; existing active-position uniqueness uses account/symbol. No independent opposing-leg implementation.
- **Options:** retain ONE-WAY; add explicit independent legs; infer hedge legs from order side.
- **Financial risks:** accidental reversal, wrong-leg reduction, netting distinct liabilities or shared protective coverage.
- **Recommendation:** preserve ONE-WAY now; reserve explicit PositionMode/Leg identity and ownership for a future approved Hedge Mode. Never infer a leg from an ambiguous symbol/side tuple.
- **Dependencies:** venue capabilities, position identity/uniqueness, margin model, risk/close/protection validation and reconciliation.
- **Required approval:** hedge/netting semantics and per-leg margin/protection policy before schema/behavior changes.

### D09 — Two-/three-stage entries

- **Current behavior:** future requirement recorded; no durable staged-entry planner or unified staged margin engine.
- **Options:** one parent risk/margin plan across stages; separately approved redistribution; independent full budget per stage.
- **Financial risks:** multiplying permitted risk, duplicate reservations, stale signal revisions and unsafe cancellation/reallocation.
- **Recommendation:** parent plan with one aggregate risk/margin/capacity obligation, explicit stage allocations and atomic fill/cancel/rebase; prohibit each stage acquiring a fresh full budget.
- **Dependencies:** D02/D07, trusted signal/config revisions, pending/open aggregate risk and protection updates.
- **Required approval:** stage weights/triggers, allocation/reallocation and failure policies; future feature implementation remains unauthorized.

### D10 — Daily/monthly/yearly loss limits

- **Current behavior:** daily hypothetical/snapshot risk checks exist; durable user-wide monthly/yearly counters and halt policy do not.
- **Options:** realized net loss; realized plus unrealized loss; alternative approved inclusion of fees/funding and periods.
- **Financial risks:** timezone/reset loopholes, inconsistent cross-account totals, missing fees and halt races.
- **Recommendation:** approve a precise ledger-derived loss definition and calendar first, then enforce aggregates across owned accounts; halt additional exposure while preserving valid reducing exits. Do not choose realized/unrealized treatment or calendar implicitly.
- **Dependencies:** audited fills/fees/funding, trusted timezone/calendar, user-level locks and policy versioning.
- **Required approval:** inclusion/exclusion rules, period boundaries, reset/recovery authority, account scope and pending-order behavior.

### D11 — Master Stop/Play

- **Current behavior:** roadmap requirement, not an implemented global/user/account/channel execution switch.
- **Options:** block new exposure only; block plus cancel unfilled entries; flatten positions; pause every action including exits.
- **Financial risks:** accidentally disabling protective exits, treating Play as replay authorization or flattening without consent.
- **Recommendation:** separate new-exposure gates from reducing actions; preserve valid closes/protections. Pending-entry cancellation is explicit policy. Play revalidates pending work rather than automatically resubmitting old commands.
- **Dependencies:** D01/D02/D10, authenticated control scope, audit history and versioned policy checks inside transactions.
- **Required approval:** scope precedence, cancellation/flatten semantics, permissions and resumption rules. No switch is enabled by this draft.

### D12 — Recovery high-water authority

- **Current behavior:** offline recovery receives trusted root/head expectations; test backing can simulate restoration. No independent persistent anti-rollback authority or restore procedure exists.
- **Options:** trust the database under a defined crash-only threat model; reconcile against separately retained high-water/checkpoint evidence; approve a stronger external authority.
- **Financial risks:** hash-valid old backup truncating committed receipts, duplicated fills after restore, unavailable external authority blocking recovery.
- **Recommendation:** state the threat model explicitly; treat trusted DB commit history as crash authority, and require independently retained verified high-water evidence plus controlled reconciliation for disaster restore before new exposure. Do not claim cryptographic anti-rollback without its actual implementation.
- **Dependencies:** independent healthy backup, WAL/restore policy, retained profiles/receipts, external venue reconciliation where relevant.
- **Required approval:** authoritative evidence location, writer/access trust, availability/failure policy and restore/resumption procedure. No external service or extra software is selected.

## 11. Future compatibility without feature implementation

Explicit venue/product/margin-group/position-leg/entry-plan/source/channel identities keep the design extensible for multiple users/exchanges/brokers, future Futures/Spot/Forex modes, Cross Margin, Hedge Mode, staged entries, channel-specific policies, automatic SL/TP revisions and real-exchange reconciliation. These dimensions need reviewed semantics and unique keys; they are not implemented capability claims.

New-entry halts must not automatically halt reducing exits. Protective revisions need stable idempotency, owned position/OCO coverage and the same financial transaction. Existing matcher, RiskCalculator and completed Phase 4 messaging boundaries remain unchanged. No real exchange endpoint or market metadata is invented.

## 12. Proposed milestones and acceptance — implementation unauthorized

| Milestone | Proposed components | Dependencies / required approval | Acceptance evidence required |
|---|---|---|---|
| 3B.0 Offline contracts | Owned reservation identity, lifecycle, immutable provenance and caller-transaction participant interfaces under the existing arithmetic/capacity boundary | Independent Stage 3A.2.1 acceptance; explicit offline implementation approval; relevant policy decisions | No autonomous commit; no decimal conversion; ownership/purpose/version and receipt-first contracts explicit; prior APIs/accepted behavior preserved |
| 3B.1 Pure conformance | New transition/replay/recovery tests, reuse deterministic journal as an oracle rather than production provider | Approved 3B.0 contracts, D01-D06/D12 requirements | Duplicate/changed-key, stale-version, expiry/cancel, partial/full, failed-rebase and profile/recovery adversarial cases; no invented expected counts |
| 3B.2 Schema/security proposal | Exact owned entity mappings, constraints/indexes, role matrix and additive migration review | Separate schema-preparation approval, legacy compatibility and precision decisions | No data reinterpretation; reviewed preconditions/SQL, integrality/ownership/uniqueness/immutability; no execution without another approval |
| 3B.3 PostgreSQL participant | Transaction-bound reservation/profile/receipt persistence, no independent financial transaction owner | Explicit deployment/permissions/test-write approval; accepted provider/schema; safe capacity/storage/backup | Real committed state, uniqueness, atomic stage/rollback, independent connection/worker concurrency and runtime isolation |
| 3B.4 Recovery/concurrency | Bounded verified checkpoints, outcome resolution, independent-process fault harness | D06/D12, approved process-kill scope and preserved evidence storage | Before-commit rollback; after-commit lost-ack replay; restart, contention, corruption/truncation/stale-head detection and exactly-once consumption |
| 3B.5 Independent reservation acceptance | Source/evidence/contract and limits review | All preceding evidence, reviewer independence | No unresolved P0/P1/P2; simulated versus durable versus unverified properties explicit |

Stage 3B supplies a reusable participant and recovery authority. Later Stage 4/financial work supplies exact balanced cash/residual ledger and complete transaction-store integration under separate scope. Component tests may use a caller-owned synthetic transaction harness; they do not prove production financial atomicity. Matcher/execution connection stays disabled until the combined financial system is independently accepted and execution separately authorized.

Required future tests include simultaneous over-reservation, independent-worker duplicate consumption, same-key changed payload, long/short partial/full closes, rebase/close and cancel/fill races, profile upgrades, lost acknowledgements, cross-owner/venue access, tiny/beyond-decimal values, precision boundaries, failure after every staged component, actual process termination around commit, receipt provenance and reconciliation. Each PostgreSQL test must verify committed state using independent connections/processes where applicable, preserve evidence and pass target/role checks. No test count or pass result is projected.

## 13. Security, storage and backup gates

The current dedicated runner is SELECT-only and cannot establish durable-write acceptance. Future schema deployment, controlled runtime/test writes, immutable-history enforcement, role grants and process/crash testing each require separate authorization. No default-connection fallback, superuser runtime, role provisioning or credential inspection. Runtime must not own ledger/history/functions or receive arbitrary posting/projection mutation authority. Bind administrative identity to the authenticated principal; no caller ActorId or checksum authentication.

Read-only preparation measurements retained here as planning evidence: repository 262,689,420 bytes (about 251 MiB); project outputs 204,043,285; ignored root evidence 54,321,048; Git metadata 961,097; source/other 3,363,990. Frozen concurrency snapshot 589,520,828 bytes; priority recovery folder 316,071. Both are on the same SSD, **not an independent backup**. Do not access E:/F: or rewrite either source.

Documentation-task entry free space: 6,422,130,688 bytes, about 5.981 GiB. Maintain >=5 GiB; a 1 MiB documentation allowance was checked before editing. No deletion/cleanup. Later bounded persistence work should begin only after a justified workload budget: provisional target >=10 GiB free (5 GiB floor plus 1 GiB build/temp, 1 GiB retained evidence and 3 GiB database/index/WAL growth). This is a planning recommendation, not authorization or a measured production requirement. Replace allowances with actual test/load estimates and retain committed test data.

Potentially regenerable current build intermediates are not permission to delete linked historical DLL/PDB/TRX/log/manifest evidence. No cleanup is selected here. An independently healthy backup must preserve Git/source, frozen recovery, ignored validation artifacts and hash manifests, with a restore check; a source push alone is insufficient.

## 14. Proposed next task and stop

After independent provider acceptance and explicit approval, the recommended first development slice is **offline ownership-aware durable reservation contracts and a pure lifecycle validator**, with deterministic conformance tests. It must state the caller-owned transaction boundary, receipt-first semantics, protected-close obligation, exact conservation and failed-rebase preservation. It must not implement PostgreSQL, weaken current provider write refusal or connect execution.

Before authorizing that slice, review the decision register and identify which choices are approved, deferred or blocking. No recommendation in this document silently selects a financial policy. Stage 3B remains unauthorized; Stage 3A.2.1 independent acceptance is outstanding. Stop for manual approval.
