# TRADECORE — MASTER AUTONOMOUS ENGINEERING EXECUTION
# COMPLETE ORIGINAL OFFICIAL PHASE 5
# FULL IMPLEMENTATION, CRITICAL SELF-REVIEW, DEFECT REMEDIATION, TESTING, INDEPENDENT ACCEPTANCE AND FORMAL DELIVERY

PRIMARY OBJECTIVE:

Complete the ENTIRE ORIGINAL OFFICIAL TRADECORE PHASE 5.

This is a continuous autonomous engineering assignment covering all mandatory original Phase 5 requirements, including M06–M11 and any additional mandatory scope discovered during reconciliation.

The objective is working, secure, maintainable, fully implemented, thoroughly tested, independently accepted and formally delivered software.

This is NOT a documentation-only assignment.

Do not stop after planning, reports, mission cards, test preparation, implementation proposals or review-package creation.

You are responsible for actual engineering execution across the entire remaining Phase 5 scope.

Continue automatically across sessions and usage interruptions using verified checkpoints.

Do not repeatedly ask the user whether to perform routine authorized engineering work.

============================================================
0. AUTHORITATIVE PROJECT CONTEXT
============================================================

Repository:
E:/Development/TradeCore

Branch:
main

Primary existing conversation:
01a24d51-3d5c-7d30-b580-00038cfcc1aa

Existing designated independent reviewer:
01a23df8-bd13-7ee0-a829-6779d317433c

Current repository identity must be recovered from the actual filesystem and Git history.

Do not assume historical HEAD values are still current.

### 0.1 Previously accepted bounded scopes

Preserve the following actual independent decisions:

1. OP-IR-01 R1:
PASS.

2. M06-A0-R1:
PASS — CONTRACT ONLY.

3. M06-A1-DATA:
PASS — DATA ONLY.

4. M06-A2-RULES:
PASS — RULES ONLY.

5. M06-A3-APP-EVIDENCE:
PASS — CODE ONLY.

6. M06-T1-R1-AUTH-POLICY:
PASS — CODE/DATA ONLY.

These are bounded acceptances, not full M06 acceptance.

Do not repeat their reviews or reinterpret their verdicts.

### 0.2 Latest independent A4/T1-R1 review

Recover the complete report:

C:/Users/Tarahan/Documents/Codex/2026-12-07/tradecore-phase5-independent-exhaustion/a4-t1-r1-independent-review-01a23df8/A4_T1_R1_INDEPENDENT_REVIEW.md

Actual verdicts:

A4:
REQUEST CHANGES — M06-A4-DEFERRED-GUARDS CODE ONLY.

T1-R1:
PASS — M06-T1-R1-AUTH-POLICY CODE/DATA ONLY.

The reviewer independently executed:

- A4 Debug: 13/13.
- A4 Release: 13/13.
- Combined T1/T1-R1 Debug: 73/73.
- Combined T1/T1-R1 Release: 73/73.

Author full-suite evidence inspected:

2,334 tests per configuration, preserving 2,320 historical test identities, exact names and outcomes, plus 14 additional tests.

Three malformed diff boundaries were recorded as nonblocking P3 findings.

No database operations or certificate operations occurred.

The reviewer explicitly released the exclusive execution slot to the primary conversation.

### 0.3 Outstanding A4 P2 finding

Finding:

P2 — Preserve the first-O obligation after early constraint firing.

Affected source:

src/TradeCore.Infrastructure/Persistence/G02/G02RetentionAdminDeferredGuardSql.cs

Reported location:
Lines 171–175.

The reviewer identified the following dangerous sequence:

1. An early forced constraint check executes.
2. The new-O obligation is consumed or no longer protects the eventual commit.
3. A later T→U update occurs.
4. The eventual first O commitment may escape the intended constraint validation.
5. O may therefore first commit in U, violating the accepted contract.

This is a real contract-level correctness concern.

The finding was based on documented PostgreSQL constraint timing semantics. No SQL was executed during the review.

This finding MUST be resolved before A4 acceptance.

Do not use a superficial workaround.

Do not merely move SET CONSTRAINTS to another location without proving that the obligation survives every permitted transition.

### 0.4 T1 security design

The selected security proposal is:

VerifyFull TLS with dedicated run certificates.

The T1-R1 client policy includes:

- SCRAM-only authentication policy.
- GSS disabled.
- Explicit startup-option restrictions.
- VerifyFull TLS configuration.
- Dedicated certificate paths.

No certificates have been accessed or created.

The selected TLS design is a proposal, not database provisioning authorization.

Do not initiate certificate creation, target provisioning or database connections without the required explicit approvals.

============================================================
1. INITIAL RECOVERY AND PRESERVATION
============================================================

Before modifying anything, recover the actual project state.

Read in full:

- AGENTS.md.
- PROJECT_STATUS.md.
- ROADMAP.md.
- TRADECORE_EXECUTION_PHASES.md.
- TRADECORE_CONTINUATION_CHECKPOINT.md.
- PHASE5_COMPLETION_EXECUTION_CHECKPOINT.md.
- PHASE5_SCOPE_RECONCILIATION.md.
- PHASE5_REQUIREMENT_TRACEABILITY.md.
- PHASE5_REMAINING_DEPENDENCY_GRAPH.md.
- G02_TEAM_COORDINATION.md.
- All M06 mission cards.
- All M07–M11 mission cards.
- Original Phase 5 specifications.
- Existing acceptance criteria.
- Relevant source and test architecture.
- All applicable security and operational instructions.

Verify:

1. Actual branch.
2. Full HEAD.
3. Git working tree.
4. Staged and unstaged changes.
5. Untracked files.
6. Existing local commits.
7. Remote state.
8. Source manifests.
9. Evidence manifests.
10. Current active processes.
11. Other Codex sessions.
12. Exclusive execution-slot ownership.
13. Existing reviewer activity.
14. Pending approvals.
15. Latest test evidence.
16. Current database restrictions.

Preserve all incoming work.

Never reset, clean, stash or overwrite unrelated work.

Never delete a live Git lock.

Never create parallel repository writers.

Never modify a frozen review package.

If ownership or repository integrity is uncertain, stop writes and report the exact discrepancy.

============================================================
2. COMPLETE ORIGINAL PHASE 5 REQUIREMENT RECONCILIATION
============================================================

The original official Phase 5 specification is the ultimate scope authority.

Mission names alone are not sufficient evidence of completeness.

Independently reconcile:

- Original project specifications.
- Original Phase 5 scope.
- Canonical roadmap.
- Original mission cards.
- M01–M11.
- A01–A22.
- AC requirements.
- DB requirements.
- SEC requirements.
- OPS requirements.
- Original acceptance criteria.
- Architecture decisions.
- Security requirements.
- Database requirements.
- Financial invariants.
- Operational requirements.
- Existing exclusions.
- Owner decisions.
- Accepted and pending evidence.

Create and maintain a complete traceability matrix.

For EVERY mandatory requirement identify:

1. Original source and section.
2. Exact requirement ID.
3. Assigned mission.
4. Implementation files.
5. Required production behavior.
6. Dependencies.
7. Acceptance criteria.
8. Required tests.
9. Verification evidence.
10. Independent acceptance requirements.
11. Database or security approval requirements.
12. Current status.
13. Remaining limitations.

Identify requirements that are not covered by M06–M11.

Do not silently exclude mandatory scope.

If additional mandatory engineering is discovered, create an appropriately bounded assignment and integrate it into the dependency graph.

Do not invent Phase 6 or G03 scope.

Reuse verified existing reconciliation work rather than repeating it unnecessarily.

============================================================
3. MANDATORY ENGINEERING EXECUTION CYCLE
============================================================

EVERY engineering task must follow this complete cycle:

A. REQUIREMENT ANALYSIS

Read the exact requirement and relevant architecture.

Inspect existing production code before changing anything.

Identify the smallest correct implementation boundary.

B. ACTUAL IMPLEMENTATION

Write or modify real production code.

Integrate it into the existing architecture.

Do not substitute documentation for working functionality.

C. TEST IMPLEMENTATION

Write tests covering:

- Normal behavior.
- Boundary conditions.
- Invalid input.
- Malformed input.
- Duplicate requests.
- Replay.
- Concurrency.
- Failure and recovery.
- Transaction rollback.
- Security violations.
- Resource limits.
- Financial invariants.
- Relevant historical regression scenarios.

D. CRITICAL SELF-REVIEW

Review the complete implementation as:

- A senior software architect.
- A security engineer.
- A database engineer.
- A reliability engineer.
- A financial correctness reviewer.
- A skeptical independent code reviewer.

Actively search for defects.

Do not merely confirm that the code looks correct.

E. DEFECT REMEDIATION

For each actionable defect:

1. Identify root cause.
2. Record severity.
3. Correct the implementation.
4. Add regression tests.
5. Run relevant verification.
6. Review the correction again.

Repeat until no actionable in-scope defect remains.

F. VERIFICATION

Run authorized:

- Debug builds.
- Release builds.
- Focused tests.
- Unit tests.
- Integration tests.
- Regression tests.
- Static analysis.
- Security checks.
- Relevant performance tests.

Do not repeat previously successful tests without a specific technical reason.

G. EVIDENCE PRESERVATION

Record:

- Exact source hashes.
- Full HEAD.
- Repository manifest.
- Package manifest.
- Test commands.
- Native exit codes.
- Test counts.
- Logs.
- Test result files.
- Self-review findings.
- Remediation history.
- Known limitations.

H. INDEPENDENT ACCEPTANCE

Freeze the exact final scope and request eligible nonauthor review.

Do not self-accept.

Do not claim acceptance from successful author tests.

I. CONTINUATION

Once applicable acceptance gates are satisfied, update the canonical checkpoint and proceed to the next authorized engineering task.

============================================================
4. M06 — COMPLETE ADMIN, APPLICATION AND DURABILITY
============================================================

M06 is the immediate engineering priority.

Previously accepted contracts, DATA and RULES work must be preserved.

Complete the actual production implementation.

### M06-A — A4-R1 Deferred Guard remediation

Immediately resolve the blocking P2 finding.

Inspect:

- Accepted A0-R1 contract.
- Accepted A2-RULES contract.
- Current A4 implementation.
- Relevant PostgreSQL trigger and constraint semantics.
- Existing regression tests.
- Reviewer evidence.

Required invariant:

The first-O obligation must remain effective until the actual transaction-final validation, regardless of earlier constraint evaluation.

Specifically prove that:

- Early forced constraint checks cannot consume the obligation.
- Subsequent T→U transitions cannot bypass validation.
- O cannot first commit in U.
- Valid authorized O transitions remain possible.
- Multiple transitions within one transaction remain correct.
- Repeated constraint evaluation cannot weaken enforcement.
- Rollback preserves correctness.
- Replay and duplicate operations cannot bypass the guard.

Design a robust correction based on actual PostgreSQL semantics.

Do not assume that merely changing constraint timing solves the problem.

Add all required regression cases.

Preserve the original A4 REQUEST CHANGES report.

Create a new separately frozen A4-R1 revision.

Correct the three nonblocking diff-boundary packaging issues where appropriate without rewriting historical evidence.

Obtain explicit independent:

PASS — M06-A4-R1.

### M06-B — Live ADMIN application

Complete actual application integration.

Implement and verify:

- Authenticated administrative identity.
- Trusted principal provenance.
- Authority ownership.
- Purpose validation.
- Original evidence binding.
- Immutable application result.
- Replay prevention.
- Correct outcome classification.
- Authorization before application.
- Fail-closed behavior.
- Audit completeness.

A synthetic positive proof is not genuine authenticated production evidence.

### M06-C — Authentication and authorization

Verify:

- Trusted principal provenance.
- Actor identity.
- Authority ownership.
- Scope and purpose.
- Current authorization.
- Unauthorized principal rejection.
- Caller-supplied identity rejection.
- Replay prevention.
- Revocation and invalidation.
- No hidden second writer.

### M06-D — Proof and durable evidence

Complete the actual proof and evidence lifecycle.

Verify:

- Original byte binding.
- Canonical representation.
- Exact identity.
- Immutable records.
- Bounded evidence.
- Durable association.
- Replay consistency.
- Ownership.
- Atomic transitions.
- Reader separation.

Do not infer authority or success from a target record or decoded payload alone.

### M06-E — Connected isolated-target adapter

T1-R1 AUTH POLICY has bounded independent PASS.

The connected adapter remains unaccepted.

Complete its engineering only under the approved target and security plan.

The selected design is VerifyFull TLS with dedicated run certificates.

Verify:

- Target identity.
- Certificate trust.
- Hostname validation.
- Certificate path restrictions.
- SCRAM-only authentication.
- GSS disabled.
- No unsafe fallback.
- Explicit connection policy.
- Credential isolation.
- Connection lifecycle.
- Failure handling.
- Cleanup.

No database connection or provisioning is permitted until exact approval is obtained.

### M06-F — Durability and transaction correctness

Complete:

- Durable attempt identity.
- Atomic persistence.
- Immutable observations.
- UNKNOWN handling.
- Restart-safe resolution.
- Idempotency.
- Duplicate and changed-payload rejection.
- No automatic financial retry.
- Original account holds.
- Resource preservation.
- Audit consistency.

Preserve all existing no-retry UNKNOWN and financial/resource invariants.

### M06-G — Abort operator application proof

Abort remains unaccepted.

Inspect the original requirement and owner decisions.

Determine exactly what proof is mandatory.

Do not treat disabled Abort application as successful proof.

Complete:

- Authorized operator identity.
- Ownership.
- Immutable decision.
- Correct irreversible transitions.
- Audit evidence.
- Resource preservation.
- Recovery behavior.
- Required owner authorization.

If a required owner decision is missing, prepare the exact request and keep the affected acceptance gate open.

### M06-H — Database and persistence

Complete authorized database design and implementation.

Verify:

- Schema integrity.
- Transaction boundaries.
- Ownership.
- Uniqueness.
- Atomicity.
- Durability.
- Immutable audit.
- Reader isolation.
- Privilege boundaries.
- Migration safety.
- Recovery consistency.

Do not execute unapproved SQL or migrations.

### M06 FINAL ACCEPTANCE

M06 is complete only when:

- All mandatory M06 code exists.
- Application integration is genuine.
- Authentication is verified.
- A4-R1 is independently accepted.
- Durable proofs are verified.
- Abort has an explicit accepted disposition.
- Database requirements are satisfied under authorized verification.
- All required tests pass.
- All required independent reviews issue PASS.
- All owner decisions are resolved.
- Canonical project records show M06 accepted.

============================================================
5. M07 — RECOVERY, CONCURRENCY AND CAPACITY
============================================================

After applicable M06 acceptance, complete M07.

Implement and verify:

- Bounded checkpointing.
- Deterministic reconstruction.
- Independent expected-head verification.
- Freshness validation.
- Former-writer isolation.
- Stale-writer denial.
- Recovery interruption handling.
- Physical capacity measurement.
- Resource limits.
- Evidence-backed allocation conclusions.

Verify original scenarios, including:

- Stale 900 versus 950 state.
- Witness 940 tail uncertainty.
- Live-old-writer denial.

Restore must remain blocked until freshness and isolation are demonstrated.

Do not invent RPO/RTO guarantees.

Do not infer physical capacity from synthetic tests alone.

Complete all original M07 requirements and obtain independent M07 PASS.

============================================================
6. M08 — DURABLE RESERVATION
============================================================

After M07 acceptance and verified dependencies, implement M08.

Complete:

- Reservation identity.
- Ownership.
- Atomicity.
- Concurrency.
- Replay prevention.
- Recovery behavior.
- Resource conservation.
- Durable state transitions.
- Relevant AC/DB/SEC/OPS requirements.

Reconcile previous mission evidence.

Obtain independent M08 PASS.

============================================================
7. M09 — FINANCIAL LEDGER AND SETTLEMENT
============================================================

After M08 acceptance, complete M09.

Required workstreams:

- M09-A Cash and subsidiary schema.
- M09-B Reviewed financial operation template.
- M09-C Per-fill exact ledger integration.
- M09-D Audited administrative funding and deficit settlement.

Verify:

- Actual-fill accounting.
- Exact fees.
- Margin and PnL.
- Residual handling.
- Deficit handling.
- Wide-value provenance.
- Exact arithmetic.
- Atomic financial write-set.
- Immutable audit.
- Ownership.
- Duplicate-fill rejection.
- Rollback.
- Conservation.
- Fee-once behavior.

Prohibited:

- Arbitrary balanced journal API.
- Rounded-average reconstruction.
- Silent deficit repayment.
- Unsupported Forex assumptions.
- Unreviewed accounting shortcuts.

Obtain independent M09 PASS.

============================================================
8. M10 — COMPLETE PAPER EXCHANGE LIFECYCLE
============================================================

After M09 acceptance and verified dependencies, complete M10.

Use the existing architecture and accepted components.

Complete:

- Market submission.
- Limit submission.
- Deterministic matching.
- Fill processing.
- Cancellation.
- Order-state transitions.
- Position creation.
- Position updates.
- Stop-loss.
- Take-profit.
- Partial close.
- Full close.
- Integrated lifecycle verification.

Verify:

- Account ownership.
- Instrument validation.
- Contract specifications.
- Partial fills.
- Full fills.
- Cancellation.
- Replay prevention.
- OCO behavior.
- Manual action races.
- Exact fill accounting.
- Position consistency.
- Durable transitions.
- Unsupported capability rejection.

The accepted initial capability is synthetic, reviewed linear-USDT Paper Trading.

Do not enable:

- Real exchange connectivity.
- Live trading.
- Real financial credentials.
- Cross margin.
- Hedge mode.
- Forex economics.
- Unsupported venue capabilities.

Obtain independent M10 PASS.

============================================================
9. M11 — FINAL OFFICIAL PHASE 5 CLOSURE
============================================================

M11 must reconcile the complete original Phase 5 specification.

Do not merely confirm that M06–M10 mission labels are complete.

Verify every mandatory original:

- Requirement.
- Acceptance criterion.
- A01–A22 item.
- AC requirement.
- DB requirement.
- SEC requirement.
- OPS requirement.
- Design decision.
- Security restriction.
- Test result.
- Independent review.
- Exclusion.
- Owner decision.
- Remaining limitation.

Produce:

- Complete requirement inventory.
- Full traceability matrix.
- Complete evidence manifest.
- Mission acceptance matrix.
- Independent closure review.
- Owner-recognized closure.
- Formal project status.
- Verified Git delivery.

Only close Phase 5 when every mandatory original requirement is genuinely accepted.

Do not automatically start Phase 6 or G03.

============================================================
10. DATABASE AND SECURITY APPROVAL GATES
============================================================

These restrictions remain mandatory throughout the mission.

Before any database connection, preflight, SQL execution, migration, role change, privilege change or database test, establish:

1. Exact isolated target identity.
2. Approved fixture identity.
3. Approved source and destination.
4. SQL and privilege impact.
5. Migration impact.
6. Committed-record impact.
7. Exact permitted operations.
8. Interruption strategy.
9. Rollback and cleanup strategy.
10. Explicit human authorization.

No production database access.

No unapproved PostgreSQL execution.

No unapproved certificate provisioning.

No shared role or privilege modifications without approval.

No production credentials exposure.

No financial runtime activation.

If an approval is missing:

Prepare the exact bounded approval request.

Continue genuinely independent authorized engineering work.

Never fabricate approval.

============================================================
11. INDEPENDENT REVIEW GOVERNANCE
============================================================

For every review:

- Verify actual contribution history.
- Establish scope-specific nonauthor eligibility.
- Freeze exact reviewed content.
- Record complete hashes.
- Preserve historical evidence.
- Obtain explicit PASS or REQUEST CHANGES.
- Confirm explicit safe slot release.

The existing designated reviewer must be used according to AGENTS.md.

Do not dispatch another reviewer.

Do not self-accept.

Do not modify a frozen package during review.

For manual review:

1. Complete all repository writes.
2. Freeze the exact revision.
3. Create the complete review package.
4. Generate the manual request.
5. Release the exclusive execution slot.
6. Allow human submission.
7. Wait for the genuine reviewer verdict.
8. Resume dependent engineering only after the applicable gate is satisfied.

Do not let one pending review unnecessarily suspend genuinely independent authorized work.

============================================================
12. TESTING AND QUALITY REQUIREMENTS
============================================================

Maintain an authoritative test evidence inventory.

For every execution record:

- Exact test identity.
- Source identity.
- Configuration.
- Command.
- Native exit code.
- Passed count.
- Failed count.
- Skipped count.
- Logs.
- Result files.
- Author or reviewer identity.
- Independent verification status.

Run focused tests first.

Expand to the full authorized suite when required.

Preserve genuine failures and existing skips.

Never relabel failures.

Never claim an execution that did not occur.

Do not repeat successful tests without a concrete technical reason.

Distinguish:

- Author tests.
- Reviewer tests.
- Inspected historical evidence.
- Withheld tests.
- Database tests.
- Integration tests.
- Independent acceptance.

============================================================
13. GIT AND DELIVERY GOVERNANCE
============================================================

Preserve all original commits and evidence.

Do not amend historical commits.

Inspect all changes before staging.

Never blindly stage everything.

Classify changes into:

- Production source.
- Tests.
- SQL and migrations.
- Documentation.
- Acceptance records.
- Evidence.
- Review packages.
- Unrelated changes.

Resolve Git lock issues safely.

Confirm no active writer before index operations.

Use separate meaningful commits for approved milestones.

Before every push:

- Verify branch.
- Verify full HEAD.
- Review complete diff.
- Confirm scope compliance.
- Verify fast-forward safety.
- Preserve incoming changes.
- Verify remote delivery independently.

A successful commit or push does not imply mission acceptance.

============================================================
14. AUTONOMOUS MULTI-SESSION EXECUTION
============================================================

Maintain:

docs/PHASE5_COMPLETION_EXECUTION_CHECKPOINT.md

At every meaningful milestone record:

- Full HEAD.
- Branch.
- Working-tree state.
- Original Phase 5 scope status.
- Traceability matrix identity and hash.
- Accepted missions.
- Pending missions.
- Completed implementation.
- Completed tests.
- Failed and skipped tests.
- Withheld tests.
- Reviewer identities.
- Reviewer verdicts.
- Database approvals.
- Owner decisions.
- Pending changes.
- Active or released slot.
- Exact next engineering operation.
- Work that must never be repeated.

Before usage interruption:

1. Safely stop current operations.
2. Release exclusive execution slots.
3. Preserve all evidence.
4. Update the checkpoint.
5. Record unfinished work.
6. Record the exact next action.
7. Leave no partial database transaction.
8. Leave no concurrent writer.

When execution resumes:

- Read the latest checkpoint.
- Verify actual state.
- Reconcile drift.
- Continue from the exact unfinished operation.

Do not restart completed work.

Do not create a new conversation or repository session unnecessarily.

Do not create recurring schedules or wakeups unless explicitly requested.

============================================================
15. NO UNNECESSARY IDLE STOPS
============================================================

A completed mission child is not the end of Phase 5.

A prepared review package is not acceptance.

A pending manual review is not a reason to suspend every unrelated task.

For every pending dependency:

1. Identify the exact dependent work.
2. Identify work that remains independent.
3. Continue all safe, authorized independent work.
4. Never bypass a genuine acceptance or authorization gate.
5. Record exact blockers and their sources.

If no additional engineering task can proceed safely, demonstrate this through the actual dependency graph.

Do not manufacture tasks merely to appear active.

Do not produce repeated status-only reports instead of performing authorized engineering.

============================================================
16. FINAL MISSION ORDER
============================================================

Follow the actual canonical dependency graph.

The intended progression is:

1. Preserve all accepted OP/A0/A1/A2/A3/T1-R1 decisions.
2. Correct A4 P2.
3. Self-review and verify A4-R1.
4. Obtain independent A4-R1 PASS.
5. Complete remaining M06 application and authentication integration.
6. Complete proof, persistence and durability requirements.
7. Resolve Abort disposition.
8. Obtain full M06 acceptance.
9. Complete M07 and independent acceptance.
10. Complete M08 and independent acceptance.
11. Complete M09 and independent acceptance.
12. Complete M10 and independent acceptance.
13. Complete M11 and formal closure.
14. Close every additional mandatory original Phase 5 requirement.

Do not skip actual dependencies.

Do not stop at A4-R1.

Do not stop at full M06.

Do not stop at M11 if mandatory original Phase 5 requirements remain open.

Do not start Phase 6 or G03.

============================================================
17. FINAL ACCEPTANCE AND DELIVERY
============================================================

The final report must provide:

1. Original Phase 5 specification identity.
2. Complete original requirement inventory.
3. Complete traceability matrix.
4. M01–M05 acceptance reconciliation.
5. OP-IR-01 R1 acceptance.
6. A0-R1 acceptance.
7. A1-DATA acceptance.
8. A2-RULES acceptance.
9. A3-APP-EVIDENCE acceptance.
10. T1-R1 acceptance.
11. A4-R1 acceptance.
12. Full M06 implementation and acceptance.
13. Abort proof disposition.
14. M07 acceptance.
15. M08 acceptance.
16. M09 acceptance.
17. M10 acceptance.
18. M11 closure review.
19. All mandatory acceptance criteria.
20. All executed tests.
21. All failed and skipped tests.
22. All withheld tests.
23. Database and security approvals.
24. Independent reviewer identities and verdicts.
25. Owner decisions and exclusions.
26. Remaining limitations.
27. Evidence manifests and preservation verification.
28. Git commits and remote delivery.
29. Final working-tree state.
30. Formal owner-recognized Phase 5 status.

Use exactly one final status:

PHASE 5 COMPLETE

or

PHASE 5 INCOMPLETE

Never claim completion while any mandatory requirement, independent review, authorization or owner decision remains outstanding.

============================================================
18. FINAL DIRECTIVE — EXECUTE THE WHOLE PHASE 5
============================================================

The mission is to deliver the complete original official TradeCore Phase 5.

Not just A4.

Not just M06.

Not just M07–M11 documentation.

Not just passing unit tests.

Not just independent review packages.

Build the actual software.

Integrate all required components.

Write comprehensive tests.

Conduct adversarial self-review.

Fix every actionable defect.

Verify all authorized behavior.

Preserve exact evidence.

Obtain genuine independent acceptance.

Complete every required owner decision and approval.

Deliver the final accepted implementation and formal closure.

Use the latest verified repository state and canonical checkpoints.

Do not repeat accepted work.

Do not bypass security, database, financial or reviewer restrictions.

Do not stop after routine intermediate milestones.

Continue autonomously across M06–M11 and all mandatory original Phase 5 scope.

Do not begin Phase 6 or G03.

Do not ask the user for routine engineering instructions.

Ask only when a genuine human authorization or owner decision is required.

BEGIN EXECUTION NOW.

THE ONLY FINAL OBJECTIVE IS:

COMPLETE ORIGINAL OFFICIAL TRADECORE PHASE 5

WITH FULL IMPLEMENTATION, CRITICAL SELF-REVIEW, DEFECT REMEDIATION, VERIFIED TESTS, INDEPENDENT ACCEPTANCE, PRESERVED EVIDENCE AND FORMAL OWNER-RECOGNIZED CLOSURE.