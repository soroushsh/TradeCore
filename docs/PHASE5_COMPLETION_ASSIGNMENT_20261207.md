# TRADECORE — COMPLETE OFFICIAL PHASE 5
# RESUME INDEPENDENT REVIEW, IMPLEMENTATION, VALIDATION AND FINAL ACCEPTANCE

You are responsible for continuing the existing TradeCore engineering workflow and completing the entire official Phase 5, Exchange Abstractions and Paper Trading, through independently verified acceptance.

This is a full-phase completion objective, not permission to bypass individual mission boundaries, approval requirements, security controls, or independent reviews.

The work must be resumable across sessions and usage limits.

==================================================
PART 1 — RECOVER THE EXISTING OP-IR-01 R1 REVIEW
==================================================

The designated eligible nonauthor reviewer has already been dispatched successfully.

The reviewer has reportedly completed:

- Reviewer eligibility and contribution-history verification.
- Reconciliation of the 281-path source package.
- Preservation verification of 1,088 source, instruction and evidence entries.
- Debug and Release builds.
- Full unit test runs.
- Focused TAOD1 tests.
- Allocation regression measurements.
- UTF-8 boundary and canonical-byte checks.
- Preservation checks.

Reported allocation result:
304 bytes of rejection allocation for both 1 MiB and 8 MiB proof and actor inputs, with caller buffers allocated before measurement.

These are reported results, not a substitute for the final independent verdict.

### Required actions

1. Recover the existing reviewer chat and latest review messages.
2. Obtain the actual final review report.
3. Confirm whether the reviewer issued PASS or REQUEST CHANGES.
4. Verify all preservation checks.
5. Verify the original REQUEST CHANGES evidence remains untouched.
6. Confirm the corrupt historical command JSON was not rewritten.
7. Confirm no unauthorized source, database or Git changes occurred.
8. Obtain explicit safe release of the exclusive validation slot.

Do not restart the review.
Do not dispatch another reviewer.
Do not repeat completed builds or tests.
Do not modify the existing correction merely to obtain a PASS.

If the reviewer has not completed the report, resume the existing workflow and wait.

If the verdict is REQUEST CHANGES, address only the actual finding and obtain a new eligible independent review.

If the verdict is PASS, record OP-IR-01 R1 as independently accepted, and only that finding.

M06, G02 and Phase 5 must remain open.

Do not begin implementation while the reviewer still owns the exclusive validation slot.

==================================================
PART 2 — ESTABLISH THE AUTHORITATIVE PHASE 5 BASELINE
==================================================

After the review is safely completed:

Read and reconcile:

- AGENTS.md
- docs/PROJECT_STATUS.md
- docs/TRADECORE_EXECUTION_PHASES.md
- docs/TRADECORE_MASTER_REQUIREMENTS.md
- docs/TRADECORE_MASTER_SPECIFICATION_ARCHIVE.md
- docs/PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md
- docs/G02_M06_ATTEMPT_CONTRACT.md
- docs/G02_M06_GAP_ANALYSIS.md
- docs/G02_M06_TEST_COVERAGE_MATRIX.md
- docs/POSTGRESQL_TEST_APPROVAL_REPORT.md
- docs/TRADECORE_CONTINUATION_CHECKPOINT.md
- All relevant original independent reviews and raw evidence.

Establish:

- Actual current branch and HEAD.
- Current working-tree state.
- Accepted mission scopes.
- Pending acceptance criteria.
- Existing implementation.
- Existing test coverage.
- Database and security restrictions.
- Owner decisions and unresolved dependencies.

The last known delivery reference is:

c503358525ec5ae009518988a5646168a1431bae

Do not assume it is still the current HEAD. Verify the actual repository state.

M01–M05 have previously received scoped acceptance. Preserve those exact acceptance boundaries. Reuse accepted components instead of unnecessarily rebuilding them.

Do not expand an earlier limited acceptance into broader acceptance.

==================================================
PART 3 — COMPLETE M06
DURABLE ATTEMPTS AND UNKNOWN RESOLUTION
==================================================

Objective:

Original outcome resolved once; attempts remain charged; UNKNOWN cannot create a second writer.

First close the OP-IR-01 R1 dependency.

Then complete all remaining M06 engineering work.

### A. Authenticated ADMIN decision boundary

Implement and verify:

- Separately authenticated administrative identity.
- Current authorization and ownership checks.
- Explicit scoped human decisions.
- Immutable decision and actor evidence.
- Original evidence inspection.
- No caller-supplied Boolean approval shortcuts.
- No synthetic fixture presented as an actual human decision.

### B. Durable attempt and outcome protocol

Complete:

- Original attempt charge.
- Fresh acknowledged charge before issuing a one-use permit.
- Atomic one-use permit consumption.
- Caller-owned financial transaction boundary.
- Immutable outcome observations.
- UNKNOWN handling and account holds.
- Original receipt resolution.
- Restart-safe original identity.
- Duplicate and changed-payload rejection.
- No automatic financial retry.
- No deadline or budget renewal.

### C. Guards and database contract

Resolve:

- Inverse-state protections.
- Outcome/dispatch consistency.
- Closed slot 10 contract.
- Immutable fact and identity safeguards.
- Aggregate and ordinal limits.
- Resolution-only reader.
- Operator decision audit.
- Reviewed additive M06 migration.

Never rewrite previously applied migrations.

### D. M06 acceptance evidence

Obtain authorized evidence for:

- Charge acknowledgement loss.
- Financial commit acknowledgement loss.
- Known rollback.
- Previously committed original receipt.
- Missing and provisional receipt.
- Restart.
- Forced concurrency.
- Duplicate execution prevention.
- Operator authorization and denial.
- Account hold preservation.
- Resource preservation.
- Database privilege boundaries.

Require independent M06 review.

Do not mark M06 complete until every mandatory criterion has evidence and the independent reviewer explicitly accepts it.

==================================================
PART 4 — COMPLETE M07
RECOVERY, CONCURRENCY AND PHYSICAL CAPACITY
==================================================

Objective:

Prove that recovery cannot resume financial activity without independent freshness and isolation evidence.

Complete:

1. Bounded checkpoint and reconstruction.
2. Independent expected-head verification.
3. Freshness and consistency checks.
4. Former-writer isolation.
5. Stale-writer denial.
6. Recovery interruption handling.
7. Physical allocation and capacity measurements.
8. Resource consumption limits.
9. Explicit allocation-cause determination.
10. Recovery and restore evidence.

Required scenarios include the documented stale 900 versus 950 state, witness 940 tail uncertainty and live-old-writer denial.

Preserve the restore hold until all required evidence is independently verified.

Dependencies:

- Accepted M06.
- O08/D12/S03–S04 decisions.
- Separately approved process-fault and restore execution.

Do not invent RPO/RTO guarantees.

Do not claim physical capacity from synthetic or unit tests alone.

Obtain independent M07 acceptance.

==================================================
PART 5 — COMPLETE M08
INDEPENDENT DURABLE RESERVATION ACCEPTANCE
==================================================

Objective:

Establish complete durable reservation acceptance.

Reconcile:

- Existing accepted offline evidence.
- M01–M07 acceptance.
- Original source identities.
- Database ownership.
- Resource conservation.
- Concurrency behavior.
- Recovery evidence.
- All applicable AC/DB/SEC/OPS acceptance rows.

Resolve every blocking P0/P1/P2 in the selected scope.

Excluded or unexecuted requirements must remain explicitly excluded or pending.

Obtain an eligible independent reviewer and an explicit M08 verdict.

==================================================
PART 6 — COMPLETE M09
EXACT LEDGER AND SETTLEMENT INTEGRATION
==================================================

Objective:

Integrate actual-fill accounting with exact durable financial persistence.

Split this mission into bounded child assignments:

M09-A — Concrete cash and subsidiary schema.

M09-B — One reviewed financial operation template.

M09-C — Per-fill exact ledger integration.

M09-D — Audited administrative funding and deficit settlement.

Implement and verify:

- Exact actual-fill accounting.
- Cost and fee accounting.
- Margin and PnL.
- Residual and deficit handling.
- Wide-value provenance.
- Exact arithmetic.
- Atomic financial write-set.
- Immutable audit and ownership.
- Duplicate-fill rejection.
- Rollback and conservation.
- Fee-once behavior.
- No rounded-average reconstruction.
- No arbitrary balanced journal API.
- No silent deficit repayment.

The complete actual-fill/cost/margin/PnL/fee/residual/deficit write-set must be sealed atomically.

Every schema and operation-template change requires its own reviewed scope and authorization.

Obtain independent M09 acceptance.

==================================================
PART 7 — COMPLETE M10
COMPLETE BOUNDED PAPER EXCHANGE AND LIFECYCLE
==================================================

This mission delivers the actual original Phase 5 Paper Exchange capability.

Use the existing:

- PaperMarketSimulator.
- PaperOrderStateMachine.
- ExchangeContracts.
- PositionActionCoordinator.
- Existing precision and validation guards.
- Accepted exact financial components.

Create bounded child missions for:

M10-A — Owned Paper Market and Limit order submission.

M10-B — Deterministic matching and fill processing.

M10-C — Cancellation and order-state transitions.

M10-D — Durable position creation and updates.

M10-E — Stop-loss and take-profit protection.

M10-F — Partial and full position close.

M10-G — Integrated order, position and ledger lifecycle verification.

Implement:

- Account ownership.
- Instrument and contract validation.
- Market and Limit order behavior.
- Deterministic liquidity.
- Partial fills.
- Full fills.
- Cancellation.
- Replay prevention.
- OCO/protection behavior.
- Manual action races.
- Exact fill accounting.
- Position consistency.
- Durable state transitions.
- Unsupported capability rejection.

The accepted initial scope is synthetic, reviewed linear-USDT Paper trading.

Explicitly exclude:

- Real exchange connections.
- Live trading.
- Real financial credentials.
- Cross margin.
- Hedge mode.
- Forex economics.
- Automatic signal orchestration.
- Unsupported venue capabilities.

Do not register or advertise a live execution path.

The end-to-end account/order/fill/position/protection/ledger write-set must be consistent and durable.

Obtain independent M10 acceptance.

==================================================
PART 8 — COMPLETE M11
OFFICIAL PHASE 5 CLOSURE
==================================================

Objective:

Perform final independent reconciliation of the original Phase 5 specification.

The original Phase 5 deliverables are:

1. Exchange interfaces.
2. Contract specifications.
3. Paper exchange.
4. Order lifecycle.
5. Position lifecycle.

Reconcile every deliverable against actual implementation and independently accepted evidence.

Review:

- M01–M10 acceptance.
- Original Phase 5 requirements.
- All applicable original A01–A22 traceability.
- All applicable 56 AC/DB/SEC/OPS acceptance rows.
- Relevant master requirement IDs.
- Original test evidence.
- Security and durability findings.
- Deferred and excluded capabilities.

Do not treat design mappings as test results.

Do not treat implementation as acceptance.

Do not silently convert skipped or unexecuted checks into PASS.

Require:

- Eligible nonauthor independent closure review.
- Exact evidence manifest.
- Explicit disposition of every applicable acceptance row.
- Owner-recognized Phase 5 closure.
- Formal documentation update.

If any mandatory gate remains pending, Phase 5 remains open.

No automatic Phase 6 or G03 start is authorized by closure.

==================================================
PART 9 — DATABASE, SECURITY AND EXECUTION APPROVALS
==================================================

The full phase must respect the repository's existing safety instructions.

Before any database execution, independently establish:

1. Isolated database and fixture identity.
2. Exact target and source identities.
3. SQL and privilege impact.
4. Constraint and migration impact.
5. Committed-record impact.
6. Explicit authorization.
7. Entry inventories and allowed deltas.
8. Interruption and residual-state handling.
9. Cleanup and preservation strategy.

Do not execute withheld PostgreSQL suites until the required approval exists.

Do not use the production database.

Do not modify shared roles or privileges without explicit authorization.

Do not run destructive migrations.

Do not install Docker, Redis, RabbitMQ or other infrastructure without authorization.

Do not access or expose production credentials.

Do not enable financial runtime execution.

==================================================
PART 10 — ENGINEERING EXECUTION RULES
==================================================

Work sequentially.

For every mission:

1. Freeze its exact scope.
2. Identify requirements and acceptance criteria.
3. Record dependencies.
4. Identify permitted files.
5. Establish the baseline.
6. Implement only the approved bounded change.
7. Run authorized validation.
8. Preserve all original evidence.
9. Review the complete diff.
10. Obtain eligible independent review.
11. Record explicit acceptance.
12. Update project status and continuation documentation.
13. Safely release the exclusive execution slot.

No concurrent repository writers.

No broad unreviewed changes.

No unnecessary rewrites.

No hidden test failures.

No unsupported PASS claims.

No changes to previously accepted components without a demonstrated reason.

All existing financial invariants remain binding.

The caller owns the financial transaction.

UNKNOWN never authorizes a second writer.

No automatic financial retry.

All original protective resources remain preserved.

==================================================
PART 11 — SESSION AND USAGE-LIMIT RECOVERY
==================================================

This project may require multiple Codex sessions.

At every completed bounded milestone:

- Save an exact continuation checkpoint.
- Record completed and incomplete tasks.
- Record exact source and evidence identities.
- Record commands and native exit codes.
- Record test results.
- Record outstanding approvals.
- Record independent verdicts.
- Record the current Git state.
- Record the exclusive slot owner.
- Record the exact next action.

If usage limits are reached:

STOP safely.

Do not leave partial migrations, transactions, staged changes or active writers.

Preserve the current evidence and write a precise continuation checkpoint.

On resumption, recover the existing workflow instead of restarting completed work.

Never infer success from a session ending.

==================================================
PART 12 — GIT AND DELIVERY
==================================================

Preserve the existing delivery commits.

Never amend or rewrite historical evidence commits.

Use separate, meaningful commits for approved bounded milestones.

Before any push:

- Verify the exact branch and HEAD.
- Inspect the complete diff.
- Confirm scope compliance.
- Verify fast-forward safety.
- Preserve incoming work.
- Independently verify the resulting remote commit.

Do not push unreviewed or unauthorized changes.

==================================================
PART 13 — FINAL PHASE 5 ACCEPTANCE REPORT
==================================================

At the end, provide:

1. OP-IR-01 R1 independent verdict.
2. M06 implementation and acceptance report.
3. M07 recovery and capacity report.
4. M08 durable reservation acceptance.
5. M09 exact ledger and settlement report.
6. M10 Paper Exchange and lifecycle report.
7. M11 independent Phase 5 closure verdict.
8. Original Phase 5 deliverable traceability.
9. Complete acceptance matrix disposition.
10. All executed and withheld tests.
11. Database and security approval evidence.
12. Remaining limitations.
13. Final Git commit references.
14. Remote verification.
15. Final clean repository state.
16. Explicit owner-recognized Phase 5 status.

Only report PHASE 5 COMPLETE if all mandatory acceptance criteria have been met, all required independent reviews have issued PASS, and the owner has explicitly recognized closure.

Otherwise report PHASE 5 INCOMPLETE with the exact remaining blockers.

Do not start Phase 6, G03, live exchange integration or production launch automatically.

FINAL OBJECTIVE:

Deliver the complete, secure, independently accepted original Phase 5 Exchange Abstractions and Paper Trading capability.

Correctness, financial safety, durability and independent acceptance take priority over speed.

Begin by recovering the existing OP-IR-01 R1 review. Do not restart completed work.