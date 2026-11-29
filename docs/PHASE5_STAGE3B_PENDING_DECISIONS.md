# Stage 3B pending owner decisions — 2026-11-29

**PROPOSED — PENDING OWNER APPROVAL.** This register preserves unresolved portions of D01–D12. It does not reopen approved portions or select a new policy. Sources: [complete design-preparation report](PHASE5_STAGE3B_DESIGN_PREPARATION.md), especially sections 1–10; [approved portions](PHASE5_STAGE3B_DECISION_PACKAGE.md), first dated approval; [remaining-work assessment](PHASE5_REMAINING_WORK_ASSESSMENT.md). Blank disposition means unresolved. No approval is inferred from documentation synchronization.

Approved defaults remain: Follow Signal; missing mode Isolated; unsupported mode reject/notify; existing user/channel leverage policy; increasing monetary-risk allocation, two stages **30/70**, three stages **20/30/50**, with decreasing/equal/custom supported; one parent budget; **30 minutes from validated signal receipt**, no automatic extension; cancel confirmed unfilled remainder while preserving filled exposure/protection. Optional momentum, break-even and trailing capabilities have no approved algorithms/parameters.

| ID | Already approved direction | Unresolved owner selection / proposed detail | Dependent work |
|---|---|---|---|
| D01 | Configurable expiry; 30-minute validated-receipt default; no automatic extension | Equality boundary, earliest mandatory deadline, parent/stage precedence, clock anomalies and explicit revisions. Proposal: expire local eligibility at now >= deadline; preserve original origin. | 3B.1 deadline facts and A01–A03; later scheduler |
| D02 | Cancel confirmed unfilled remainder; retain fills, fees, history and protection | Exact unused entitlement, fee/buffer attribution, external cancellation proof. Proposal: release proven unused amounts only; UNKNOWN remains reserved. | 3B.1 cancel/fill adapter, A03–A05 |
| D03 | Retain dependent protected resources; atomic proven successor | Pool ceilings, physical provision, operational overhead, certification and dependency proof. Proposal: retain original domain and reject replacement initially. | Protected release, successor scope, A07–A08 |
| D04 | Exact observations/certified domains; no clamps or invented settlement | Supported market/fee domain values and out-of-domain path. Proposal: explicitly bounded certified paper domain. | Actual financial admission and general exit claims |
| D05 | Separately certified/authorized reducing emergency workflow; deficit policy retained | Triggers, operator responsibility, procedures, emergency certification and unavailable-protection response | Emergency execution; cannot follow from synthetic harness |
| D06 | Bounded classified whole-transaction retry; original identity; UNKNOWN resolution | Numerical budgets, persistent charging, escalation owner, deadlines and outage policy. Detailed unapproved values below. | Retry controller and 3B.3–3B.4 fault evidence |
| D07 | Venue-aware isolated/cross; owned groups, no double pledge | Collateral eligibility, valuation, maintenance, liquidation, deficit, offsets and pooled settlement. Proposal: first persistent harness one owned account/venue/domain with trusted facts. | Cross financial model remains deferred |
| D08 | ONE-WAY V1; explicit future mode/leg boundary | Future Hedge leg economics, gross risk, offsets, venue mapping and mode conversion; initial unsupported Hedge rejection retained | No Hedge execution or active mode switch authorized |
| D09 | One parent budget over filled/pending/UNKNOWN; approved stage defaults | Triggers, exact fill/risk attribution, reallocation, stop revision, rounding, realized-loss/profit treatment; no automatic recycling | Staged financial integration; A04/A17–A18 |
| D10 | Six period gates; default block growth/cancel unfilled/retain protection; optional closing requires explicit authority | Net realized economics including fees/funding/swap remains proposed; alternatives, currency, calendar/timezone, percent base, residual/late facts, latching/reset/resume unresolved | Financial gate integration |
| D11 | Stop blocks growth, preserves valid reduction/protection; Play rechecks | Scope/permission hierarchy, queue/in-flight behavior, confirmation/audit and close authority. Proposal: remove only authorized stop causes; all other gates remain | Stop/Play and concurrent financial admission |
| D12 | Committed authority, immutable history, receipt-first replay, stale-writer fencing, controlled recovery | Threat model, independent destination/custody/retention, tail risk, witness/attestation, restore promotion/resumption and objectives below | Durable recovery, deployment, 3B.4–3B.5 |

## D06: preserved proposed classifications and numerical budgets

**PROPOSED — PENDING OWNER APPROVAL.** Preserve the full state machine and qualifications in design-preparation section 2: NotStarted → Attempting → Committed / KnownAborted / UNKNOWN.

- 40001 serialization and 40P01 deadlock: whole-transaction retry after rollback.
- Lock timeout: retry only when definitively aborted and classified contention.
- Connection failure before any effects: retry only when absence of effects is established.
- Commit connection loss/timeout/ambiguous cancellation: UNKNOWN; authoritative original-operation resolution before mutation.
- Receipt/fill uniqueness: abort and resolve the exact identity; matching replay or changed-payload conflict, not blanket retry.
- Stale business version/head: receipt first, then conflict; original expected versions cannot silently change.
- Ownership/auth/input/unsupported-domain/insufficient-capacity/precision/canonical failure: no automatic retry.
- Corrupt history/incompatible profile/stale generation or fence/conservation failure: fail closed/escalate.
- Unknown external submit/cancel: verified adapter reconciliation; never blind resubmission.

| Setting | Unapproved proposed budget |
|---|---|
| Financial attempts | **3 total**, including initial |
| Overall elapsed | **5 seconds**, including queueing, locks, evaluation, resolution, backoff |
| Per attempt | **1.5 seconds**, further bounded by remaining overall time |
| Lock timeout | **250 ms** |
| Statement timeout | **1 second**, bounded by attempt remainder |
| Backoff | Full jitter [0, min(200 ms, 50 ms × 2^(retry ordinal−1))] |
| Restart budget renewal | **None** |

Persist original identity/deadline and charged attempts before financial attempts through separately bounded operational facts. Those facts cannot authorize finance. Fresh caller transaction/snapshot, receipt-first resolution, complete revalidation, entire rollback and locks released before backoff are required by the proposal. Missing receipt alone does not prove abort while original writer/outcome/authority is uncertain. Exhausted growth blocks; protected obligations remain and resolution escalates. Values require approval and calibration; they are not achieved runtime guarantees.

## D12: preserved recovery architecture and objectives

**PROPOSED — PENDING OWNER APPROVAL.** Design-preparation section 3 preserves all alternatives and tradeoffs.

Recommended first restricted architecture: committed PostgreSQL receipts/events/heads and immutable original profiles; independently retained base backup/continuous WAL and committed evidence exports; complete bounded checkpoints/replay; scoped head vectors and operation membership; separate independent custody; current generation and writer fencing; controlled disaster-restore hold and promotion.

A restored database cannot independently establish freshness of itself. An asynchronous export can omit a committed tail. Strong zero acknowledged-loss claims require separately designed independent attestation before acknowledgement and its availability tradeoff. A new UUID/local counter cannot fence a still-live former primary: isolate former deployment and writers before promotion.

Proposed paper objectives: **RPO <=60 seconds**, **verified recovery/reconciliation RTO <=60 minutes**. Halt growth when independent evidence exceeds the approved freshness window. These are unapproved targets requiring demonstrated archive coverage and restore drills; an export cadence alone proves neither. Choose independent destination/custodian/retention, acceptable tail risk, outage behavior and resumption authority.

Restore sequence proposed: fence/isolate → approved backup/WAL lineage → independent expected heads/custody/freshness → verify history/profiles/receipts/seals/checkpoints → rebuild/reconcile all obligations → resolve original identities → authorized new generation/resumption. Unverified recovery cannot mint grants, reset budgets, fabricate receipts or declare flatness.

## Preserved design packages and approval dependencies

All newly proposed details are **PROPOSED — PENDING OWNER APPROVAL**:

| Package | Complete preserved content |
|---|---|
| Exact persistent schema | Design-preparation §4: full 32-table proposal, owned PK/FK/uniqueness, units, nullability, mutation/index/recovery rules, bounded integer/ratio validation, complete effects/seals and separate writer adapter |
| Legacy compatibility | §5: complete **46 columns = 19 D + 10 E28 + 13 B + 2 R + 2 frozen L**, all 11 RiskProfiles fields, additive versioned conversion and provenance, no invented historical cost basis |
| Transaction/locks | §6: caller SERIALIZABLE, ordered authority locks and version/head/generation/fence; ranks recovery/system/user/shared/frame → accounts/writers → local pools → parents → positions/legs → reservations/epochs → stages/orders → protection → other projections; historical inversion explicitly unresolved until approved |
| Security/roles | §7: owner NOLOGIN, separate migrator/runtime/test/admin/audit/recovery roles, authenticated principal binding, no arbitrary history/projection writes, no withdrawal capability |
| Acceptance scenarios | §8: **A01–A22**, complete planned cases and evidence stage; none executed by this task |
| 3B.1 conformance | §1: deadline, cancellation proof, actual-fill bridge, protected dependencies, failed successor, profile provenance, replay/recovery, aggregate/resource and whole-caller gaps; deliberate unsupported features remain explicit |
| Dependency order | §10: independent F1/F2 review → applicable decisions/scope → 3B.1 conformance/review → schema/security review → separate identity/deployment/backup/workload approval → persistent harness → recovery/fault review → separate financial integration → integrated paper |

Disposition must record ID, approved/conditional/deferred/rejected, precise policy revision/scope/values, restrictions, acceptance obligations and owner authority. No such new disposition is recorded here. Runtime/test credentials, permissions, migrations, database operations, later implementation and trading each retain their separate gates.

Next recommended separately authorized action: **fresh nonauthor F1/F2 review**. No current implementation authorization follows from this document.

