# Stage 3B.2 architecture, database and security design handoff

Date: 2026-12-03, Asia/Dubai. Prepared under the owner directive to close `TC-PHASE5-3B1-WORK-BUDGET-INDEPENDENT-REVIEW-01` and prepare the next design handoff.

**ACCEPTED — STAGE 3B.1 PROTECTED DEPENDENCY CLOSED.** This closes the existing offline O01–O05 TEST-ONLY retention-only dependency slice and its R1 Work Budget remediation. It does not declare every future conformance capability implemented or Phase 5 complete. **Stage 3B.2 implementation has not started and requires separate authorization.** The material below is a design handoff, with proposed details awaiting review and precise owner disposition.

## Accepted baseline and retained limitations

The [independent review](PHASE5_STAGE3B1_WORK_BUDGET_INDEPENDENT_REVIEW.md) supplies contributor eligibility, source/caller inspection, fresh Debug/Release results, scenario mappings and provenance. The closure chat preserves that independent assessment rather than claiming a new implementation-author self-review. Evaluator SHA-256: `D29194611787ECDC27977EB6F19EE6C27680B1BA00F85B090F128A58120303E1`. The complete 177-file source manifest and retained executable provenance remain authoritative.

Retained review results per configuration: 73 focused / 1,738 complete / 124 O05 checks. The 115,095-unit bypass is blocked; exactly 100,000 commits; 100,001 safely rejects at 100,000 recorded units with backing and marker unchanged. All 1,731 previous identities, 47 selected scenario mappings / 66 original runtime cases and all 90 historical rows remain. The 43 unselected scenarios are not claimed executed. Closure rechecks retained evidence and fingerprints; it performs no new build or test run.

The six acknowledged disk Event 7 records 179843–179848 are non-blocking for this mission by explicit owner override. No disk-health, event-log, mapping, repair, scan or cleanup action is part of closure; no physical-health or repair conclusion follows. Historical allocation cause remains **UNRESOLVED**: 99,528 > 16,384 bytes in the original Debug run. Later passing results establish neither its cause nor a deterministic physical ceiling. These limitations remain visible for future review and do not reopen R1.

The accepted evaluator grants only Retain, Hold, Reject or Original Replay. Valid incomplete facts may Hold; malformed envelopes reject. It authorizes zero protected consumption/release and generates no ConfirmedFlat. Grow/ReplaceEpoch remain unsupported. Inclusive test maxima remain 32 items, 64 edges, 128 combined records, 65,536 evidence bytes, 256 identifier bytes and 100,000 work units. These are logical per-operation test limits, not production defaults or physical capacity certification.

## Design inputs and authority

Use the [resource contract](PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_RESOURCE_CONTRACT.md), [implementation report](PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_RETENTION_IMPLEMENTATION.md), [remediation report](PHASE5_STAGE3B1_WORK_BUDGET_BYPASS_REMEDIATION.md), [architecture proposal](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md), [complete archived design preparation](PHASE5_STAGE3B_DESIGN_PREPARATION.md), [decision package](PHASE5_STAGE3B_DECISION_PACKAGE.md) and [pending register](PHASE5_STAGE3B_PENDING_DECISIONS.md). Preserve prior acceptance and exact arithmetic/provider boundaries. Historical pending labels in archived reports describe their dated checkpoints; they do not supersede this scoped closure.

The archived design preparation already contains a 32-table candidate, the 46-column compatibility inventory, security roles, transaction protocol and A01–A22 future acceptance specifications. Carry those forward into one reviewable package; avoid a competing schema or renaming accepted test identities. O10 is pending: this handoff selects no final transaction, lock, schema or privilege policy.

## Architecture package to review

Preserve pure evaluation, caller-owned transaction and independent messaging/signal parsing boundaries. A future writer adapter must use the caller's connection/transaction, resolve and stage only, and never independently commit. Keep `ExactFinancialDbContext` write refusal intact until a separately reviewed writer design exists. Authentication, market/fee facts and durable history are outside the current synthetic fixture's trust proof.

The candidate flow is authenticated owned command -> bounded canonical identity -> complete authority discovery -> caller transaction and ordered locks -> original receipt lookup -> state/fence/head revalidation -> exact transition -> all effects, receipt, seal and outbox staged together -> one commit -> acknowledgement or UNKNOWN resolution. Replay must return the original result without new grants, effects or outbox intent. No external venue call belongs inside the local transaction.

Reconcile the archived lock-order conflict before implementation. The later candidate ranks recovery/system/user/shared authorities, accounts/writers, pools, parents, positions/legs, reservations/epochs, stages/orders and protection/projections. Discovery of an earlier rank/key requires abort and rediscovery. Review every financial, administrative, recovery and delivery path for consistent ordering, including absent-row authority, FKs, uniqueness and triggers. Caller SERIALIZABLE plus locks, CAS, heads, generation and fencing is a proposal, not a deployed protocol.

The persistence bridge must retain per-counter capture and private-plan floors, preparation -> stage -> commit continuation, namespace uniqueness and rollback. Budget charges cannot disappear when a participant retries or reconstructs a plan. The accepted in-memory atomicity evidence is not database concurrency or crash-recovery evidence. Durable retry charging and UNKNOWN resolution require the still-pending D06/O07 choices.

## Database design deliverables

For every candidate table, specify owned composite PK/FK/unique constraints; units and canonical grammar; nullability and variant completeness; immutable versus versioned state; actor authority; permitted mutation routine; indexes and bounded queries; replay/recovery use; receipt/effect/seal correspondence. The existing candidate includes these groups:

| Group | Required design coverage |
|---|---|
| Ownership, units and profiles | Owned venue bindings; immutable unit definitions, accounting domains/dimensions and complete original profile bytes; explicit mapping of textual and UUID profile identity |
| Reservations and dependencies | Owned pools/parents, reservation epochs, exact four-dimensional balances/events, original membership/finality/version binding and dependency evidence/history; pending and UNKNOWN obligations retained |
| Commit authority | Original canonical operation identity, immutable receipts, complete typed effects and seals; no partial success, invented financial event or independent participant commit |
| Recovery | Writer grants/current heads, restore generations/current authority, complete checkpoints, manifest members and independent expected-head references |
| Operational records | Immutable financial outbox plus separate delivery state; operation controls/attempt facts grant no financial authority and cannot renew budget after restart |

Use the existing complete 32-table proposal for individual table definitions. Cross-row conservation and complete write-set membership need controlled enforcement beyond individual row predicates. Ownership must hold through all joins, lookups, alternate keys, FKs, replay and application checks. Global UUID uniqueness alone does not establish ownership.

Preserve the audited compatibility inventory: **46 columns = 19 D + 10 E28 + 13 B + 2 R + 2 frozen L**, including all 11 RiskProfiles fields and the RiskPercent four-place policy. The candidate exact model uses bounded integral components, declared quantum/unit versions and normalized rational pairs; retain decimal settings semantics with explicit database precision. No global numeric(28,10) policy, downcast or new arithmetic formula is introduced by this handoff. Preserve original nominal values and conversion provenance. A rounded historical average cannot supply missing exact cost basis. Freeze the two legacy L fields against new financial use. Additive conversion, reconciliation, authority cutover and rollback require a reviewed plan; no SQL, migration or conversion is executed here.

Review representation limits, negative/zero policies, fractional integral components, nonfinite values, ratio normalization, bit/byte/count/work ceilings and SQL/index/replay costs. Accepted provider limits and offline O05 maxima do not certify a future writer or production workload.

## Security design deliverables

| Boundary | Required review artifact and future evidence |
|---|---|
| Application identity | Server-derived authenticated owner and authorized action; cross-user/account/venue denial for every query and mutation, including replay; safe principal binding under an explicit trusted-service threat model |
| Runtime | Least-privilege non-superuser identity, no owner/migrator/admin inheritance or arbitrary history/projection writes; startup refusal of unsafe effective roles and memberships |
| Deployment | Separate controlled NOLOGIN owners and non-superuser migrator; exact object ownership, routine/search-path and grant matrix; existing permission freeze preserved |
| Tests | Dedicated target and least-privilege runner, no default/development fallback or privileged setup disguised as runtime; independent connections for later concurrency evidence |
| Administration | Explicit authenticated funding/deficit-settlement amount, reason, audit and idempotency; no caller-selected actor or withdrawal capability |
| Audit/recovery | Read-only bounded reconciliation separated from privileged generation promotion; independently approved custody/high-water and former-writer fencing |
| Secrets | Separate runtime/migrator/test credentials through .NET User Secrets locally; no secrets in source, evidence, logs or this package |

The documented historical unsafe runtime-credential concern is carried forward; current credentials were not inspected by this closure. Neither a shared database login nor caller-set owner/session fields proves the HTTP principal. Real permission evidence must later exercise effective membership, direct and indirect writes, cross-owner key substitution, routine execution, history immutability and audit actor spoofing. No roles, grants, credentials or database connections are changed here.

## Pending decisions and next authorization

| Gate | Owner disposition still needed |
|---|---|
| O06 | Contradictory post-commit evidence: affected scope, actor, reconciliation and resumption; preserve committed history/protection |
| O07 / D06 | Exact attempt/time/backoff budgets, persistent charges, UNKNOWN resolution, exhaustion/escalation; archived proposed numbers are not defaults |
| O08 / D12 | Restore threat model, independent custody/high-water/retention, tail risk, old-writer isolation, promotion/resumption and RPO/RTO |
| O09 | Unspecified Cross/Hedge/stage/period/Stop policies; approved high-level defaults remain intact and unsupported economics remain deferred |
| O10 / Stage 3B.2 | One architecture/schema/security package, explicit lock/receipt/outbox protocol, identities and privilege design; approval must identify scope and deferred capabilities |

Recommended next separately authorized assignment: review and finalize the Stage 3B.2 architecture/database/security package from these inputs, with an explicit disposition ledger and traceability to the accepted offline slice. Only a later explicit implementation authorization may start code, mappings, migrations, routines or database deployment. Permission provisioning and database-dependent validation retain their own gates. Design discussion does not approve D06/D12 or O06–O10 by implication.

## Future acceptance and stop boundary

Carry forward A01–A22 and the 90 historical PDR rows. Mark delivered pure behavior separately from future durable/security/financial evidence without changing their identities. The later test plan must cover cross-owner denial; original receipt replay and changed-payload conflict; exact mapping boundaries; all-or-nothing receipt/effects/seal/outbox; stale version/head/generation/fence; contention and lost acknowledgement; UNKNOWN outcomes; retained protected obligations; crash/restore freshness; and rollback under participant failure. Database and security cases in this handoff are planned and unrun.

Before a future persistent harness, require precise owner design/scope approval, independent architecture/security review, safe identity/target and provisioning approval, and an approved evidence/recovery plan. Preserve the accepted read-only provider, RiskCalculator, completed Phase 4 and deferred browser verification. No financial release/consumption, Stage 4 finance, integrated paper/live trading, deployment or broader Phase 5 acceptance follows.

Both local Codex instances share one repository and work sequentially. The prior review chat was instructed to remain stopped while this closure chat held the writer role. **STOP after acceptance and documentation synchronization. Stage 3B.2 implementation remains unauthorized.**
