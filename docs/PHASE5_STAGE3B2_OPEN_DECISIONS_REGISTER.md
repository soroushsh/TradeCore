## Master requirements configuration register — 2026-12-03 (current)

All rows below are **OPEN OWNER DECISION**. MR-OD IDs are reconciliation cross-references, not new D/O/S decisions or reopened approved directions. Canonical requirement classifications remain in [the master inventory](TRADECORE_MASTER_REQUIREMENTS.md). Values in future acceptance fixtures are synthetic, not selected product defaults.

| ID | Requirements | Owner selection still required / existing gate |
|---|---|---|
| MR-OD-01 | TC-MR-B02/B06,C02,D01,E05 | Allowlist/denylist precedence and empty/conflicting-list behavior, external/internal conflict handling, policy inheritance and direction/source/channel/strategy/market scope precedence; O09/O10 |
| MR-OD-02 | TC-MR-E01–E08 | All quota values, event definitions and counting point; distinction/possible approved overlap of new-trade versus opened-trade limits; parent/stage/fill grouping; pending/UNKNOWN admission slots, partial versus fully closed; time/calendar/reset/edit and concurrent scope rules. Daily closed-trade limit cannot block valid reducing/protective exits; decide compliant admission/reporting behavior before implementation; D09–D11/O09 |
| MR-OD-03 | TC-MR-F01–F09,G04 | Six period gate values, basis, realized/unrealized/residual/net/gross/drawdown/cost treatment, percent base, currency/FX, scope, timezone/week start/day/month/year boundaries, equality, late facts, reset/latch/reopen and configuration transition. Net realized economics remains a proposal; D10/D11/O09 |
| MR-OD-04 | TC-MR-H04–H05 | Automatic entry fallback provenance/source and percentage SL/TP anchors/values; missing/invalid/ambiguous handling, precedence/revision and multi-stage/multi-TP ratio basis/exit weights/cost horizon. No mandatory manual prices or below-minimum override; PR-01/11,D01/D09/O09 |
| MR-OD-05 | TC-MR-H07–H08 | Cross N value/unit/basis/input/freshness/aggregation/equality/scope/reopen, collateral/maintenance/liquidation/conversion/offset/deficit model; independent Isolated resources; O09-CM/D07 unchanged |
| MR-OD-06 | TC-MR-I03 | Stage trigger/order/gaps, rounding/exact remainder, custom/N curves, stop-change/fill attribution, reallocation and gains/loss treatment. Approved 30/70,20/30/50, monetary-risk/one-parent/no-recycling remain; D09/O09 |
| MR-OD-07 | TC-MR-J01 | TP count/levels and close percentages, allocation total/residual/minimum-exit policy, gaps/partial/duplicate/SL/manual races, native capabilities and protection continuity; D02/D03/O09 |
| MR-OD-08 | TC-MR-J02 | Breakeven target/condition, effective entry/actual-average/cost anchor, rounding and safe replacement; no chosen TP trigger; D03/D05/O09 |
| MR-OD-09 | TC-MR-J03–J04,C02–C03 | Trailing/momentum/indicator/strategy algorithms and parameters, data warm-up/freshness, backtest assumptions, stale/disconnect/gap/recovery behavior. Optional capabilities are confirmed, algorithms not approved; PR-03/05,O09 |
| MR-OD-10 | TC-MR-G04,L02–L03,L06,H09 | Detailed Stop/Play permissions/scope/cause hierarchy/queue and in-flight rules, expiry equality/clock/race/deadline precedence, D02 fee-buffer/residual/final-non-use proof/S3 authority and emergency policy. No automatic flattening/release; D01–D06,D11/O06/O09 |
| MR-OD-11 | TC-MR-K05,M05,Q06–Q09 | First exchange and official mappings/real source semantics; production freshness/limits and sequence resets; independently verifiable user/service authority, schema/locks/codec/grants, persistent retries, independent recovery reference/Custodian/tail/isolation/RPO/RTO and physical capacity; O06–O10,D06/D12,S01–S04 unchanged |
| MR-OD-12 | TC-MR-O01–O06 | Source rights/evidence/revocation governance, discovery/subscription/comparison semantics and analytics metrics/cohorts/weights/sample/windows/risk adjustment; no candidate integration or ranking selected; PR-12–PR-15 |

Approved settings remain Follow Signal, missing-mode Isolated, unsupported-mode reject/notify, existing independent risk/leverage source policy, increasing monetary-risk 30/70 and 20/30/50, one parent/no recycling, 30-minute validated-receipt/no-extension expiry, inclusive minimum Reward:Risk with no below-minimum override, ONE-WAY V1, and retain/cancel-confirmed-remainder/Stop protection directions. These do not resolve any row above. Detailed historical retry and recovery numbers remain unapproved. No numeric quota, TP, trailing or Cross default is added. No acceptance or implementation is authorized. STOP.

---

## Read-only account foundation Mission 01 — 2026-12-03 (current)

Owner-authorized Implementation Mission 01 is **IMPLEMENTED AND VALIDATED — PENDING INDEPENDENT REVIEW** for the bounded read-only account foundation only. This supersedes historical implementation-stop labels only within this explicitly authorized slice. No concrete exchange is selected; no live calls, credentials, runtime adapter registration, financial posting, resource release, migration or execution is included. Stage 3B.1 contracts are unchanged; Phase 5 and broader Stage 3B.2 remain incomplete. O06–O10, detailed D06/D12, final Cross N and S01–S04 remain open. Historical allocation cause 99,528 > 16,384 bytes remains UNRESOLVED. Author verification is not independent acceptance.

Final Debug and Release solution builds each passed with 0 warnings / 0 errors. Each configuration passed 87 focused cases and all 1825 unit cases, 0 failed / 0 skipped; the focused set is included in the unit total. IntegrationTests were built but not executed. Exact commands, parameterized identities, raw TRX/logs, limits and the 20-path mission inventory are recorded in the linked implementation report and bin/ReadOnlyAccountFoundation01-20261203/. No historical planned acceptance row is converted to PASS by these results.

Bounded decisions recorded for this implementation: reuse Exchange.Abstractions and its existing identity/enums; preserve IExchangeAdapter; add an explicit Application reference to the IO-free contracts; use one coherent snapshot read rather than independently timed getters; keep the deterministic provider in tests; retain every internal commitment and publish no financial authority. These implementation choices approve no O/D/S policy. Remaining owner decisions include first exchange, supported account/product/collateral modes, real available-balance semantics/mappings, production freshness/record limits, sequence-reset handling and future credential/transport/persistence activation. Test-only 30-second age, 2-second skew and 128-record policy are not D06 defaults. Cross N/equality/scope/reopen, S3 final non-use/release, O10 trust and O08/D12 recovery remain open.

[Implementation report, evidence and exact mission inventory](READ_ONLY_ACCOUNT_FOUNDATION_01.md).

**STOP — pending independent review.**

---

# Stage 3B.2 Open Decisions Register

Mission: `TC-PHASE5-3B2-ARCHITECTURE-DATABASE-SECURITY-DESIGN-01`  
Revision: design-01, 2026-12-03, Asia/Dubai  
**STAGE 3B.2 DESIGN COMPLETE — PENDING OWNER APPROVAL.**

## Authority and disposition rules

Every row here is **OPEN / UNAPPROVED**. Recommendations are review proposals, never accepted defaults. No owner disposition is entered by this mission. Preserve approved portions of D01–D12, O01–O05's exact offline TEST-ONLY retention-only scope, and the accepted R1 closure. [Original pending register](PHASE5_STAGE3B_PENDING_DECISIONS.md) and [decision package](PHASE5_STAGE3B_DECISION_PACKAGE.md) remain unchanged. S01–S04 are package-local security review items, not new D/O approvals.

The owner must record selected option, scope/environment, explicit exclusions, accountable authority, conditions/evidence, date and source of approval. Rejection or deferral also needs scope and blocked capabilities. An independent architecture/security review supports a disposition but cannot substitute for owner approval or separate implementation/database authorization. No response, design delivery, synchronization or historical proposed number counts as approval.

Designs: [Architecture](PHASE5_STAGE3B2_ARCHITECTURE_DESIGN.md), [Database](PHASE5_STAGE3B2_DATABASE_DESIGN.md), [Security](PHASE5_STAGE3B2_SECURITY_DESIGN.md). [Matrix](PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md) identifies future evidence; [handoff](PHASE5_STAGE3B2_IMPLEMENTATION_HANDOFF.md) gives dependencies.

## Owner gates

| Gate | Decision needed / feasible choices | Recommendation for review and limitation | Blocked evidence/capabilities |
|---|---|---|---|
| O06 | Contradictory post-commit evidence: affected scope, reconciliation actor, escalation and resume criteria; local versus broader hold | Preserve committed history and all protection; hold affected new authority, retain contradictory observations, reconcile under explicit authority. Do not silently rewrite history or invent compensation | DB09, OPS01; contradiction/resume workflow |
| O07 / D06 detail | Exact attempts/timeouts/backoff, persistent charges, UNKNOWN resolution, exhaustion/outage and incident owner; bounded automated retries versus operator handling | Whole-transaction retry only after known rollback, original identity/deadline, no renewal; UNKNOWN resolves before mutation. Numerical proposal below remains unapproved | DB10, OPS03; durable retry controller and fault acceptance |
| O08 / D12 detail | DB crash trust versus async independent custody versus pre-ack independent attestation; destination/custodian/retention/freshness, tail loss and RPO/RTO; isolation/promotion/resume authority | Independently retained base backup/WAL and committed head/manifests, isolated restore hold, verified former-primary isolation. If zero acknowledged loss is required, design stronger pre-ack attestation and accept availability cost | DB11–DB12, OPS02; durable restore acceptance/deployment |
| O09 | Remaining Cross/Hedge/stage/period/Stop and supported/emergency economics from D01–D05,D07–D11 | Keep approved defaults; restrict future first harness to owned synthetic reservation facts, no implied Cross settlement, Hedge activation, protection release or new economics | AC02–AC05, AC08–AC09; actual financial admission/execution |
| O10 | Approve exact package revision and restricted scope; one transaction/lock/codec/schema/security/principal-trust design, including 32 original + 10 extension tables | Candidate caller SERIALIZABLE + ordered locks + CAS; operation-specific controlled routines with complete write-set validation; trusted-service boundary and separate admin/recovery identities. Accept, revise or defer explicitly | AC01, DB01–DB15, SEC02/SEC05/SEC07/SEC08/SEC12, OPS05; implementation and persistence |

Detailed D06 and D12 remain unapproved even though their high-level directions are accepted. O09 does not reopen approved Follow Signal, missing-mode Isolated, unsupported-mode reject/notify, existing leverage policy, ONE-WAY V1, one parent budget, 30/70 and 20/30/50 increasing monetary-risk defaults (decreasing/equal/custom supported), or 30-minute validated-receipt expiry without automatic extension. Detailed equality/clock/mandatory-deadline precedence, unused entitlement/fees/finality, physical pool certification, emergency envelope, Cross collateral/maintenance, stage reallocation, periodic economics/calendar and Stop/Play cause hierarchy remain unresolved where not separately accepted. Optional momentum/break-even/trailing have no approved algorithms/parameters.

## Preserved numerical proposals — none approved

| Item | Historical proposal only | Conditions and missing proof |
|---|---|---|
| Financial attempts | 3 total including initial | Durably charge before finance; crash/uncertainty cannot reset; designate escalation owner |
| Overall / per attempt | 5 seconds overall; 1.5 seconds per attempt | Overall includes queue/locks/evaluation/resolution/backoff; per attempt bounded by remainder |
| Lock / statement timeout | 250 ms / 1 second | Bounded by remaining attempt; timeout classification must establish rollback |
| Backoff | Full jitter [0, min(200 ms, 50 ms × 2^(retry ordinal−1))] | Release transaction/locks first; no changed business versions under same identity |
| Restart renewal | None | Missing receipt is not abort proof while original writer can commit |
| Paper recovery objectives | RPO <=60 seconds; verified RTO <=60 minutes | Unapproved and unproven; demonstrate usable archive chain and full reconciliation, not merely export cadence |

## Security decisions

| ID / gate | Selection required | Proposed position and residual risk | Dependent rows |
|---|---|---|---|
| S01 / O10 | Authorization/revocation/expiry linearization; queued and machine grants, interactive logout versus protection, privileged resolution of revoked operations | Shared rank-1 authorization while finance runs; revocation exclusive, later transactions reject; current view permission before replay. Independent narrow protection grant. A prior authorized commit is not undone by later expiry | SEC01, SEC03–SEC04, SEC12; DB42 authority carrier |
| S02 / O10 | Local issuance versus production federation; MFA/step-up, signing/session-family policy; production secret store, AEAD primitive/provider/key custody/rotation/compromise and backup decryptability | Preserve existing auth as baseline; .NET User Secrets locally; reviewed platform encryption, bound owner/venue metadata, keys outside DB. No provider/algorithm installed or approved | SEC01, SEC04, SEC06, SEC10 |
| S03 / O07/O10 | Calibrated ingress/rate/query/audit/operational quotas and outage behavior; reserved protection/recovery capacity | Preallocation bounds and separated resources; new authority fails safely; denial auditing bounded. TEST-ONLY O05 is no production capacity proof | AC06, SEC09, SEC11, OPS04 |
| S04 / O08/D12/O10 | External audit/backup witness custody, tamper resistance, privacy/retention, outage escalation and access | Immutable in-DB success audit plus independently controlled retention; local hash cannot prove freshness or owner-resistant history. Custodian/destination/duration remain unselected | SEC11, DB12, OPS02 |

## Cross-cutting review blockers and unresolved assumptions

1. **Lock ordering:** candidate ranks are recovery/authorization/system/user/shared/frame authorities → accounts/current writer heads → local pools → parent → position/leg → reservation/epoch/dependency → stage/order → protection → other declared projections. Sort category/key inside rank. Earlier rank/key discovery aborts and rediscovers; absent children use existing owner authority. All writers, revocation/configuration/recovery, FK/unique/deferred validation and delivery paths need review. The previous frame/account/policy/order/position inversion is reconciled as a recommendation, not an accepted deployed rule.
2. **Recovery freshness:** restored 900 versus independent expected 950 proves missing history; witness 940 cannot prove 941–950 never existed. Async evidence has unverified tail risk; new UUID/generation alone cannot fence a live former primary. Independent custodian, old-writer isolation and stronger pre-ack protocol (if required) remain unresolved. No backup/physical storage assurance was verified here.
3. **Historical allocation:** original Debug **99,528 > 16,384 bytes** remains **UNRESOLVED**. Later passes do not identify cause or certify deterministic physical capacity. R1 remains closed independently; do not relax tests/thresholds or recast the allocation issue as fixed.
4. **Trusted service:** shared DB login/session owner fields do not authenticate an HTTP user. If compromised-runtime resistance is required, select independently verifiable delegated capabilities or stronger identity isolation before implementation. RLS alone is insufficient.
5. **Representation and schema:** the candidate extends original tables 01–32 with 33–42 and future Stage 4 seams. Exact outer-envelope constants/golden vectors, routine SQL, actual installed schema/ACLs and writer capacity remain future review work. No schema or security deployment approval is inferred.
6. **Missing original cost basis:** a rounded legacy average cannot reconstruct exact fills. Quarantine/reconciliation decisions precede migration/cutover. Frozen L fields remain history only.
7. **Operational limitations:** six historically acknowledged Disk Event 7 records 179843–179848 remain historical, without new health inspection or repair claim. Deferred browser verification, unsafe-runtime credential finding, physical calibration, real provider writer/security/concurrency/recovery evidence and external venue semantics remain gates.

No open row is silently closed by completing the package. **STOP. Do not start implementation.**

## Documentation review decision supplement — 2026-12-03

All rows below remain **OPEN / UNAPPROVED**. They refine existing gates and do not reopen accepted contracts or create owner dispositions. References to S3 here mean **S3 — Exact Resource Allocation**, distinct from security item **S03** above.

| Existing gate / supplement | Explicit owner selection still required | Acceptance / blocked claim |
|---|---|---|
| O09-CM / Cross Margin Safety Gate | Define N's value, unit, calculation basis, aggregation, trusted inputs and freshness; select equality (`>` or `>=`) and boundary behavior; choose affected position/pool/account/user or other scope; define reopen authority, fresh checks, other active causes, automatic/manual behavior and any hysteresis | AC11–AC13. No value is proposed. Requirement to stop new entries upon reaching the approved threshold is recorded; Cross execution and a working gate are not accepted |
| D02/O09 / S3 exact unused allocation | Select authoritative final non-use evidence, coverage and finality, late-fill handling, exact per-domain attribution, shared protective dependencies and release authority | AC14–AC15. USD 1,000 initial / 400 filled / 600 remaining is an acceptance fixture; USD 600 is not automatically releasable. Filled/UNKNOWN/protective resources remain retained |
| **O10 / independently verifiable permissions** | Explicitly choose whether a trusted Application Service/shared DB login is the accepted boundary, or require permissions independently verifiable beyond its assertions. For the latter, select independent issuer/verifier or stronger identity isolation, binding to user/service/action/owned scope/original operation, validity/revocation/replay rules, key custody and verifier failure behavior. Record resistance required against compromised service and DB owner separately | SEC13–SEC14. No capability format, issuer, algorithm or isolation deployment is selected. DB owner control cannot be dismissed by an in-DB validator. Shared login/session fields/RLS alone do not authenticate the HTTP user |
| O08/D12 / independent freshness reference and Custodian | Select an independently controlled expected-head/acknowledgement reference, lineage and coverage, custody outside the restored DB rollback/control boundary, authenticity, retention, update/ack ordering, availability and tail-loss treatment. Name Custodian and approval authority | OPS07, OPS09; DB12. Local manifests/hashes/generations cannot prove restored freshness; asynchronous witness cannot exclude an unseen acknowledged tail |
| O08/D12 / split brain and final recovery policy | Select independently effective former-primary/writer isolation, including stale outbox dispatch; verification authority/evidence, generation promotion, reconciliation, loss acceptance and resume policy; define behavior if isolation or reference is unavailable | OPS08–OPS09. Old writer merely reporting offline, lease expiry or a new local generation is insufficient proof. Unknown isolation blocks promotion/new authority |
| O10 / executable database specification | Approve complete per-column, constraint, relationship, routine and deterministic encoding specifications and golden-vector review deliverables listed in Database Design; then separately authorize any implementation or migration | DB16–DB18. Current dictionaries are design inputs, not executable completeness or installed enforcement evidence |
| O07 / D06 / retry policy reaffirmation | Owner must still select attempts, deadlines, timeouts, backoff, persistent charging, UNKNOWN/exhaustion escalation and evidence for the selected environment | DB10, OPS03. Every number in the historical proposal table remains unapproved; this review approves none |

O06–O10, detailed D06/D12 and S01–S04 remain open with their preceding scope. No numeric Cross threshold, final recovery policy or Custodian is inferred. Historical allocation cause **99,528 > 16,384 bytes remains UNRESOLVED**; accepted Stage 3B.1 retention-only/R1 status is unchanged. **STOP pending owner review.**
