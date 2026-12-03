## Master requirements architecture supplement — 2026-12-03 (current)

[Canonical requirements](TRADECORE_MASTER_REQUIREMENTS.md) TC-MR-AR01–AR12 are OWNER APPROVED responsibility boundaries; the realization below is **PROPOSED DESIGN — NOT APPROVED**, under O10. Preserve the existing package and exact accepted contracts. This documentation change implements nothing.

The modular monolith must distinguish ingestion, parsing/normalization, channel management, market data, indicator calculation, strategy evaluation, unified signal management, risk/capital admission, position/order lifecycle, exchange integration, financial ledger/reconciliation, and user configuration/analytics. Independent external and internal signal engines converge on unified owned signal handling and the same risk/capital authority. Messaging consumes committed outcomes; MessageBuilder and channel/parser output never authorize finance. Discover/analytics/eligibility remain separate from ingestion and execution.

Candidate flow: authorized source observations -> independent parser or versioned indicator/strategy intent -> unified owned revision/duplicate/conflict/deadline handling -> owned configuration resolution -> effective trusted market facts -> all source/direction/ratio/quota/period/margin/risk/capacity/Stop/recovery gates -> existing caller-owned atomic participation -> later committed execution intent. A signal accepted by parsing or R:R is not financially admitted. Forex and crypto require separate market-specific contracts, lots/pips/conversion/funding/swap and capabilities; no Forex routing through linear-USDT formulas.

Proposed admission evidence distinguishes received, accepted, submitted, filled-entry, current-open, partial-close and fully-closed counters from pending/UNKNOWN admission commitments. User/account/channel/strategy/instrument/market limits compose without double counting. Count events and thresholds require owner disposition; valid reductions/protection cannot be denied by a daily closed-trade quota or a growth-direction filter. Concurrent attempts must recheck the complete authority set; no per-engine quota bypass or unrelated-parent merge.

Proposed protection plans carry versioned TP level identity/allocation, actual fill and exact residual, breakeven condition/anchor and optional trailing/momentum decision lineage. No count/percentages/algorithm/trigger is chosen. Existing protection/resources survive unknown cancel/replace, duplicates and restart; realized fills are immutable. Staged parent monetary risk remains one budget, 30/70 or 20/30/50 defaults, no automatic recycling. Stop/Play preserves all causes and obligations. Cross N and S3 remain subject to the existing supplements, with zero new release authority.

New MR-AT scenarios are PLANNED / NOT RUN in the [matrix](PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md). Existing account observation implementation is only the bounded SRC-A slice, not operational authority. O06–O10, detailed D06/D12 and S01–S04 remain open; historical allocation cause remains UNRESOLVED. No implementation or later phase starts. STOP.

---

## Read-only account foundation Mission 01 — 2026-12-03 (current)

Owner-authorized Implementation Mission 01 is **IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REVIEW** for the bounded read-only account foundation only. This supersedes historical implementation-stop labels only within this explicitly authorized slice. No concrete exchange is selected; no live calls, credentials, runtime adapter registration, financial posting, resource release, migration or execution is included. Stage 3B.1 contracts are unchanged; Phase 5 and broader Stage 3B.2 remain incomplete. O06–O10, detailed D06/D12, final Cross N and S01–S04 remain open. Historical allocation cause 99,528 > 16,384 bytes remains UNRESOLVED. Author verification is not independent acceptance.

Final Debug and Release solution builds each passed with 0 warnings / 0 errors. Each configuration passed 87 focused cases and all 1825 unit cases, 0 failed / 0 skipped; the focused set is included in the unit total. IntegrationTests were built but not executed. Exact commands, parameterized identities, raw TRX/logs, limits and the 20-path mission inventory are recorded in the linked implementation report and bin/ReadOnlyAccountFoundation01-20261203/. No historical planned acceptance row is converted to PASS by these results.

Architecture supplement: the existing Exchange.Abstractions project owns immutable AccountSnapshot contracts and the single coherent IReadOnlyAccountProvider read. Application now references that IO-free project and owns pure AccountSnapshotValidator and AccountReconciliation. Domain, IExchangeAdapter, paper helpers, accepted financial arithmetic and reservation contracts remain unchanged. The deterministic provider is test-only. No API endpoint, DI registration, worker or execution consumer is added. Reconciliation estimates never authorize new exposure; resource release is always zero.

[Implementation report, evidence and exact mission inventory](READ_ONLY_ACCOUNT_FOUNDATION_01.md).

**STOP — pending independent review.**

---

# Stage 3B.2 Architecture Design

Mission: `TC-PHASE5-3B2-ARCHITECTURE-DATABASE-SECURITY-DESIGN-01`  
Revision: design-01, 2026-12-03, Asia/Dubai  
**STAGE 3B.2 DESIGN COMPLETE — PENDING OWNER APPROVAL.**

## Authority, baseline and package

This is a reviewable proposal, not an accepted production architecture or permission to implement. The current mission explicitly authorizes design despite broader 3B.0/3B.1 items remaining incomplete; it does not waive their later implementation dependencies. The accepted 3B.1 protected-dependency/R1 slice remains offline, TEST-ONLY and retention-only. No accepted arithmetic, provider, reservation, RiskCalculator or Phase 4 behavior is replaced. O06–O10 and detailed D06/D12 remain **PENDING OWNER APPROVAL**.

Companion documents: [Database Design](PHASE5_STAGE3B2_DATABASE_DESIGN.md), [Security Design](PHASE5_STAGE3B2_SECURITY_DESIGN.md), [Requirement and Acceptance Matrix](PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md), [Open Decisions Register](PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md), [Implementation Handoff](PHASE5_STAGE3B2_IMPLEMENTATION_HANDOFF.md). They form one design-01 package. The [incoming handoff](PHASE5_STAGE3B2_ARCHITECTURE_DATABASE_SECURITY_HANDOFF.md) and [archived preparation](PHASE5_STAGE3B_DESIGN_PREPARATION.md) remain unchanged historical inputs. The database document extends the existing 32-table candidate explicitly rather than introducing a competing replacement schema.

Accepted sources: [exact settlement](PHASE5_EXACT_SETTLEMENT_CONTRACT.md), [offline reservation](PHASE5_STAGE3B_OFFLINE_CONTRACTS.md), [protected-dependency contract](PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_RESOURCE_CONTRACT.md), [R1 remediation](PHASE5_STAGE3B1_WORK_BUDGET_BYPASS_REMEDIATION.md), [independent acceptance](PHASE5_STAGE3B1_WORK_BUDGET_INDEPENDENT_REVIEW.md). Latest scoped approvals govern older pending labels. Historical evidence is not freshly executed evidence.

## Architectural shape and subsystem ownership

Retain the modular monolith and existing .NET application/domain/infrastructure/API boundaries. Domain and pure application evaluation depend on immutable contracts, never EF, HTTP, clocks, credential stores or venue transports. Infrastructure implements IO ports. The API authenticates and dispatches; the application caller coordinates the single unit of work. Deployment into separate services is unnecessary for this stage. No Docker, Redis, RabbitMQ or new software is required by this proposal.

| Subsystem | Owns and produces | Consumes / allowed dependencies | Boundary and prohibition |
|---|---|---|---|
| Financial Core | Exact units, rational arithmetic, canonical financial grammar, operation-specific deterministic plans | Pinned unit/profile/certificate and trusted prior facts | Pure; no IO, price selection, funds creation, commit or generic arbitrary posting |
| Reservation Management | Original reservations/epochs, four-dimensional entitlement history, parent lifetime grants, preparation and replay contracts | Financial Core; coherent owned caller snapshot; original receipt source | Stages on caller transaction only; never begins/commits; consumption is not cash expenditure |
| Resource Protection | Dependency membership/finality, retained buckets, original profile/certificate compatibility, bounded work evidence | Reservation lineage; owned pending/fill/position/protection facts | Existing evaluator only Retain/Hold/Reject/Original Replay; zero protected consumption/release and no generated ConfirmedFlat; Grow/ReplaceEpoch unsupported |
| Financial Ledger | Immutable typed journal, cash/liability and rational subsidiary lines, fill attribution, joint seals and reconciliation | Accepted exact settlement plan and owned operation identity | Later Stage 4 implementation; balancing alone does not establish correct attribution; no arbitrary runtime journal API |
| Order Management | Owned parent/stage/order identities, order generations, submitted/partial/cancel/UNKNOWN observations and fill identities | Risk eligibility, reservation plans, trusted execution outcomes | Request/ACK/expiry is not cancellation proof; no independent balance/protection mutation |
| Position Management | ONE-WAY position quantity/cost anchor, reduction and protection lineage | Owned actual fills, exact settlement and original epoch | No unrelated-parent merge, reversal, Hedge activation or cost basis invented from rounded averages |
| Risk Engine | Versioned risk decisions, aggregate admission proof and cause-specific gates | Trusted financial projections, deficit, pending/filled/UNKNOWN, policy, market facts, reservation proof | Existing preview remains hypothetical; preview success never authorizes execution; no duplicate pool pledge |
| Signal Engine | Validated owned signal revisions, source provenance and original validated receipt/deadline | Independent parser output, subscriptions and configuration | Parser does not reserve funds, choose user authority or execute; later Phase 6 remains gated |
| Market Data | Versioned instrument mapping, ticks/steps, marks, fee/slippage schedules and freshness facts | Explicit verified external-provider ports or synthetic test facts | No symbol-spelling inference, guessed metadata, settlement clamping or claim that fixture facts authenticate a venue |
| Execution Engine | Local durable intent/outbox consumption, stable client order identity, external outcome reconciliation | Committed owned intent, fresh machine grant, approved adapter and capability set | Later phase; never calls venue inside financial DB transaction, blindly retries UNKNOWN, or claims network exactly-once |
| User Management | Identity/domain-user link, session state, owned account bindings, preferences and role assignments | Existing ASP.NET Identity/session infrastructure | Preferences cannot reset financial calendars/budgets; account reassignment cannot transfer collateral |
| Security and Authorization | Current principal/action/scope authority, revocation serialization, least privilege and audit policy | User Management; machine grants; separately controlled admin/recovery identities | No caller-selected actor; RBAC plus ownership/action checks; shared DB login is a trusted-service boundary, not per-user cryptographic proof |

Data ownership means the named subsystem defines its transitions. The caller may stage multiple subsystem effects through ports in one transaction; modules cannot bypass another module's validation by directly updating its projection. Read models and messaging are consumers of committed facts, not alternative financial authorities.

```mermaid
flowchart TD
  U[Authenticated user] --> A[Owned command and current authorization]
  S[Independent signal parser] --> V[Validated owned signal]
  V --> A
  M[Versioned market and fee facts] --> C[Application caller: one transaction]
  A --> C
  C --> R[Risk and aggregate gates]
  R --> P[Pure financial and reservation plans]
  P --> D[Resource protection validation]
  D --> W[Owned effects, receipt, seal, outbox]
  W --> DB[(Single database commit)]
  DB --> X[Committed outbox delivery]
  X --> E[Future verified execution adapter]
  X --> N[Independent Phase 4 messaging]
  E --> O[Owned observations: new caller transaction]
  O --> C
```

## Inter-subsystem contracts

| Contract | Producer -> consumer | Required identity/content and result |
|---|---|---|
| Owned command | API / authorized service -> caller | Server-derived user, owned account/venue, action, original namespace/key and exact immutable payload; session or machine grant; expected business versions; no client-supplied trusted role/flat flag |
| Trusted fact snapshot | Caller -> pure evaluators | Complete authority set; coherent versions/heads; source/signal/parent/stage/order generation/position/leg; pinned units/profile/hash; actual fill/cancel/finality facts; market/config/fee revisions; discovery alone grants no authority |
| Admission evidence | Risk -> reservation/caller | Distinct monetary-risk/margin/resource domains, disjoint current/proposed obligations, original parent lifetime charge, all applicable scope gates; missing unsupported economics fails admission |
| Prepared participation | Evaluator -> caller | Private validated immutable plan, original command/facts binding, exact before/after, effects and work checkpoint; provisional until whole caller commits |
| Protection evidence | Caller -> Resource Protection | Closed owned membership plus revision/head and complete content, explicit finality boundary, non-overlapping buckets and original history; missing valid facts Hold, malformed facts Reject |
| Settlement | Financial Core -> later ledger/position participants | Existing `exact-reduce-fill-v1` semantics, exact cash/residual attribution, per-fill fees, original profile, full typed expected write-set; reuse accepted formulas |
| Original receipt | Durable source -> caller/replay | Authenticated committed provenance, original canonical bytes/grammar and exact result, operation/source-use uniqueness, seal and complete effect membership; never trust a client receipt or self-computed hash |
| Committed event | Financial outbox -> messaging/execution/recovery | Owned event ID, original operation and ordinal, immutable versioned payload and commit provenance; separate mutable delivery status; consumer deduplication |
| Recovery authorization | Independent custodian + recovery actor -> writer authority | Verified lineage/head vector, old-primary isolation, approved generation/fence and resume evidence; ordinary process restart cannot promote itself |

Do not change original settlement hash grammar, PDR-S1 nullable-presence rules, PDR-W1 weights or accepted replay semantics. New durable wrappers retain the original bytes and grammar; any new outer encoding is explicitly versioned and reviewed before implementation. A textual capacity-profile ID maps immutably to its UUID/version/full hash; equality of balances, names or profile limits does not establish compatibility.

## Proposed caller protocol and lock reconciliation — O10 pending

Candidate: caller-owned SERIALIZABLE plus ordered authority locks and explicit optimistic CAS. This reconciles the historical frame/account/policy/order/position inversion in favor of one later authority-first order. This document selects the recommendation for review, not owner approval. All writers, routines, FK/unique checks, deferred validators, configuration changes and recovery paths must be reviewed against it. SERIALIZABLE still requires complete-transaction conflict handling; it does not eliminate all failures. [PostgreSQL isolation](https://www.postgresql.org/docs/18/transaction-iso.html).

| Rank | Stable ordering within rank |
|---|---|
| 1 | Recovery gate -> authorization/session or machine-grant authority -> system Stop/publication -> user/scope/period gates -> genuinely shared pools -> mutable frame/liquidity authority; fixed category then canonical key |
| 2 | Owned account authorities and current writer heads, sorted by `(UserId,AccountId,VenueAccountId)` |
| 3 | Account-local pool/group |
| 4 | Parent intent/budget |
| 5 | Position/leg |
| 6 | Reservation/active epoch/dependency head |
| 7 | Stage/order |
| 8 | Protection set |
| 9 | Other predeclared projections/bookkeeping |

Rank-1 authorization is an explicit design extension needed to serialize revocation with finance; no current source is claimed to use it. Recovery gate is shared for ordinary writers and exclusive for promotion. Authority rows for missing children already exist or are created under their owning parent authority; absence itself is not a lock. Same-rank keys discovered out of order or newly discovered earlier authority require abort/rediscovery. Never lock a later row and then fetch an earlier authority. Immutable metadata is read by retained revision; mutable publication pointers affecting eligibility require rank-1 coordination. Delivery-state transactions release delivery locks before invoking finance.

1. Bound and authenticate ingress. Derive owner/action; discover complete authority IDs without treating unlocked values as final.
2. Charge/resolve operational attempt control under the approved O07 policy outside finance; uncertainty cannot create a fresh attempt. No numeric retry policy is enabled by this step.
3. Begin caller transaction; lock the complete authority set in the above order, including current authorization. Authorize the requested action again. A receipt lookup must never leak to a revoked or foreign caller.
4. Resolve original receipt coherently before rejecting changed present business versions/profiles/dependencies. Matching canonical bytes return the original result, zero new effects; changed payload conflicts.
5. Read all applicable committed facts; revalidate expected business versions, current generation/grant/fence, original profile, gates, expiry, full membership and per-counter work floors. Recompute deterministic plans.
6. Stage every applicable participant, source-use claim, exact event/amount, projections, complete typed effects, receipt, seal, security success audit and immutable outbox in the same connection/transaction. Validate complete membership and conservation at finalization.
7. Recheck all current-authority predicates and CAS; commit once. An exception, failed predicate, quota failure or participant failure aborts the whole write-set. No savepoint permits retaining partial financial effects.
8. Acknowledge only established committed authority, subject to the selected D12 acknowledgement contract. Commit disconnection is UNKNOWN; resolve original identity through the current verified authority. No receipt in an old snapshot/replica does not prove abort.
9. Dispatch committed intents afterward. Record actual external outcomes in subsequent complete owned transactions. External UNKNOWN retains reservation and protection until verified reconciliation.

Authorization revocation linearizes on the same rank-1 authority: an operation already holding a valid shared authority can commit before revocation; revocation completes only after conflicting writers finish. An operation ordered afterward rejects. Exact expiry is rechecked at the final authorization check using trusted time; this is a transaction authorization instant, not a claim that wall-clock expiry can cancel an already completed commit. Owner review of this proposed race policy is recorded as S01 in the open register.

## Financial and resource invariants

For each exact original dimension, `Granted = Remaining + Consumed + Released`, all nonnegative. Margin and risk are distinct scale-112 money units in the accepted domain; Logical and ProtectedClose retain profile-defined units. No sums across currencies/domains and no conversion of opaque allowances into physical certification. Parent lifetime risk includes every original stage grant, including released/terminal records; availability restoration never automatically recredits the parent.

Pending, filled, UNKNOWN and surviving protection dependencies remain represented after cancellation, Stop, lease expiry, restart, projection rebuild or failed replacement. Existing accepted entry/nonprotected-release paths remain unchanged in their scope. The retention-only evaluator provides no new financial vector, consumption/release authority or ConfirmedFlat. The persistent first harness must retain this restriction unless a separate capability is explicitly approved. Positive replacement requires a later certified coexistence/atomic-successor contract.

PDR-W1 capture is a componentwise floor for every new evaluation; the private preparation checkpoint is a floor for revalidation. Stage/commit continue cumulative counters. Input limits are inclusive TEST-ONLY 32 nodes / 64 edges / 128 combined records / 65,536 evidence bytes / 256 identifier bytes / 100,000 work units. These are not production defaults; simultaneous maxima may exhaust work. Replays use bounded equality/lookup without producing new authority. Durable repeated-attempt charging is a distinct O07 decision; it must not debit protected-close backing.

Ledger integration later must preserve mathematical floor for signed gross, `delta exact economics = delta cash gross + delta rational residual`, exact per-fill fee once, margin release outside PNL, nonspendable rational claims and explicit deficit liability. Positive PNL does not silently repay deficits; growth with deficit remains blocked. Generic four-vector conservation cannot certify these economic invariants.

## Failure isolation, observability and acceptance

DB unavailable: deny new financial authority, retain previously committed obligations and report unresolved outcomes honestly. Crash before commit: no partial publication; crash after commit: resolve one original receipt. Projection mismatch: report and hold affected growth under O06; never rewrite history or infer flatness. A local hash chain proves consistency under its inputs, not freshness against a restored older database. Independent backup/custody and former-primary isolation remain O08/D12 prerequisites.

Correlate safe operation/attempt/effect IDs, generation/fence, result classification and metering without logging secrets, full credentials or foreign payloads. Metrics distinguish pending/UNKNOWN, verification exhaustion, physical allocation, outbox lag and reconciliation; metric counters grant no financial authority. Recovery and delivery require separate operational capacity so a failed attempt cannot consume reserved protection.

Historical allocation cause remains **UNRESOLVED: 99,528 > 16,384 bytes**. Later passes neither identify it nor certify a physical ceiling. The six previously acknowledged disk Event 7 records are retained historical limitations; this mission performs no disk-health inspection, repair or certification.

Acceptance is defined in matrix rows AC01–AC10, DB01–DB15, SEC01–SEC12 and OPS01–OPS06. All are **PLANNED / NOT RUN IN THIS MISSION**. No architecture acceptance, runtime guarantee or broader Phase 5 completion follows from design delivery.

## Documentation review and remediation — 2026-12-03

Mission: **STAGE 3B.2 DOCUMENTATION REVIEW & REMEDIATION**. This additive clarification preserves the preceding design and accepted contracts. It adds review requirements, not implemented capabilities or owner dispositions. The matrix addendum defines AC11–AC15, DB16–DB18, SEC13–SEC14 and OPS07–OPS09; all remain **PLANNED / NOT RUN IN THIS MISSION**.

### Cross Margin Safety Gate

Future Cross admission must stop new trade entries when a Cross position reaches the owner-defined threshold **N** under the approved comparison policy. The gate must participate in the coherent admission decision and final authority recheck so concurrent entries cannot use an outdated gate observation. Stop, replay, restart, policy edit or a new signal must not bypass an active cause. Existing valid reducing/protective obligations remain represented; this requirement grants no authority to release their resources or enable Cross execution.

N has no selected value or unit. O09-CM in the register must resolve its calculation basis (including numerator/denominator if a ratio, aggregation, source and freshness), equality behavior, affected scope and reopening conditions. “Reaches N” states the safety requirement but does not choose `>` versus `>=`, a pool/account/user-wide scope, automatic reopening or a hysteresis interval. Until these decisions are approved and demonstrated, Cross admission cannot claim this gate is satisfied. AC11–AC13 are independent acceptance requirements for this capability.

### S3 — Exact Resource Allocation

Future acceptance fixture: an initial **USD 1,000** order has **USD 400 filled** and **USD 600 remaining**. These monetary amounts identify the scenario; they are not quantities of Logical or ProtectedClose resources and do not define a proportional release formula. A partial fill, cancellation request/ACK, deadline or missing row alone does not prove that the USD 600 remainder is unused.

Release is permissible only for exact resources whose non-use is conclusively established by complete, owned, final evidence under the selected D02/O09 policy. Retain filled commitments, UNKNOWN orders or submission/cancellation outcomes, and all required protective resources, including shared backing counted once. Without final non-use proof, **do not release the USD 600 remainder**. If only a subset is proved unused, any later authorized release is limited to that exact subset in each original resource domain, preserving conservation, attribution and parent lifetime charges. This does not expand the accepted retention-only evaluator; positive release requires separate capability approval. AC14–AC15 cover the scenario.

### Trust, recovery and retry boundaries

The Application Service and shared DB identity remain trusted enforcement participants. User authentication and service authentication prove different principals; owner/session fields supplied by the service are not independent user authorization evidence. O10 must select the required independently verifiable permissions model and its threat boundary before stronger security claims; SEC13–SEC14 define future evidence.

Disaster recovery requires a freshness reference outside the restored database's rollback and control boundary, plus proof that the former writer cannot continue committing or dispatching stale intents. A locally restored hash/head/generation is insufficient. Independent reference, Custodian, isolation mechanism and final restore/resume policy remain O08/D12 decisions. Split brain or an unverifiable former writer blocks promotion and dependent new authority; OPS07–OPS09 elaborate the evidence.

O07/D06 retry values remain unapproved proposals; this addendum selects no attempt count, timeout or backoff. Historical allocation failure **99,528 > 16,384 bytes remains UNRESOLVED**. Stage 3B.1 acceptance is unchanged. **STOP pending owner review; no implementation.**
