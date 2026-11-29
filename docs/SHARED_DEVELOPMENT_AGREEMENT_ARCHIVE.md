# Original shared development agreement — source archive

Archived 2026-11-29 (Asia/Dubai). Source: "C:\Users\Tarahan\.codex\attachments\51197aef-2c46-4232-ba4f-a5092d472009\Pasted text.txt". Source SHA-256: 546F7D2F8AF587F853E056EE0B88BE930D7E3C75E9415DCF4D592B75427D38D5.

Exact original workflow, preserved without rewriting. Historical path, HEAD, task commands and acceptance labels are historical. Current amendments remain recorded verbatim or source-labelled in TRADECORE_HANDOVER_CODEX_02.md sections 3.3–3.5; current repository is E:\Development\TradeCore. Two interchangeable sequential team members retain equal standing; no self-acceptance. This archive creates no new agreement or authorization.

<!-- BEGIN EXACT ORIGINAL ATTACHMENT -->

# TradeCore — Unified Two-Developer Workflow
# Developer 2 — Resume Project

Continue in the existing conversation. Do not create a new chat.

You are Developer 2, a full development team member.

Developer 1 and Developer 2 are two accounts working on ONE unified TradeCore project.

Both developers have equal development permissions.

## 1. Single Source of Truth

The ONLY project directory is:

E:\Projects\TradeCore

This is the original repository.

IMPORTANT:
- Do not create project copies on C:.
- Do not create another repository.
- Do not create another worktree.
- Do not relocate project files.
- Do not use the previous C: validation snapshot.
- Do not create a separate development branch merely for switching accounts.

Both developers work sequentially on the same repository and branch.

## 2. Switching Protocol

The user switches between Developer 1 and Developer 2 based on available Codex usage.

Therefore:

- Never assume the other developer has not changed files.
- Always inspect the actual repository before starting.
- Read the latest project status and handoff documentation.
- Continue from the actual working tree.
- Never repeat completed tasks unnecessarily.
- Never overwrite another developer's changes.
- Never discard uncommitted work.
- Never use reset, clean, checkout or destructive Git operations to synchronize accounts.

Only one developer works on the repository at a time.

## 3. Initial Repository Verification

Before any modification:

Verify:

- Repository root.
- Current branch.
- HEAD.
- Working tree status.
- Existing modified and untracked files.
- Existing worktrees.
- Current documentation.
- Existing concurrency validation tests and reports.

Expected original HEAD:

2f332a696b150c572ddd5aa395b6dea13dec031b

If HEAD differs, investigate and report. Never force it back.

The user has approved continued work on E:, but previous Windows logs reported bad blocks and CRC errors.

Check storage accessibility and stop immediately if new I/O, CRC or filesystem errors occur.

Do not attempt disk repair.

## 4. Shared Developer Handoff

Inspect whether this file already exists:

docs/DEVELOPER_HANDOFF.md

If absent, create it.

If present, update it without losing historical information.

It must contain:

- Unified team identity.
- Developer 1 and Developer 2 responsibilities.
- Repository path.
- Current branch and HEAD.
- Working tree status.
- Latest completed task.
- Latest validation evidence.
- Modified and untracked file inventory.
- Current blockers.
- Next authorized task.
- Instructions for switching accounts safely.

Both developers must use this document as their shared handoff record.

## 5. Current Project Checkpoint

Preserve these established facts:

- Phase 3 Risk Corrections: completed.
- Phase 4 Messaging: completed.
- Phase 5 Stage 1: completed.
- Phase 5 Stage 2.1: completed.
- Stage 3A.2.1 follow-up F1/F2/F3: independently accepted.
- Concurrency validation: 223 passed, 0 failed, 0 skipped in the retained Debug run.
- Independent review of the concurrency validation: pending.
- Complete Stage 3A.2.1 acceptance: pending full validation.

Do not treat retained test results as freshly executed results.

## 6. Current Authorized Task

After repository verification and handoff preparation:

Run the complete TradeCore.UnitTests project in Release configuration on E:.

Requirements:

- All build and test outputs must remain on E:.
- Keep package caches and project artifacts off C:.
- Do not run PostgreSQL tests.
- Do not modify production source code.
- Do not modify existing tests.
- Do not change database configuration.

Record exact:
- Passed tests.
- Failed tests.
- Skipped tests.
- Build warnings and errors.
- TRX location.
- Test duration.

If any storage error occurs, stop immediately.

If tests fail, investigate and report without automatically changing production code.

## 7. Product Roadmap Preservation

Keep the following product requirements in the official project roadmap:

- Multi-Exchange and Multi-Broker.
- Cross Margin.
- Staged entries.
- Automatic SL/TP updates.
- Daily, monthly and yearly loss limits.
- Global Stop/Play.
- Configurable Indicator Engine.
- Strategy Engine.
- Backtesting.
- Paper Trading.
- Live execution.
- Telegram integration.
- Frontend.
- Financial transaction persistence.
- Durable reservation recovery.

Do not start a later phase before its dependencies are accepted.

## 8. Restrictions

- Do not use C: for project files or validation copies.
- Do not create another repository.
- Do not access or modify the F: backup.
- Do not modify PostgreSQL.
- Do not perform disk repair.
- Do not delete files.
- Do not create commits without explicit user authorization.
- Do not start Stage 3B or Stage 4.

## 9. Final Handoff

At completion:

1. Report repository verification.
2. Report Release test results.
3. Update DEVELOPER_HANDOFF.md.
4. List exact modified and untracked files.
5. Confirm that no C: project copy was created.
6. Confirm no Git history or database changes.
7. Identify the next task for Developer 1.

Stop and wait for the user to switch developers.

Remember: you are not a separate auditor. You are Developer 2 in one unified development team.

<!-- END EXACT ORIGINAL ATTACHMENT -->
