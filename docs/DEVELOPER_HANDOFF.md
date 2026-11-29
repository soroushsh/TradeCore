## Documentation synchronization — 2026-11-29 (current authority)

**DOCUMENTATION SYNCHRONIZED — NO IMPLEMENTATION OR NEW ACCEPTANCE PERFORMED.**

Owner authority: documentation-only assignment 5e763119-fbdd-4fb7-952b-06b0d2679eb5. Active repository **E:\Development\TradeCore**, **main**, HEAD **e4a52f8c3658d695412f7fb11c3c91764a51df6e**. Two interchangeable Codex instances work sequentially as one team. [Exact agreement](SHARED_DEVELOPMENT_AGREEMENT_ARCHIVE.md), [master specification](TRADECORE_MASTER_SPECIFICATION_ARCHIVE.md) and [recorded amendments](../TRADECORE_HANDOVER_CODEX_02.md) are preserved; no agreement is rewritten.

**F1/F2 REMEDIATION COMPLETE — PENDING INDEPENDENT REVIEW.** Prior **REQUEST CHANGES** remains the independent verdict pending separately authorized nonauthor review. [Original P2 review](PHASE5_STAGE3B_P2_INDEPENDENT_REVIEW.md) and [subsequent F1/F2 review](PHASE5_STAGE3B_F1F2_INDEPENDENT_REVIEW.md) are archived verbatim. Earlier findings describe earlier checkpoints; [P2](PHASE5_STAGE3B_P2_REMEDIATION.md) and [F1/F2](PHASE5_STAGE3B_F1F2_REMEDIATION.md) reports record remediation, not acceptance.

Latest retained baseline: **1,448 Debug / 1,448 Release unit passes**, zero failed/skipped, identical IDs, all 1,411 prior IDs retained plus 37. Focused 37 and reservation 126 overlap the full suite. Nothing was rerun. Evidence: bin/Stage3BF1F2-20261129; earlier bin/Stage3BP2-20261129T1741Z and bin/Stage3BOffline-20261129 remain retained.

**Stage 3A.2.1 is recorded accepted** by [Owner/Technical Lead closure](PHASE5_STAGE3A21_ACCEPTANCE_REVIEW.md), only for the isolated read-only provider. Retained 1,322 Debug/Release unit and 283 unique native passes overlap earlier evidence. Optional citext, actual unknown-OID delivery, five installed-ledger exclusions (31 total native discovery exclusions), interrupted manifest sealing, physical/account-wide capacity, runtime identity/browser and independent backup limitations remain. The separate original final-provider acceptance report is not supplied as a repository artifact; owner-recognized verdict is preserved without inventing its text or identity. No writer/SaveChanges or financial persistence approval follows.

The complete [remaining-work assessment](PHASE5_REMAINING_WORK_ASSESSMENT.md) and [design preparation](PHASE5_STAGE3B_DESIGN_PREPARATION.md) are now archived. [Pending D01–D12 register](PHASE5_STAGE3B_PENDING_DECISIONS.md) preserves approved portions and **PROPOSED — PENDING OWNER APPROVAL** details: retry budgets, RPO/RTO, exact 32-table schema, 46-column compatibility, transaction/lock order, roles and all A01–A22. No new policy is approved.

Bounded E: continuation only; System baseline **179564**, historical bad-block records **179560/179561** retained. Maintain C: >=5 GiB plus applicable allowance (256 MiB checked conservatively here); stop on new relevant storage/I/O errors. Disk reliability and independent backup/restore assurance remain uncertified. No general storage investigation is reopened.

Phase 5 remains incomplete. **Next recommended separately authorized action: fresh nonauthor F1/F2 acceptance review.** No implementation, new acceptance, builds/tests, DB/credential access, permission/migration changes, installs, Git staging/commit/reset/cleanup, historical repository access, trading or later-stage progression. See [full synchronization/preservation record](DOCUMENTATION_SYNCHRONIZATION_20261129.md).

### Shared recovery and switching checklist

Read this block, status, roadmap and decisions; then the complete assessment/design archives, pending register, original reviews and latest remediation report. Agreement/master are repository-local archives; exact clarification and source-labelled amendments remain in TRADECORE_HANDOVER_CODEX_02.md §3. Neither instance has permanent implementation/review priority.

Inspect actual root/branch/HEAD/status/staging/worktrees/storage. Entry: **9 modified tracked / 30 untracked / 0 staged / 1 worktree / 265 project files**. This task adds eight Markdown files only; expected final **9 / 38 / 0 / 1 / 273**. Synchronization record gives exact inventory/hashes. Preserve incoming work; no reset/clean/checkout/stash for account switching.

Evidence roots: bin/Stage3BF1F2-20261129, bin/Stage3BP2-20261129T1741Z, bin/Stage3BOffline-20261129, bin/Aud01-20261129, bin/PostAud01Native-20261129-8a43 and bin/Stage3A21EvidenceCheck-20261129-dcd67632. Older report locations are evidence references, not authorization for historical repository/backup access. Source/artifact hashes establish limited local consistency, not independent durability or immutable historical attestation.

Reviewer must disclose contribution-specific independence; the latest author cannot accept its own remediation/tests/evidence. After separately authorized review, remaining conformance, schema/security, persistence, recovery, independent reservation acceptance, exact finance and paper acceptance follow roadmap dependencies. No pending owner choice is defaulted.

Mandatory safety: no source/config/SQL changes, DB/credentials/permissions/migrations, builds/tests, installs/Docker/Redis/RabbitMQ, Git staging/commit/reset/cleanup, historical access, deletion/repair or trades in this task. Preserve live disabled, paper-first scope, owned queries/logic, exact arithmetic, independent parser/messaging, corrected RiskCalculator and completed Phase 4. Stop after documentation delivery; next scope requires separate authorization.

---

The complete pre-synchronization document follows unchanged. Current authority above supersedes only conflicting status/next-task labels; all historical milestones and decisions remain preserved.

# Unified TradeCore developer handoff

## Stage 3B F1/F2 remediation completed — 2026-11-29; independent review next

**F1/F2 REMEDIATION COMPLETE — PENDING INDEPENDENT REVIEW.** Owner assignment 6e53099c authorizes only the latest F1/F2 corrections and offline evidence. See [full F1/F2 report](PHASE5_STAGE3B_F1F2_REMEDIATION.md). Previous REQUEST CHANGES remains the acceptance checkpoint; this is no self-acceptance or later-stage authorization. This assistant implemented the correction/tests/validation/report and cannot serve as its independent accepter.

F1: all transaction lifecycle checks, coherent snapshots and synthetic/fact writes serialize under backing.Gate. Active -> Staging -> Active/Faulted; Active -> Validating -> Committed/Aborted; Active/Faulted -> RolledBack; Faulted Commit returns false and closes Aborted. Closed/phase reentry rejects before mutation. Publication owns fresh dictionary copies, completes callbacks/allocations before replacement, and repeats CAS/fence checks. Resolve observers are post-snapshot test hooks; later staging revalidates. Callbacks must be synchronous/bounded/side-effect-free and must not wait for work needing the held gate. This remains an offline simulation.

F2: raw prepared construction is private; the sole factory derives payload through the unchanged exact evaluator. Independent staging revalidation and reflection defenses remain. Accounting-domain equality/lifetime binding, accepted arithmetic/provider, both earlier reservation test files and deferred financial/product requirements are unchanged.

Actual deterministic pre-fix reproduction: 0 passed / 3 expected failed / 0 skipped (Stage after Commit, Commit after Rollback, nonprivate constructor). Final focused Debug 37/0/0; all reservations Debug 126/0/0; complete Debug/Release each 1,448/0/0 with identical IDs, all 1,411 retained, 37 new and zero missing. Four successful builds: reproduction clean; initial corrected Debug one nullable warning, corrected; final Debug and Release zero warnings/errors. Initial 34-case passing focus retained as superseded. No corrected test/build failure.

Evidence: E:\Development\TradeCore\bin\Stage3BF1F2-20261129. Preserved 263 entry project files, 928 artifacts (105,222,341 bytes), 264 instrumented reproduction sources, 2,566 prior evidence files and 257 unrelated project files. All historical document tails preserved; domain contract and moved evaluator checked unchanged. Pre-fix linkage 8 pairs/151 source occurrences/2 SDK-virtual exclusions; final 16 pairs/302 occurrences/4 exclusions. Commands/TRX/IDs/logs/source snapshots/manifests retained.

Storage baseline 179564 preserves historical Event 7 records 179560/179561. No new relevant storage errors observed; sampled C: remains above 5 GiB plus 256 MiB allowance. Exact final observations are in storage-summary.json. Disk/independent backups remain uncertified. Expected final inventory: main/e4a52f8, nine modified tracked / 30 untracked / zero staged / one worktree / 265 project files. Only two incoming code files, one new regression file, four additive shared-document changes and the new report changed.

No production integration/persistence/transaction manager, PostgreSQL/integration/API/browser execution, credential/permission/migration changes, installs, Git mutations/commit/push, deletion/repair, historical repository access, trading or later-stage progression. Phase 5 remains incomplete. **Next only after separate authorization: fresh nonauthor F1/F2 acceptance review. Stop here.**

## Stage 3B F1/F2 remediation — deterministic reproduction milestone, 2026-11-29

Owner assignment 6e53099c authorizes only F1 lifecycle closure, F2 validation-controlled construction, deterministic offline regressions and bounded validation. Entry main/e4a52f8 matches nine modified tracked / 28 untracked / zero staged / one worktree / 263 project files. Agreement unchanged; bounded E: continuation remains permitted under stop-on-new-error, C: >=5 GiB plus 256 MiB allowance. Baseline System record 179564; historical disk Event 7 records 179560/179561 retained. Disk and independent backups remain uncertified.

Preserved entry sources/artifacts and both earlier Stage 3B evidence roots under bin/Stage3BF1F2-20261129. Added observer-only pre-lock hooks without changing old lifecycle logic. Fresh reproduction Debug build zero warnings/errors; focused tests 0 passed / 3 expected failures / 0 skipped: Stage mutated published state after Commit, Commit published after Rollback, and raw constructor was nonprivate. Raw TRX/logs and instrumented source/DLL/PDB snapshots retained. Correction and final validation remain in progress; no self-acceptance or later-stage authority.

## Stage 3B P2 remediation completed — 2026-11-29; independent review next

**REMEDIATION COMPLETE — PENDING INDEPENDENT REVIEW.** Owner assignment 5256ec8b authorizes this bounded correction only. See [targeted P2 remediation report](PHASE5_STAGE3B_P2_REMEDIATION.md) for exact commands, files, gate decision, designs, evidence and limitations. Previous REQUEST CHANGES requires fresh nonauthor review; this is no acceptance or subsequent-stage authorization.

P2-01: public forgeable prepared record replaced by a sealed class with internal construction/get-only fields; Stage recomputes and binds previous/request/next/delta/domain/version/fence before provisional mutation. Caller retains all commit authority. P2-02: immutable aggregate accounting domain uses exact profile ID/version/hash equality across all four dimensions; distinct epochs may share the same triple, any profile component difference rejects. No conversions or physical certification. Existing fixtures explicitly name their compatible profile; all prior test identities/assertions remain.

Retained pre-fix counterexamples: 0 passed / 2 expected failed / 0 skipped (availability 100 became 200 under forged +100; different profile wrongly admitted). Corrected targeted Debug **89/0/0**; complete Debug and Release each **1,411/0/0**, identical runtime IDs, all **1,372** baseline IDs retained, **39 new / zero missing**. Three builds all zero warnings/errors. Offline failures after state/receipt/availability mutation and a second participant's prepublication failure abort the entire caller, preserve balances/state/receipts, and permit fresh retry/receipt-first replay. No PostgreSQL durability/isolation/rollback claim.

Evidence: E:\Development\TradeCore\bin\Stage3BP2-20261129T1741Z. Preserved 261 entry source files, 928 entry artifacts (105,108,213 bytes), pre-fix source/binaries/TRXs, 990 earlier evidence files unchanged, 254 unrelated project files byte-preserved and all historical document tails preserved. Final linkage verifies 16 DLL/PDB pairs / 300 repository source occurrences / four external-virtual exclusions. Exact old/new/passed/failed/skipped runtime identities and manifests retained.

Shared agreement unchanged; explicit continuation permits this scope under stop-on-new-error and C: >=5 GiB rules. Fresh baseline record 179562 retains historical November 29 bad-block records 179560/179561. No new matching storage errors observed; sampled C: remained above 5 GiB plus invocation allowance. Disk health/independent backup remain uncertified. Final storage samples are in the evidence summary.

Final expected working tree: main/e4a52f8c3658d695412f7fb11c3c91764a51df6e, nine modified tracked / 28 untracked / zero staged / one worktree, 263 project files. Only three incoming reservation source/test files, one new regression file, four additive shared-document updates and the new report changed. Preserve all other incoming work and evidence. No integration/DB/credentials, installs, Git mutations/commit/push, cleanup/repair, historical access, trading, production persistence, Stage 4 or Phase 6+. Financial/product requirements and all existing security/durability/physical/backup gates remain. **Next: fresh independent review only after authorization. Stop here.**


## Stage 3B P2 remediation — reproduction milestone, 2026-11-29

Owner assignment 5256ec8b authorizes only P2-01/P2-02 and offline failure regressions. Active E: main/HEAD and incoming nine modified tracked / 26 untracked / zero staged / one worktree match the checkpoint. Shared agreement continuation is permitted: current explicit direction accepts the known storage context; no verified-backup precondition for this scope was found. Stop-on-new-storage-error, preserved evidence and C: >=5 GiB remain mandatory. Baseline System record 179562; historical disk Event 7 records 179560/179561 retained. Backup/disk health are not certified.

Both defects reproduced before correction: focused Debug 0 passed / 2 failed / 0 skipped, as expected; forged grant 10 with +100 delta published availability 200, and a different profile was admitted. Reproduction build zero warnings/errors. Source, binaries, TRX/logs and entry preservation retained under bin/Stage3BP2-20261129T1741Z. Remediation/validation in progress; no acceptance or subsequent-stage authority.


## Final parent-gate correction and validation — 2026-11-29 (current result)

Final inspection corrected one new-slice guard: parent headroom constrains **new admission only**, so a caller's tightened current parent limit cannot deny existing consumption or an otherwise authorized unused release. Added two deterministic cases; existing immutable epoch/protected-release/ownership checks remain. New growth still rejects insufficient parent headroom and no automatic recycling is allowed.

**Final results supersede the earlier 48/1,370 checkpoint below:** **50 targeted Debug passes; complete Debug and Release each 1,372 passed / 0 failed / 0 skipped**, identical IDs and all prior 1,322 retained. Six unit-project dependency builds in total: initial Debug two analyzer warnings, all five subsequent builds zero warnings/errors; no build/test failed. No integration/DB/browser execution. Final labels: parent-gate-debug-build, targeted-debug-parent-gate, complete-debug-parent-gate, parent-gate-release-build, complete-release-parent-gate. Exact arguments and all previous passing logs/TRXs are preserved, not overwritten.

Current source/binary evidence: **final-artifacts-v2**, **source-linkage-summary-v2.json**, **source-linkage-documents-v2.json**, **validation-summary-v2.json**, **test-summary-v2.json**, **final-source-manifest-v2.json** under E:\Development\TradeCore\bin\Stage3BOffline-20261129. Portable-PDB/CodeView verification again matches **16 DLL/PDB pairs and 298 repository source occurrences**, with the same four external/virtual exclusions. Reproducible verifier: verify-final.ps1. Earlier artifacts/linkage remain retained; prior-sources-48 contains the three earlier source versions reconstructed from this task's deliberate patch and verified exactly against their preserved PDB checksums, with its own manifest.

The implemented scope is still one new pure application file and two new test files, plus the report and seven additive project-document edits. Final inventory remains **nine modified tracked / 26 untracked / zero staged / one worktree**, unchanged main/HEAD. No accepted provider/arithmetic or pre-existing test/configuration source changed. Current result is **OFFLINE VALIDATED, INDEPENDENT REVIEW PENDING**, not self-acceptance or durable financial acceptance.

No new policy/default, production persistence, permissions/DB/credentials, API/exchange operation, integration, Stage 4/Phase 6+, install, commit/push, deletion or repair. The next action requires nonauthor review and explicit follow-up authorization; stop here after final evidence/inventory checks.

## Stage 3B first offline contracts implemented and validated — 2026-11-29; independent review pending

Owner approval/defaults, high-level D01–D12 and PR-16 are recorded in the additive sections below and product/Stage 3B records. New scope/report: [PHASE5_STAGE3B_OFFLINE_CONTRACTS.md](PHASE5_STAGE3B_OFFLINE_CONTRACTS.md). **No self-acceptance or production Stage 3B/Phase 5 approval.**

Added one pure application file, ReservationParticipation.cs, and two test files, OfflineReservationTransaction.cs / ReservationParticipationTests.cs. Contracts cover owned account/source/parent/stage/instrument identity, immutable epoch/profile identity, distinct exact margin/risk/logical/protected amounts, caller-owned resolve/stage without autonomous commit, receipt-first replay, expected versions/opaque heads, writer fencing, account and parent headroom, conservative unused-release rules and aggregate admission extension scope. Test-only authority enforces duplicate/parent/stage/ONE-WAY bindings and simulated whole-caller publication/CAS. Unsupported growth/epoch replacement and Hedge remain explicit; no physical/certification or financial persistence claim.

Actual final validation: **48 targeted Debug passes; complete Debug 1,370 / 0 / 0 and Release 1,370 / 0 / 0**, identical IDs, all prior 1,322 retained, zero exclusions. Four unit-project dependency builds succeeded: initial Debug two analyzer warnings; all three later builds zero warnings/errors. Initial targeted 46/0/0 precedes two added cases; retained, not summed with final selections. No build/test failure. No integration/PostgreSQL/browser tests or API startup.

Evidence: **E:\Development\TradeCore\bin\Stage3BOffline-20261129** — exact commands/environment guard, logs/TRXs, entry source inventory, 840 preserved pre-build artifacts, final Debug/Release artifact copies, test-ID comparison, source/checksum inventories and final working-tree record. **16 DLL/PDB pairs, 298 repository source-document matches; four external/virtual exclusions** explicitly recorded. No restore/dependency download; task-only empty APPDATA prevents configuration-provider tests accessing real User Secrets. C: remained above 5 GiB plus invocation allowance; no matching new storage events observed. Independent backup remains unresolved.

Final expected inventory **nine modified tracked / 26 untracked files / zero staged / one worktree**, unchanged main/e4a52f8c3658d695412f7fb11c3c91764a51df6e. Only seven pre-existing documentation files were edited additively; all 250 other incoming project files, including accepted arithmetic/provider, earlier tests and local configuration, remain byte-preserved. Four new paths: one application source, two tests and the implementation report. No existing source/test/project/configuration edits; no schema/DB/credential/permission change, exchange/broker operations, external ingestion, install, commit/push, delete or repair.

**Next:** nonauthor review of trust/ownership, receipt-before-CAS, no autonomous commit, conservation and no parent recycling, protected release, duplicate/ONE-WAY/fence/aggregate semantics, test-double limitations and linked evidence. Production durable transaction/ledger/recovery, certified successor, real multi-scope finance/permissions/PostgreSQL acceptance remain blockers. D10 accounting details, resource/retry/RPO/witness/collateral/liquidation algorithms remain unresolved. No automatic subsequent slice, Stage 4 or Phase 6+. Stop after this authorized slice and validation.


### Final working-tree inventory for the offline slice

```text
 M docs/DECISIONS.md
 M docs/DEVELOPER_HANDOFF.md
 M docs/PROJECT_STATUS.md
 M docs/ROADMAP.md
 M src/TradeCore.Api/Properties/launchSettings.json
 M src/TradeCore.Api/TradeCore.Api.csproj.user
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs
 M tests/Shared/ExactTextObservationReader.cs
?? MEE_PROJECT_HANDOVER.md
?? TRADECORE_HANDOVER_CODEX_02.md
?? docs/PHASE5_STAGE3A21_ACCEPTANCE_REVIEW.md
?? docs/PHASE5_STAGE3A21_AUD01_PARAMETER_REMEDIATION.md
?? docs/PHASE5_STAGE3A21_FINAL_NATIVE_REVALIDATION.md
?? docs/PHASE5_STAGE3A21_FINAL_PROVIDER_ACCEPTANCE_PLAN.md
?? docs/PHASE5_STAGE3A21_POSTGRESQL_VALIDATION.md
?? docs/PHASE5_STAGE3A21_POST_AUD01_NATIVE_REVALIDATION.md
?? docs/PHASE5_STAGE3A21_TYPMOD_REMEDIATION.md
?? docs/PHASE5_STAGE3B_ARCHITECTURE_DRAFT.md
?? docs/PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md
?? docs/PHASE5_STAGE3B_DECISION_PACKAGE.md
?? docs/PHASE5_STAGE3B_OFFLINE_CONTRACTS.md
?? docs/PRODUCT_REQUIREMENTS_ADDENDUM.md
?? src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs
?? tests/TradeCore.IntegrationTests/ExactProviderAcceptanceSupport.cs
?? tests/TradeCore.IntegrationTests/ExactProviderAdditionalAcceptanceTests.cs
?? tests/TradeCore.IntegrationTests/ExactProviderAud01NativeTests.cs
?? tests/TradeCore.IntegrationTests/ExactProviderNativeTextAcceptanceTests.cs
?? tests/TradeCore.IntegrationTests/ExactProviderReaderLifecycleAcceptanceTests.cs
?? tests/TradeCore.IntegrationTests/ExactProviderTypmodPostgresTests.cs
?? tests/TradeCore.UnitTests/ExactProviderAllowlistAcceptanceTests.cs
?? tests/TradeCore.UnitTests/ExactProviderParameterTests.cs
?? tests/TradeCore.UnitTests/ExactProviderTypmodTests.cs
?? tests/TradeCore.UnitTests/OfflineReservationTransaction.cs
?? tests/TradeCore.UnitTests/ReservationParticipationTests.cs
```

## Owner design approval and first offline Stage 3B slice — 2026-11-29

Authority: Owner attachment `cc2dffaf-2d51-45bf-91e5-d9e4923ba3db/Pasted text.txt`. This additive approval supersedes earlier unapproved labels **only for the following explicit defaults/high-level policies**. Preserve all historical content, PR-01–PR-15, master/shared contracts, accepted exact arithmetic/provider boundaries and security invariants. High-level approval supplies no unspecified algorithm, financial model, numeric ceiling, runtime permission or production acceptance.

**Approved defaults:** Follow Signal; missing mode Isolated; unsupported mode reject and notify; leverage per approved user/channel policy (no new precedence); entry stages follow signal subject to user configuration; increasing default allocation, **two-stage 30/70**, **three-stage 20/30/50**, with decreasing/equal/custom supported; monetary risk primary, one parent budget; expiration **30 minutes from validated signal receipt without automatic extension**; cancel only confirmed unfilled remainder and preserve filled exposure/protection. User sets minimum Reward:Risk; prices resolve automatically; configured percentage SL/TP fallback only for corresponding missing values. Momentum targets, break-even protection and Trailing Stop are optional configurable capabilities, not approved algorithms/parameters. No new percentages, N-stage curves or limit defaults.

| ID | Approved direction | Still unspecified / not implemented |
|---|---|---|
| D01 | Configurable minutes; 30 default; validated signal receipt; no automatic extension | Detailed receipt validation, clock/deadline races and nonautomatic revision options |
| D02 | Cancel confirmed unfilled remainder; preserve fills/fees/protection/history | Buffer/residual/external cancellation integration |
| D03 | Retain dependent protected-close obligations; proven successor and atomic replacement | Physical provisioning, certification/replacement implementation |
| D04 | Exact economics/certified domains; never clamp observations or invent settlement | Domain values and out-of-domain supported path |
| D05 | Separately certified authorized reducing-only emergency workflows; deficit policy retained | Trigger/procedure/certification algorithms |
| D06 | Bounded classified whole-transaction retry, original identity/unknown-outcome resolution | Count/time/backoff budgets |
| D07 | Venue-aware isolated/cross with owned groups/no double pledge | Collateral eligibility, maintenance/liquidation and pooled settlement |
| D08 | ONE-WAY V1; explicit future hedge/leg boundary | Hedge execution/mode change not authorized |
| D09 | One budget across filled/pending/UNKNOWN; allocation/revalidation; no multiplication/recycling | Detailed trigger/reallocation/rounding/model rules |
| D10 | All six period gates; default block growth, cancel unfilled entries, retain effective protection; explicitly authorized optional closing | Net realized economic PNL incl fees/funding/swap is **proposed primary technical contract**, marked alternatives retained; currency/calendar/residual/reset unresolved |
| D11 | Stop blocks growth, preserves valid reductions/protection; Play removes only authorized causes and rechecks | Detailed scope/permissions/queue behavior |
| D12 | Committed authority, receipt-first replay, immutable history, stale-writer fence, controlled recovery | Restore/RPO/witness/independent anti-rollback mechanism |

D10 cancellation remains requested until confirmed; UNKNOWN obligations remain reserved. Optional position-closing requires explicit authorization, not default liquidation. No default numerical position/directional/aggregate limits, retry budgets, certified market bounds, recovery RPO or witness is invented.

**PR-16:** concurrent independent signals/parents/positions across instruments and owned exchange/broker accounts; LONG_ONLY / SHORT_ONLY / BOTH restrict **new exposure only**. Include pending and UNKNOWN commitments in individual/aggregate monetary risk, margin, collateral, capacity and periodic gates. Limits are configurable by positions/direction/instrument/channel/strategy/account/venue without invented values. Prevent duplicate signals, conflicting protection, double pledge and budget multiplication; never automatically merge unrelated parents. ONE-WAY permits opposite directions on different instruments. Same-instrument opposing legs need future supported Hedge Mode; same-instrument unrelated ONE-WAY parents are rejected/deferred until attribution/conflict policy is reviewed. No active mode switch.

**Current authorization:** a small pure application contract/lifecycle slice plus deterministic offline transaction doubles/tests using installed dependencies and no restore. Caller owns transaction/commit; participant may resolve/stage only; preserve owned identity, immutable profile/epoch, receipt-first replay, expected version/head/fencing, distinct margin/risk/logical/protected amounts and aggregate extension boundaries. Unsupported growth/replacement/financial models stay explicit. No persistent provider, schema/DB/credential/permission access, API/exchange operations, Cross settlement, Hedge, Forex, signal integrations, algorithms, Stage 4/Phase 6+, installs, commit/push, deletion or repair. No self-acceptance. See [offline implementation report](PHASE5_STAGE3B_OFFLINE_CONTRACTS.md) for final scope/evidence once completed. Stop after authorized validation for independent review.

## PR-11 primary minimum-filter clarification recorded — 2026-11-29

Authority: Project Owner's “PR-11 Reward-to-Risk Filter Clarification”. **Confirmed primary automatic filter: user configures only the minimum acceptable Reward:Risk ratio.** Entry/SL/TP/stage facts come automatically from authorized Telegram, indicators, Strategy Engine, external providers and licensed API/webhook signals. No mandatory manual per-signal price input. Apply only previously approved corresponding missing-SL/TP percentage fallbacks; resolve trusted effective venue-rounded facts/specifications, calculate exact cost-aware ratio, reject below minimum and record ratio/reason. Equality passes only the ratio gate: at 3:1 minimum, 4:1 and 3:1 pass, 2:1 rejects. All remaining mandatory admission checks still apply.

Exact-target-with-tolerance and range modes are **optional unapproved alternatives**, not confirmed requirements. Earlier contrary descriptions remain historical and are explicitly superseded by the new addenda. Below-minimum manual-review override is not permitted by this confirmed flow. Multi-target/multi-stage calculation basis, weighted-net recommendation, scope precedence and other unresolved architecture policies remain for review. No default minimum is chosen. Valid protective/reducing exits remain unaffected.

Updated additively: [PR-11 product clarification](PRODUCT_REQUIREMENTS_ADDENDUM.md), [decision/configuration correction](PHASE5_STAGE3B_DECISION_PACKAGE.md), [automatic-flow architecture clarification](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md), plus PROJECT_STATUS.md, ROADMAP.md, DECISIONS.md and DEVELOPER_HANDOFF.md. Preserve all other requirements/approvals, D01's confirmed 30-minute default, PR-12–PR-15, financial invariants and historical documents. No new D identifier, phase allocation or later implementation authorization.

Verified active E:\Development\TradeCore / main / e4a52f8c3658d695412f7fb11c3c91764a51df6e; incoming nine modified tracked / 22 untracked / one worktree / zero staged. Entry inventory 257 project files; C: free 6,318,497,792 bytes (>5 GiB); no new matching storage events observed before writing. Seven existing Markdown documents updated only; source/tests/configuration and other incoming work preserved.

No production code/tests, builds/tests, database/credential access, migrations/permissions, external-service access, installations, commits/pushes, deletion or Stage 3B implementation occurred. Provider/Phase 5/durable persistence/recovery/runtime/browser/physical capacity/backup limits remain unchanged. **Stop after recording; manual review remains the next gate.**

## PR-11–PR-15 recorded — 2026-11-29; documentation only

Authority: Project Owner attachment `8f2d1422-d3e5-445d-8027-4d5e11160da0/Pasted text.txt`, “Additional Product Requirements PR-11 Through PR-15”. Added confirmed requirements to [PRODUCT_REQUIREMENTS_ADDENDUM.md](PRODUCT_REQUIREMENTS_ADDENDUM.md): PR-11 configurable exact **Reward:Risk** admission filters; PR-12 **TradeCore Discover**; PR-13 legitimate external-source research/eligibility and authorized integration boundaries; PR-14 independent provider analytics/ranking with separated evidence classes; PR-15 unified applicable admission for all origins. PR-01–PR-10, shared contracts, financial/security invariants and existing Stage 3B records are preserved.

[Decision package](PHASE5_STAGE3B_DECISION_PACKAGE.md) maps dependencies to existing D01–D12 without adding identifiers or approving unresolved policies. [Architecture proposal](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md) adds conceptual exact ratio/scenario contracts, action-specific source-permission registry, Discover/analytics boundaries, evidence/bias controls and common admission. Weighted net planned reward / total modeled risk is recommended for Owner review, **not an approved default**. Filter thresholds/tolerance/basis/horizon/failure/precedence and ranking methodology/weights/samples/windows/risk adjustments remain unresolved. Rankings/popularity/subscriptions cannot override source rights, financial risk or mandatory safety/security. Valid protective/reducing exits cannot be blocked by the ratio filter.

Source names in PR-13 are future research candidates only, not licensed/enabled integrations. Owner-supplied TradingView/Telegram restrictions are recorded as eligibility requirements; no current terms/API/access/licensing claims were independently verified. No external-service access or research occurred. Public content and webhook availability do not grant collection/processing/commercial redistribution/automated-execution rights; unsupported/unlicensed integrations remain disabled.

D01's **30-minute minute-configurable expiration default** stays confirmed; deadline/reference/manual-delay/precedence choices remain unresolved. Per-signal margin choices and increasing/decreasing/equal/custom allocation remain requirements; previous proposed mode defaults, allocation basis/presets and reallocation are not approved. Existing provider closure limitations, permission freeze, runtime/browser, exact persistence/durable recovery, physical/account capacity and independent-backup gates remain. Complete Phase 5 is pending; no arbitrary phase/date or expanded linear-USDT acceptance is assigned.

Verified E:\Development\TradeCore / main / e4a52f8c3658d695412f7fb11c3c91764a51df6e; nine modified tracked / 22 untracked / one worktree / zero staged incoming files. Entry inventory 257 project files; C: observed 6,314,864,640 bytes free (>5 GiB); no new matching storage events observed before documentation writes. This assignment updates seven existing Markdown files only: product addendum, Stage 3B decision/architecture packages and PROJECT_STATUS.md, ROADMAP.md, DECISIONS.md, DEVELOPER_HANDOFF.md. Preserve all historical content and incoming changes.

Next gate: manual Owner review of financial-filter semantics, permission/evidence governance, discovery/subscription behavior, analytics methodology and future bounded scopes. No production/test/configuration changes, executable tests/builds/tests, external research/services/collection/integrations, trading algorithms, credentials/PostgreSQL, permissions/migrations, installations, commits/pushes or deletion are authorized or performed. **Stage 3B production implementation remains unauthorized. Stop for manual review.**

## Owner Stage 3B clarifications recorded — 2026-11-29, revision 2

Authority: Project Owner's “Stage 3B Product Owner Design Clarifications” message. **Confirmed D01 requirement: entry expiration is configurable in minutes; default duration is 30 minutes.** Deadline origin, approval/processing semantics, earlier applicable deadline, optional no-auto-expiry, notifications and scope precedence remain for review. Expiration never silently closes filled positions; confirmed cancellation releases only unused entry commitments. Filled positions retain effective SL/TP and protected-close resources; UNKNOWN cancellation retains required financial obligations.

Product requirements now explicitly include per-signal margin-mode resolution (Follow Signal / Force Isolated / Force Cross with explicit missing-mode fallback, independent user/account/channel settings and capability validation), and increasing/decreasing/equal/custom allocation for single/two/three/N stages. **Proposed defaults only:** Follow Signal; missing-mode Isolated fallback; unsupported-mode reject-and-notify; monetary risk as primary allocation basis. Illustrative 20/30/50 increasing and 50/30/20 decreasing presets are not approved defaults. No silent substitution or active-position margin conversion; no duplicated parent budgets or automatic allocation recycling.

Updated additively: [current D01–D12 register](PHASE5_STAGE3B_DECISION_PACKAGE.md) and [Basic/Advanced configuration proposal](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md). They cover per-field inheritance, candidate precedence models, restrictive constraints, immutable revisions/provenance, effective snapshots, venue-scope conflicts, exact allocation examples and UTC expiration/cancel/fill/recovery behavior. Configuration resolution stays deterministic and independent from parsing. No preference or signal bypasses ownership/risk/capacity/financial/security gates. **D01 is only partially confirmed; other D01–D12 policies remain unresolved as explicitly recorded.**

Checkpoint verified E:\Development\TradeCore / main / e4a52f8c3658d695412f7fb11c3c91764a51df6e; nine modified tracked / 22 untracked / one worktree, zero staged. Entry inventory: 257 tracked/untracked project files; C: observed 6,318,313,472 bytes free (>5 GiB); no new matching storage events observed before writing. This milestone edits six documentation files only: the two Stage 3B packages plus PROJECT_STATUS.md, ROADMAP.md, DECISIONS.md and DEVELOPER_HANDOFF.md. Historical document content, draft, acceptance records, handovers and incoming source/test/configuration work are preserved. Complete Phase 5, runtime/browser, permissions, physical/account capacity, durability and independent-backup limitations remain unchanged.

**Next:** manual design review of proposed defaults, precedence, expiration reference/manual approval/delay rules, allocation/rounding/reallocation and capability-conflict handling, followed only by an explicitly authorized bounded assignment. No implementation, production/test/configuration code changes, executable tests, builds/tests, PostgreSQL/credential access, migrations/permissions, installation, commit/push or later-stage work occurred or is authorized here. No further acceptance is issued.

## Decision package completed — 2026-11-29; manual design review next

Created [PHASE5_STAGE3B_DECISION_PACKAGE.md](PHASE5_STAGE3B_DECISION_PACKAGE.md) and [PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md). D01–D12 each contain all 12 requested review fields. The architecture covers Cross Margin, parent/stage risk with numerical examples, momentum-aware exit alternatives, all six periodic limit requirements, crypto/Forex seams, signal fallback/revision/manual close, exact unified transaction/lock protocol, recovery and dependency-gated acceptance.

**Milestone disposition:** Stage 3A.2.1 closure is recorded under the current Owner/Technical Lead authority; Stage 3B architecture/policies remain proposals. Next authorized interaction is manual review; implementation requires a new explicit bounded assignment. No later phase starts.

Static documentation checks: both new documents' local Markdown links resolve; all 12 decision sections contain 12 numbered review fields. Entry SHA-256 inventory contained 255 tracked/untracked project files; 250 outside the five authorized existing-document edits remained byte-identical, and removing only inserted addenda reconstructs all five original document hashes. This includes unchanged production/tests/configuration, historical handovers, product addendum and Stage 3B draft. Two new Markdown documents bring inventory to 257; final Git state is **nine modified tracked / 22 untracked / one worktree**, unchanged main/HEAD. This is preservation/document validation, not build/test/financial validation. No builds, tests, database/credential or exchange access occurred. C: observed 6,317,805,568 bytes free (>5 GiB); no matching new System storage errors observed in the task monitoring window. Existing disk/backup limitations remain.

### Final working-tree inventory (including preserved incoming work)

Only the five closure records and the two new design documents were changed by this assignment. Entries under src/ and tests/ below were already present and remain byte-identical to entry. No file is staged, committed, deleted or pushed.

```text
 M docs/DECISIONS.md
 M docs/DEVELOPER_HANDOFF.md
 M docs/PROJECT_STATUS.md
 M docs/ROADMAP.md
 M src/TradeCore.Api/Properties/launchSettings.json
 M src/TradeCore.Api/TradeCore.Api.csproj.user
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs
 M tests/Shared/ExactTextObservationReader.cs
?? MEE_PROJECT_HANDOVER.md
?? TRADECORE_HANDOVER_CODEX_02.md
?? docs/PHASE5_STAGE3A21_ACCEPTANCE_REVIEW.md
?? docs/PHASE5_STAGE3A21_AUD01_PARAMETER_REMEDIATION.md
?? docs/PHASE5_STAGE3A21_FINAL_NATIVE_REVALIDATION.md
?? docs/PHASE5_STAGE3A21_FINAL_PROVIDER_ACCEPTANCE_PLAN.md
?? docs/PHASE5_STAGE3A21_POSTGRESQL_VALIDATION.md
?? docs/PHASE5_STAGE3A21_POST_AUD01_NATIVE_REVALIDATION.md
?? docs/PHASE5_STAGE3A21_TYPMOD_REMEDIATION.md
?? docs/PHASE5_STAGE3B_ARCHITECTURE_DRAFT.md
?? docs/PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md
?? docs/PHASE5_STAGE3B_DECISION_PACKAGE.md
?? docs/PRODUCT_REQUIREMENTS_ADDENDUM.md
?? tests/TradeCore.IntegrationTests/ExactProviderAcceptanceSupport.cs
?? tests/TradeCore.IntegrationTests/ExactProviderAdditionalAcceptanceTests.cs
?? tests/TradeCore.IntegrationTests/ExactProviderAud01NativeTests.cs
?? tests/TradeCore.IntegrationTests/ExactProviderNativeTextAcceptanceTests.cs
?? tests/TradeCore.IntegrationTests/ExactProviderReaderLifecycleAcceptanceTests.cs
?? tests/TradeCore.IntegrationTests/ExactProviderTypmodPostgresTests.cs
?? tests/TradeCore.UnitTests/ExactProviderAllowlistAcceptanceTests.cs
?? tests/TradeCore.UnitTests/ExactProviderParameterTests.cs
?? tests/TradeCore.UnitTests/ExactProviderTypmodTests.cs
```

## Stage 3A.2.1 closed; Stage 3B design review prepared — 2026-11-29

**Current authority:** the Project Owner's “Close Stage 3A.2.1 and Prepare Stage 3B Architecture Decision Package” assignment (attachment 9a3d4760-d152-42ee-940d-177e6cb638e5/Pasted text.txt) states that the Technical Lead has reviewed the independent final provider acceptance and recognizes **APPROVE — STAGE 3A.2.1**. Record that recognized verdict; this documentation task issues no new independent audit and repeats no acceptance execution. This dated addendum supersedes earlier complete-provider pending/authorship-blocker labels only for the accepted scope. Their historical reasoning and all prior scoped acceptances remain preserved.

Accepted scope: isolated **read-only exact financial provider**, EF Core **10.0.15**, Npgsql **10.0.4**, PostgreSQL **18.7**. Accepted retained evidence: **1,322 Debug unit passes; 1,322 Release unit passes; 283 unique native PostgreSQL passes, including 57 new AUD-01 native cases; independent AUD-01 offline acceptance; independent final provider acceptance; verified current source-to-artifact linkage**. Counts overlap and are not additive. No build, test, server check or artifact revalidation ran in this closure task. The recognized final acceptance report itself was not supplied as a separate new repository artifact; its verdict/authority comes from the current explicit assignment, not a fabricated report identifier or reviewer identity.

Limits remain binding: optional citext unavailable/unqualified; actual unknown-OID delivery unverified; five installed-ledger cases excluded (31 total discovery exclusions in the retained native selection, including citext and 25 unrelated cases); interrupted final manifest sealing is an evidence limitation; current checksum consistency is not retroactive immutable attestation. Physical and account-wide capacity guarantees are outside provider approval. Production financial persistence and durable reservation recovery are **unimplemented and unaccepted**. Permission freeze, outstanding runtime identity/browser verification, unresolved independent backup assurance and E: storage risk remain. **Complete Phase 5 acceptance is pending.** No provider write/SaveChanges, execution or trading approval follows.

Repository gate matched E:\Development\TradeCore / main / e4a52f8c3658d695412f7fb11c3c91764a51df6e, one registered worktree, nine modified tracked and 20 untracked incoming files. C: entry free 6,318,346,240 bytes (>5 GiB); preserve the floor and stop on new storage/integrity errors. No historical repository/backup access is authorized.

Current deliverables: [D01–D12 decision package](PHASE5_STAGE3B_DECISION_PACKAGE.md) and [architecture proposal](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md). The historical [Stage 3B draft](PHASE5_STAGE3B_ARCHITECTURE_DRAFT.md) remains unchanged. D10 now explicitly includes daily/weekly profit and loss plus monthly/yearly loss, preserving the old register identity. Every new policy/design recommendation remains **PROPOSED, NOT APPROVED**.

**Next gate:** manual Technical Lead/Project Owner design and policy review, then explicit authorization for a bounded implementation slice. Stage 3B production implementation, arithmetic-program Stage 4 and Phase 6/later implementation remain unauthorized. No source/test/configuration changes, executable tests, builds, database/credential access, migrations/permissions, API/exchange operations, installs, deletion, repair, commits or pushes are authorized by this assignment.

## Static evidence reconciliation and product addendum — 2026-11-29; nonauthor review required

Continue exclusively in E:\Development\TradeCore/main/e4a52f8c3658d695412f7fb11c3c91764a51df6e. Owner continuation dcd67632-f219-4bb6-b3e4-432add6b2746 accepts the known November 29 bad blocks and permits scoped filesystem/static/documentation work; it does not certify healthy storage or backup. Stop on later storage/integrity failures and retain C: >=5 GiB. Historical repositories and F: are forbidden in this assignment. No build/test/database/credential access, production/test change, cleanup, commit/push or later-stage work occurred.

PRODUCT_REQUIREMENTS_ADDENDUM.md now records every confirmed PR-01–PR-10 requirement and its unresolved design boundaries. Preserve earlier contracts and independent user/channel settings, risk/protection/ownership rules, venue quantities/notional/fees and Forex financial distinctions. Product scope is approved; policies, architecture, acceptance criteria and phase placement require review. No immediate implementation or change to current Phase 5 linear-USDT scope.

Complete-provider verdict: INSUFFICIENT EVIDENCE. This conversation authored ExactProviderAud01NativeTests.cs, its EF-cloned-parameter correction and latest native evidence. It cannot independently accept that work. Author-performed static checks reconcile 283 unique final passes, zero failures/skips, 31 exclusions, eight final DLL/PDB pairs and 133 matching repository source documents; three external/virtual documents excluded. The initial seven observation failures and initial source/DLL/PDB remain preserved; final assertions target actual EF execution parameters. No fresh native or offline run. Prior independent AUD-01 offline acceptance and other valid scoped acceptances stand.

Read PHASE5_STAGE3A21_ACCEPTANCE_REVIEW.md before attempting final approval. Next task needs a nonauthor with independently attributable coverage of the new tests, correction and evidence plus complete provider composition. Final native inventory sealing was interrupted by the subsequent retirement storage stop; current checks establish present consistency without retroactive attestation. The retirement inventory remains partial and did not resume. Do not access obsolete repositories, delete them or start Stage 3B/Stage 4/Phase 6. Phase 5 remains incomplete; production persistence/durability, runtime security, browser, optional citext/unknown-OID, physical capacity, backup and trading limitations remain.

## Post-AUD-01 native revalidation — 2026-11-29, PASSED; independent acceptance pending

Project Owner authorization bdeab1dd-f63a-4f0c-b3b3-ec766dacf08c explicitly accepts E: storage risk and permits this native validation despite undocumented independent backup assurance. E:\Development\TradeCore is permanently the sole active repository; E:\Projects\TradeCore and C:\Projects\TradeCore are obsolete, never build/test/fallback locations. F: remains prohibited. Only a separate read-only retirement inventory of the two named directories is authorized; no deletion, merge or backup creation follows automatically.

Preserve the prior independent ACCEPT — AUD-01 OFFLINE REMEDIATION. Fresh restricted PostgreSQL 18.7 validation of the revised interceptor: new native 57/0/0, complete existing core 217/0/0, older controls 9/0/0; 283 unique native passes, zero failures/skips after deduplication. Dedicated identity 1/0/0 overlaps older nine. New tests authored by this Codex /root assistant require independent review. Initial 49/7 failures were caller-versus-EF-clone observation errors; failed evidence preserved and assertions retained against actual execution parameters. Three affected Release builds succeeded; initial one analyzer warning, final two zero warnings/errors. No production/existing-test/fixture/dependency changes or offline unit rerun.

Guarded localhost dedicated database/runner, UTF8 and read-only on/on pass unchanged privilege checks; Npgsql ADO/EF 10.0.4.0, EF Core 10.0.15.0. Eight DLL/PDB pairs and 133 repository source documents matched; three external/virtual documents excluded. Discovery 314; 31 not run (five installed-ledger, one absent/unqualified citext, 25 unrelated cases). Actual unknown-OID remains unverified. Existing 251 source files and 83 AUD-01 artifacts preserved; old project outputs snapshotted before rebuilding. All new outputs on E:, C: floor maintained, no new storage errors encountered.

See PHASE5_STAGE3A21_POST_AUD01_NATIVE_REVALIDATION.md; evidence bin/PostAud01Native-20261129-8a43. Next: authorized historical retirement inventory, then independent new-test/evidence review and complete provider acceptance assessment. Complete Stage 3A.2.1 acceptance remains PENDING; Phase 5 incomplete. No DB mutations/security changes, API/trading, cleanup, commit/push, Stage 3B/Stage 4/Phase 6; all runtime/browser/permission/capacity/durability/recovery/backup gates remain.

## AUD-01 remediation handoff — 2026-11-29; STOP after offline validation

Continue only in **E:\Development\TradeCore**, main, HEAD **e4a52f8c3658d695412f7fb11c3c91764a51df6e**; one worktree. Initial 8 tracked modifications/14 untracked paths preserved. Final **9 modified tracked/16 untracked**: this task adds the interceptor modification, ExactProviderParameterTests.cs and PHASE5_STAGE3A21_AUD01_PARAMETER_REMEDIATION.md, and inserts milestone sections in the four existing project records. Both historical handovers, launch/IDE configuration, typmod code and shared observer untouched. Original document bodies byte-preserved; incoming preservation evidence retained.

Original generic/non-generic oversized Bytea cases passed production validation before correction, yielding two expected failing tests. Closed parameter metadata/carrier admission, supported inference pinning and retained metering now pass **94 targeted cases**. Full unfiltered Debug and Release unit projects each **1,322 pass/0 fail/0 skip**, identical IDs/no exclusions. Seven affected-project builds, zero warnings/errors; no full-solution build. Intermediate diagnostic failures retained. Evidence root **E:\Development\TradeCore\bin\Aud01-20261129** contains TRXs/logs, exact commands/environment script, inventories/hash preservation, storage, source snapshots and final DLL/PDB copies.

**REMEDIATED — OFFLINE VALIDATED**, authored by Codex /root in the AUD-01 remediation conversation (request attachment 2986c750-ad08-4eb8-958c-be0bef7283f4); author of production/tests/docs cannot independently accept this work. Next is independently attributable review. Native driver/complete EF/PostgreSQL validation remains unrun here and needs separate explicit authorization. No DB/API/real secrets, restore/download, migration/permissions, commits/pushes, protected repositories/backups, cleanup, trading or later-stage work. C: stayed >5 GiB; output/temp/evidence on E:. Complete provider acceptance pending, Phase 5 incomplete, Stage 3B/Stage 4/Phase 6 unauthorized; existing security/browser/capacity/durable recovery/backup gates preserved. All validation child processes completed before this handoff. Do not blindly resume historical scripts or superseded location instructions below.


## Approved development location change — 2026-11-29, E:\Development\TradeCore active

**Single active development repository: E:\Development\TradeCore.** Both developers work sequentially in this repository. **C:\Projects\TradeCore is now a frozen recovery checkpoint**, not a second active working tree. The legacy E:\Projects\TradeCore remains untouched and must not be used for current work. Use the new absolute working directory explicitly; a chat/app still associated with the legacy folder does not authorize work there. No IDE/app configuration was changed by this migration.

The user explicitly approved returning development to E: while acknowledging the recorded HDD reliability risks, and then selected this new destination to avoid the locked legacy directory. This current location instruction supersedes historical C:-only/no-E:-access working-location directions below; it does not erase the bad-block/CRC history, approve repairs, or authorize access to the legacy repository or F:. E: is on the previously failing physical HDD; current hashes and Git checks do not establish future disk reliability.

Source checkpoint: main, HEAD **e4a52f8c3658d695412f7fb11c3c91764a51df6e**, six modified tracked/twelve untracked files. The prior **323-file manifest** matched the source. Copied **323 files / 4,367,053 bytes**, including all **247** tracked/untracked source/document/configuration files and **76** Git files, into the previously absent destination using create-new copies. All destination SHA-256 values matched before this intentional handoff addition; the source was rehashed unchanged. Source/destination Git integrity passed with the same existing dangling blob, **461 reachable object entries and three refs** matched, HEAD/branch/inventory matched, and all **11 solution projects / 26 project-or-linked-compile references** resolved inside the new repository. No new storage errors appeared through the preactivation checks; final hashes/storage/closure are recorded in the external evidence directory.

Migration evidence: **C:\TradeCore-NewDestinationMigration-20261128T200646Z-c9730af0**. Original source, previous blocked-migration evidence, historical validation directories and both recovery snapshots remain unchanged on C:. Excluded root historical bin evidence, regenerable bin/obj, IDE caches and generated dependencies; no restore/build/test ran. Credentials/User Secrets were not copied into project files or inspected. No database access, configuration/permission changes, Git commits/pushes, forced process termination, deletion or repair. Prior C:-compiled PDBs/TRXs remain historical C: evidence; they do not claim a build or test run at E:. Do not run old orchestration scripts blindly: some hard-code C: as a working/output path.

Only this destination handoff differs intentionally from the frozen SSD source. Its historical content is preserved exactly; before/after hashes and the verified destination difference are in the migration evidence. The same six modified/twelve untracked Git inventory remains, including the existing Stage 3B architecture draft and provider/test changes. Do not infer acceptance from relocation: **Stage 3A.2.1 independent acceptance remains pending; Stage 3B implementation is unauthorized**. Offline settlement's prior scoped acceptance and all financial/security/permission gates remain unchanged; no execution or trading is enabled.

### Proposed manual checkpoint synchronization — not configured or executed

1. Finish the current authorized milestone and quiesce both developers/build/test processes. Keep E: as the sole active source. Check new disk errors and C: space before copying; stop on CRC/I/O/storage failure, never retry damaged reads automatically.
2. Under a separately authorized checkpoint task, create a **new uniquely named** C: checkpoint folder outside C:\Projects\TradeCore and existing recovery/evidence folders. Never merge, mirror, delete, or overwrite an older checkpoint. Budget actual transfer/evidence size above the 5 GiB SSD floor; retain room for OS growth.
3. Record HEAD, branch, complete tracked/untracked inventory and SHA-256 manifest. Copy the complete recoverable Git directory and non-generated working tree, including uncommitted/untracked work, with create-new writes. Exclude secrets and regenerable dependencies/outputs; retain historical evidence separately rather than replacing it. Do not include a build binary as a substitute for source.
4. Independently hash the destination and recheck the source, Git object integrity, refs/HEAD/branch, inventory and project references. Record any exception or mismatch; a failed checkpoint is not a new recovery authority. Keep the previous verified checkpoints. Do not write a false acceptance/validation milestone or fabricate missing Git history.
5. After explicitly approved milestones, recommend reviewed frequent Git commits and verified normal remote pushes. These need their own authorization; no commit/push or remote authentication occurred here. Source pushes do not preserve ignored TRXs/logs/PDBs/manifests. C: is physically separate from the HDD, but a separately verified backup/restore procedure is still required; no background job, automatic synchronization or schedule is configured.

The migration is a location/provenance change only. Wait for manual approval before further development or validation. No Stage 3B/4/6 implementation, production reservation/ledger/store, trading or automatic shutdown.

## Stage 3B architecture draft — 2026-11-28; documentation only, STOP for approval

Verified C:\Projects\TradeCore/main/e4a52f8c3658d695412f7fb11c3c91764a51df6e, incoming six modified tracked/eleven untracked paths and all 246 checkpoint hashes. Created **[PHASE5_STAGE3B_ARCHITECTURE_DRAFT.md](PHASE5_STAGE3B_ARCHITECTURE_DRAFT.md)** from the preceding read-only preparation report; updated only this handoff. Existing records below are preserved. No production/test/project/configuration changes, builds/tests, PostgreSQL/secret access, migrations/grants, Git mutations/commits/pushes, E:/F:, deletion or shutdown.

The draft is a **proposal, not approved architecture or implementation**. It separates financial margin, risk exposure, logical capacity, retry budgets and protected-close resources; proposes owned identities, immutable profile/receipt history, transaction participation without autonomous commits, recovery/reconciliation, conceptual schema and gated milestones. It identifies historical frame/account/order/position lock-order conflicts and recommends one candidate hierarchy, explicitly NOT APPROVED.

Decision register D01-D12 records current behavior, options, risks, recommendations, dependencies and required approval for expiry, partial cancellation, protected capacity, out-of-domain prices/fees, emergency exits, retry exhaustion, Cross Margin, Hedge Mode, staged entries, loss periods, Master Stop/Play and recovery high-water authority. No new financial policy is selected. Previously approved deficit handling/ONE-WAY/trusted deterministic market decisions stand; bounded certificates do not prove universally available exits.

**Stage 3A.2.1 final independent acceptance remains outstanding** (reviewer-independence blocker); retained native/offline passing evidence is not a new acceptance verdict. Accepted offline exact settlement scope is unchanged. **Stage 3B implementation remains unauthorized**, as do Stage 4/6, production reservations/ledger/store, execution and trading. Next requires manual design/policy review, independent provider acceptance and explicit implementation approval. Preserve permission freeze and runtime-security/browser/capacity/durable-recovery/independent-backup gates.

SSD entry free about 5.981 GiB; >=5 GiB plus 1 MiB documentation allowance checked. The draft retains measured preparation sizes and a provisional >=10 GiB free target for later persistence work, pending workload budgeting; this is not a cleanup/deployment authorization. Independent backup remains missing. Final expected inventory six modified tracked/twelve untracked paths, with only the new draft added and this existing handoff changed in this assignment. Stop for manual approval.

## Final native revalidation handoff — 2026-11-28; STOP for independent-review approval

Shared C:\Projects\TradeCore/main/e4a52f8c3658d695412f7fb11c3c91764a51df6e unchanged. Verified incoming six modified/ten untracked, all 245 source hashes and 11 Release pairs against the remediation checkpoint, 103 prior artifact hashes; original failed PG 80 hashes unchanged. No application/test/project/config/credential change, builds or offline-unit reruns. One tiny catalog evidence helper compiled under ignored bin only. Final inventory six modified/eleven untracked: new final native report plus seven doc updates, eight changed documentation paths in this assignment.

Fresh dedicated runner/security verified on PostgreSQL 18.7, UTF8/public/public,pg_temp/read-only, prohibited attributes/memberships/ownership/creation/destructive grants absent. EF 10.0.15 / Npgsql EF+ADO 10.0.4. Identity 1/0/0; original unchanged padding 1/0/0 (native 16 characters/19 bytes); typmod 18/0/0; full core 217/0/0; older nine 9/0/0. All previous 199 core names/IDs retained, 226 unique cases overall. No overlap inflation or fresh offline claim. Historical full Debug/Release units each 1,228/0/0 remain retained.

Citext catalogs report zero installed extensions/types; optional test NOT RUN/unqualified. Actual unknown-OID delivery unverified. Five ledger tests excluded; older catalogs report zero public paper/numeric relations and absent migration history, not persisted ledger validation. Complete provider independent acceptance PENDING; Phase 5 incomplete.

Read PHASE5_STAGE3A21_FINAL_NATIVE_REVALIDATION.md before switching. Evidence bin/FinalNativeRevalidation-20261128T191256Z-943e5b28: five TRXs, identities, SQL/resource output, security/native/citext result, original failure preservation, source/symbol/dependency hashes and storage/closure. All readers/connections/subprocesses closed, no pooled sessions. C: >5 GiB throughout, 100 MiB invocation allowance; no deletes/E:/F:/commits/pushes/migrations/grants/config repairs or shutdown. Next only after explicit approval: independent final provider review. No Stage 3B/4/6, production reservations/ledger/store, execution/trading; runtime security, deferred browser, permission/capacity/durable recovery/backup gates remain.


## Typmod remediation handoff — 2026-11-28; STOP before native validation

C:\Projects\TradeCore/main/e4a52f8c3658d695412f7fb11c3c91764a51df6e unchanged. Incoming five modified/seven untracked paths preserved and 242 hashes verified. Production change only ExactProviderEncoding.cs bounded canonical character/varying length recognition. No old test/helper changes, original padding test intact; add ExactProviderTypmodTests.cs (109 passing offline cases) and ExactProviderTypmodPostgresTests.cs (18 compiled/discovered, NOT RUN). Final inventory six modified/ten untracked; seven docs updated/created. RiskCalculator, Phase 4, configuration/dependencies unchanged.

Fresh control Debug build and final Debug/Release solution builds zero warnings/errors. Before fix: 0/2 expected failures/0 skips; after fix: new 109/0/0, provider 530/0/0, complete Debug/Release units 1,228/0/0 each, no exclusions, all old 1,119 names/IDs retained. No integration/PostgreSQL execution or real secrets load. No overlapping-count totals. Evidence bin/TypmodRemediation-20261128T185115Z-bcc7dfa4, 22 final DLL/PDB linkages and 380 matching physical source hashes/six explicit virtual generated documents. Historical PG failure/evidence (80 hashes) and offline artifacts (102 hashes) unchanged. All task build/test processes finished before handoff.

Read PHASE5_STAGE3A21_TYPMOD_REMEDIATION.md and current acceptance/PG report checkpoints. Fresh native/security and independent acceptance PENDING. Next requires separate restricted-runner approval; no old script auto-resume or migration/default-key substitution. Proposed new core 217, new acceptance 75, older nine and separately qualified optional citext; five ledger exclusions preserved. Keep normal runner secrets only in a future fresh PG process, not this task's empty-secret child environment.

C: remains >5 GiB; before each invocation 200 MiB allowance verified. Read-only storage investigation identified candidates, not a proven source of earlier ~2 GiB decline. No cache deletion/system changes, E:/F:, Git/DB/security/credential changes, Stage 3B/4/6, durable persistence, execution/trading or shutdown. Complete provider/Phase 5 not accepted; existing security/browser/permission/recovery/capacity/backup gates stand. Developers remain sequential; stop for manual approval.


## Restricted PostgreSQL validation — 2026-11-28, stopped for new P2 review

Shared C:\Projects\TradeCore/main/e4a52f8c3658d695412f7fb11c3c91764a51df6e, incoming five modified/six untracked paths preserved; all 241 hashes and 11 Release DLL/PDB pairs matched offline evidence. No solution build/unit rerun or remote authentication retry. Guarded runner identity + independent security metadata passed: PostgreSQL 18.7, tradecore_paper_test_runner, dedicated test DB, UTF8, public/public,pg_temp, read-only startup/transaction on and no prohibited attributes/ownership/memberships/creation/destructive privileges. No secret inspection/export; diagnostic-only console helper reused the compiled guard/runtime after PowerShell shared-framework hosting failed before connection.

Existing core **142/0/0**, names/IDs all retained. New core **56/1/0** (native 25/1, lifecycle 10/0, additional 21/0); combined **198/1/0 of 199 unique core**, not accepted. Padding test rejects at ExactProviderEncoding.cs:48-49 because actual Npgsql type name is character(16). Read-only diagnostic confirms correct 16-character/19-byte padded string; varchar(16) also reports a qualified display name. **New PG-F1/P2**, fail-closed compatibility gap; no incorrect fixture oracle, numeric loss or P1 demonstrated. No code/test fix or weakened assertion.

Later gates stopped: older-nine selection NOT RUN (identity separately passed), optional citext qualification/test NOT RUN/unqualified, five ledger cases excluded. Unknown-OID delivery unverified; literal resolved to text. Read PHASE5_STAGE3A21_POSTGRESQL_VALIDATION.md and updated acceptance plan before switching. Evidence root bin/ProviderReadOnly-20261128T183358Z-e215a82a contains original TRXs/failure, safe metadata/SQL/resource output, runtime identities and source/symbol manifests. Readers/connections/task processes closed; no DB writes or permissions/credentials/configuration changes. Only six docs changed; production/tests byte-for-byte preserved. Next requires explicit narrow typmod remediation approval, then validation and independent review. No automatic tests/later stages, E:/F:, deletion, commits/pushes, ledger/store/execution/trading or shutdown; all previous security/browser/recovery/capacity gates remain.

## Offline validation completed — 2026-11-28; stop before PostgreSQL

Local C:\Projects\TradeCore/main/e4a52f8c3658d695412f7fb11c3c91764a51df6e unchanged; five modified/six untracked paths retained. Fresh remote auth check unavailable; prompted read-only follow-up cancelled, no credential or Git write. Both developers stay sequential. Full Debug/Release solution builds all 11 projects **0 warnings/errors**; initial Debug three analyzer warnings removed with equivalent Assert.Single predicate overloads in new lifecycle tests (lines 138-140). No production/config/dependency change. New Debug 8/0/0, provider 421/0/0, full Debug/Release units each **1,119/0/0, zero exclusions**; all previous 1,111 names/test IDs retained, configuration catalogs identical. No tests failed.

Evidence root bin/ProviderOffline-20261128T175936Z-e8a5fbaa: orchestration/initial-final logs, four TRXs, discovered catalogs, source hashes, 22 copied DLL/PDB pairs/CodeView linkage, 376 matching physical source-document hashes and six explicitly marked virtual generated documents. Unit config-provider metadata tests use empty child-process APPDATA/secrets directories; no real secret access. PostgreSQL methods/preflight NOT RUN. Discovered 142 old + 57 new core PG, optional citext 1, nine older controls; five ledger methods stay excluded. Old PG source/data unchanged; 25 discovery display-name abbreviations/Unicode differences documented, not treated as new runtime-ID verification. All native driver/server/lifecycle assertions remain unverified by compilation.

Read the current checkpoint atop PHASE5_STAGE3A21_FINAL_PROVIDER_ACCEPTANCE_PLAN.md for exact future runner-only commands, whitelist and stop conditions. Next requires separate SELECT-only PG authorization; do not reuse the offline empty-secret environment for actual runner configuration. No migrator/provisioning, extensions or grant changes, ledger cases, unfiltered integration execution or acceptance expansion. Complete Stage 3A.2.1/Phase 5 remain unaccepted; permission/runtime identity/browser/durable recovery/capacity/backup gates preserved. No E:/F:, recovery deletion, production source, database access/changes, Git mutations/commits/pushes, Stage 3B/4/6, execution/trading or shutdown.

## Provider acceptance preparation — 2026-11-28, stop for validation approval

Shared C:\Projects\TradeCore/main; initial clean local/remote HEAD verified as e4a52f8c3658d695412f7fb11c3c91764a51df6e. This assignment made test/documentation changes only: 8 expected offline, 57 expected core SELECT-only PG and 1 separately filtered optional existing-citext case. All new tests **UNCOMPILED / UNEXECUTED**, not discovered/passed. No builds/tests/PostgreSQL/secret inspection. No production/package/project/security/config changes; original unit and 142 provider PG identities remain untouched. Expected future units 1,119/provider 421; old+new core provider PG 199. Retained 1,111/413/142 results are historical, not validation of these additions.

Read PHASE5_STAGE3A21_FINAL_PROVIDER_ACCEPTANCE_PLAN.md before switching: exact inventory, eight-name text allowlist/native qualification, deterministic real-reader lifecycle/shared-arena coverage, SQL safety, full filters/commands, evidence structure and explicit exclusions. Shared observer has optional test-only metadata/stream gates, default null. No production synchronization hooks or draining changes. Readers/connections/contexts remain exclusively owned and kept alive until workers join. No probable new production defect established; native type semantics, compilation and all new expectations require validation. citext requires an existing qualified public extension type; native unknown delivery remains unverified.

Next task requires explicit approval for Release build/discovery/offline tests, then exact restricted-runner SELECT-only preflight/old142/new57/separate nine controls, with optional citext separately qualified. Do not invoke migrator/bootstrap scripts, run integration unfiltered, install extensions or enable the five ledger cases. Preserve >=5 GiB SSD floor, all ignored/frozen evidence and source identities. Complete Stage 3A.2.1/Phase 5 remain unaccepted/incomplete; no Stage 3B/4/6, durable persistence, execution/trading, E:/F: access, deletions, migrations/grants/credentials, commits/pushes or shutdown. Existing runtime-security and deferred browser gates unchanged.

## Accepted settlement / supplemental tests / Git preservation checkpoint — 2026-11-28

Both developers remain sequential in C:\Projects\TradeCore/main. Incoming baseline 32f2fb435423c223dd699829d650ee4410a6582e; all 11 modified/19 untracked paths preserved. The read-only Developer 2 audit independently accepted the five offline scopes (P2, P3, offline resource boundaries, evidence credibility, complete documented offline settlement) with no unresolved P0/P1/P2. Reviewer previously wrote continuation docs, not audited code/tests; no separate blinded environment or fresh audit execution was claimed. Complete provider/Phase 5 acceptance remains separate.

Added 30 supplemental tests only, with one optional synthetic-profile fixture parameter. Production, RiskCalculator and Phase 4 behavior unchanged. Fresh full Debug/Release solution builds: zero warnings/errors; full units each 1,111 pass/0 fail/0 skip/0 exclusions, identical actual test IDs, all previous 1,081 retained. Supplemental Debug 30/0/0, complete settlement 229/0/0; focused runs overlap. No failures or new production defect; no integration/PostgreSQL/browser/frontend execution. New test code is not self-certified as independently accepted.

Evidence: bin\AcceptedSettlement-20261128T164941Z-1c042da3. See replay report for exact 30-path inventory, supplemental method table and trust/exception/resource contracts. Three recovered reports have user-profile spellings redacted for remote privacy; frozen originals/hash evidence remain. All previous validation artifacts and both recovery folders are preserved. A source commit/push does not back up excluded evidence; arrange a separate independent healthy destination under new approval.

The user authorizes exactly one reviewed reconstruction/accepted-offline checkpoint commit and normal fast-forward push after validation/security/integrity gates. Exact local/remote SHA and final status are retained in Git and run evidence/final response, not fabricated inside the same commit. Original 2f332a696b150c572ddd5aa395b6dea13dec031b is unavailable; preserve transparent reconstruction provenance. No E:/F: access, deletion, DB/security changes, durable store, Stage 3B/4/6, execution/trading or shutdown. Next assignment requires manual approval: complete Stage 3A.2.1 provider acceptance planning, retaining permission/runtime-security/browser gates.


## Developer 2 continuation after usage-limit interruption — 2026-11-28

Developer 1 reached the usage limit; Developer 2 continued the same P2/P3 remediation in C:\Projects\TradeCore, main, HEAD 32f2fb435423c223dd699829d650ee4410a6582e. Preflight found no active build/test process or other active team agent, no staged changes and the preserved 11 modified/19 untracked inventory. Code, reports and validation had already been saved. Developer 2 inspected the actual source/tests and verified all 235 source-checkpoint and 50 artifact hashes plus PDB source matches; no further implementation changes or repeated builds/tests were needed.

Retained Developer 1 execution, verified by Developer 2: pre-fix 0 pass/4 expected fail/0 skip; final replay 65/0/0, settlement 199/0/0, arithmetic 105/0/0, capacity filter 256/0/0, provider/concurrency 413/0/0; full Debug/Release units each 1,081/0/0 with zero exclusions and every previous 1,016 name retained. Debug/Release solution builds each zero warnings/errors. Do not sum overlapping selections or call these newly executed Developer 2 tests. No integration/PostgreSQL/browser/frontend execution.

Developer 2 added only interruption/continuation records to the remediation report, contract, this handoff, status, roadmap and decisions; application/test/configuration files and all frozen recovery/validation evidence unchanged. Continuation evidence: C:\Projects\TradeCore\bin\SettlementReplayContinuation-20261128T162936Z-0fc7b2c8 (before-doc copies/hashes, verified checkpoint, final source hashes/inventory). Original run: bin\SettlementReplay-20261128T155700Z-8b0c2b80. Full modified/untracked inventory is in the remediation report. No independent acceptance is granted. Next requires manual approval: independent P2/P3 acceptance review; do not start persistence, Stage 3B/4/6 or execution. Trusted-source authentication/durability, permission freeze, runtime security, deferred browser and recovery/backup blockers remain.


## Current Developer 1 handoff — P2 replay/P3 fixtures, 2026-11-28

Repository `C:\Projects\TradeCore`, main, HEAD `32f2fb435423c223dd699829d650ee4410a6582e`; developers work sequentially. Preserve all incoming reconstruction/uncommitted work. Independent audit accepted SSD reconstruction, prior evidence credibility and process-local lifecycle/concurrency evidence, but requested P2/P3 settlement changes. Original 2f commit remains unavailable.

P2 reproduced BEFORE production edits: **0 pass/4 expected failures/0 skip** (LONG/SHORT: new budget conflicts, old budget rejects). Now all four controls pass, with explicit authenticated test retention. Preserve original source, hashes, logs and TRX under `C:\Projects\TradeCore\bin\SettlementReplay-20261128T155700Z-8b0c2b80`. Selected correction retains original v1 hash/profile provenance; trusted read-only replay-source interface, complete bounded receipt fingerprint and separate explicit verification meter. Bare/forged DTOs cannot authenticate themselves. No production persistent provider/registration. Replay does not spend close capacity or create posting/outbox plans; new plans retain current admission checks.

P3: distinct deterministic IDs for distinct fills; retries retain original ID. Added 65 regressions; complete settlement **199/0/0**. Complete Debug and Release unit suites **1,081 passed/0 failed/0 skipped/0 exclusions each**, all old 1,016 names retained; full solution builds 0 warnings/errors. Focused arithmetic 105, capacity filter 256 (includes eight settlement cases), provider/concurrency 413 (all 26 concurrency cases) pass. Do not add overlapping counts. No unexpected failures; four control failures are intentional. Prior 1,016 results are historical.

Read PHASE5_EXACT_SETTLEMENT_REPLAY_REMEDIATION.md and amended contract for current source/inventory/limits. Only settlement planner/new replay contract/tests and five project documents changed; recovered contracts, arithmetic/capacity/provider implementation, RiskCalculator, Phase 4, package/config/migrations/security preserved. Final DLL/PDB copies and source manifests retained in the run directory. No integration/PostgreSQL/browser/frontend execution. No E:/F: access, cleanup/deletion, commits, trading or shutdown.

Remediation PENDING INDEPENDENT REVIEW; complete Settlement/Stage 3A.2.1/Phase 5 not accepted. Preserve permission freeze, runtime identity blocker, deferred browser verification, protected recovery sources and backup/legacy-deletion gates. Next only after manual approval: independent replay/identity/resource-boundary review; no Stage 3B/4/6, persistence or execution implementation.


## Current Developer 1 handoff — fresh SSD build/unit validation and settlement, 2026-11-28

**Active repository remains `C:\Projects\TradeCore`, main, HEAD `32f2fb435423c223dd699829d650ee4410a6582e`.** Both developers work sequentially; inspect status and preserve all uncommitted work before switching. Do not follow historical E:-only instructions below. Original local 2f commit remains unavailable; no new commit/staging/reset/cleanup of Git history.

Fresh full solution Debug and Release builds pass, 0 warnings/errors. Complete unit project **1,016 passed / 0 failed / 0 skipped / 0 excluded in Debug and again Release**, same case names. Initial recovered settlement 99/0/0; 35 added regressions give final 134/0/0, included in complete suites with all 26 concurrency cases. Focused arithmetic 105, capacity/reservations 248, provider 387 and concurrency 26 also pass; do not sum overlapping evidence. No production behavior/configuration changes. A new-test overload ambiguity caused one intermediate compile error and was corrected; all final builds clean and all test invocations passed.

Read PHASE5_EXACT_SETTLEMENT_CONTRACT.md (new completed report) for exact formulas/templates, trust boundaries, source lines, full inventory and limits. Evidence root `C:\Projects\TradeCore\bin\SsdValidation-20261128T152402Z-f085fb60`; preserve logs/TRX/hash/asset/storage/cleanup summaries and generated PDBs for review. Restore used existing installed packages offline without version changes. All 11 asset graphs and build outputs are C:-based. Source-before/after comparison confirms only settlement tests and authorized documentation changed; RiskCalculator, Phase 4 and production settlement are unchanged.

PostgreSQL/integration execution, browser and frontend validation were not run. Complete Stage 3A.2.1 provider and Settlement independent acceptance remain pending; no durable financial atomicity/idempotency/recovery claim. Phase 5 incomplete. Preserve permission freeze, runtime credential-security blocker, deferred browser verification, disabled execution/trading and no Stage 3B/4/6.

No files removed (0 bytes); E:/F: not accessed. Legacy deletion blocked by incomplete independent backup/no-loss/safe-HDD-access evidence. Both frozen C: recovery sources unchanged; no new storage events during this task and headroom remained above 8.17 GiB. Do not delete build/restart evidence as generic temp files. Next scope requires manual approval: independent review of settlement/new tests and retained fresh evidence. Stop here; do not start persistence or execution.


## Current handoff — SSD reconstruction, Developer 1, 2026-11-28

**This entry supersedes historical E:-only team/workspace/cache instructions below.** Both developers now work sequentially in the same repository `C:\Projects\TradeCore`, existing branch `main`, HEAD `32f2fb435423c223dd699829d650ee4410a6582e`. No replacement repository/branch or commit was created. The old local commit `2f332a696b150c572ddd5aa395b6dea13dec031b` is unavailable; this is transparent source reconstruction, not historical commit restoration.

Never access E: or F:. Preserve both frozen C: recovery sources unchanged. Before switching developers, read the current status/roadmap/decisions and REPOSITORY_RECOVERY.md, inspect actual healthy-C: Git state, preserve uncommitted work and obtain the next explicit scope. Do not execute old recovery scripts or redirect tools/caches back to the failed HDD.

Current work: restored reviewed missing-commit path changes, latest priority files and snapshot-only concurrency test/report; reconciled documentation only beyond those byte-verified restorations. All 12 priority copies matched SHA-256 before these four project documents received additive current-checkpoint entries. The original document versions remain intact in the priority recovery source. Full manifest: REPOSITORY_RECOVERY_INVENTORY.json; provenance/limits: REPOSITORY_RECOVERY.md.

The previously missing-on-E: concurrency source/report are now explicitly integrated under recovery approval. Their historical C: TRX retains 223/0/0, including 26 new cases. No build/test was run for this reconstruction. The original 856/0/0 Release evidence predates Settlement and excludes those 26 cases. Settlement's three recovered files are unaccepted interrupted work; current tests not rerun. Do not report the missing settlement completion document as recovered or infer full provider/Phase 5 acceptance.

Follow-up F1/F2/F3 technical patch independently accepted; complete Stage 3A.2.1 PENDING FULL VALIDATION. Independent concurrency review, Settlement review, combined-tree Release/full regression/integration/PostgreSQL validation, durable financial persistence/recovery and runtime credential security remain gates. Browser verification DEFERRED; database permission freeze and disabled execution/trading preserved. RiskCalculator, messaging, migrations and configuration untouched.

**Stop here for manual review.** Recommended next task is a separately approved SSD-only dependency/validation plan with at least 5 GiB free headroom and explicit exclusion of automatic PostgreSQL tests. No Stage 3B/4/6 or new financial implementation. Historical handoffs below remain evidence of earlier states, not active instructions.


## Team and switching contract

Developer 1 and Developer 2 are equal development members of one project. Only one developer works at a time. Developer 2 continues authorized development and records evidence; Developer 1 performs the next assigned review/validation. Independent acceptance must be explicitly recorded by its reviewer, not inferred from implementation or passing tests.

Single source of truth: `E:\Projects\TradeCore`, branch `main`. No separate account branch, repository, worktree or C: validation/development copy. Never access the F: backup in this workflow. Before switching work, inspect actual root/branch/HEAD/status/worktrees, read this file plus PROJECT_STATUS/ROADMAP/DECISIONS, preserve all uncommitted work and append a dated handoff. Never reset, clean, checkout, repair or commit without authorization. Stop immediately on new storage/CRC/filesystem errors; do not repair the disk.

## Developer 2 resume — initial checkpoint, 2026-11-27

- Verified root and sole registered worktree: `E:\Projects\TradeCore`; branch `main`; HEAD `2f332a696b150c572ddd5aa395b6dea13dec031b` exactly matches the expected baseline. Read-only Git commands succeeded; no new I/O/CRC error observed during initial verification. This does not certify disk/object integrity.
- Incoming status: four modified files and four untracked files (inventory below). No existing handoff was present. All incoming work is preserved. Source/test/project SHA-256 inventory is retained under the run evidence directory.
- Established state: Phase 3 corrected risk, Phase 4 messaging, Phase 5 Stage 1 and offline Stage 2.1 completed; follow-up F1/F2/F3 independently accepted. Complete Stage 3A.2.1 remains pending full validation. Phase 5 incomplete; no trading.
- Latest prior task: comprehensive read-only project assessment. Retained focused Debug evidence: 223 passed / 0 failed / 0 skipped, including 26 new concurrency cases; independent concurrency review pending. These are retained results, not a new E: run.
- Important repository discrepancy: `ExactProviderConcurrencyValidationTests.cs` and `PHASE5_STAGE3A21_CONCURRENCY_VALIDATION.md` are absent from E:. Existing Begin/NULL and lifecycle tests are present. Do not import from the previous C: snapshot or represent its 26 cases as included in the current E: suite. Developer 1/user must decide their approved integration separately.
- Next authorized task: build and run the COMPLETE `TradeCore.UnitTests` project in Release on E:, with package caches, temporary files, build outputs and TRX on E:. No production/existing-test edits, PostgreSQL tests/access, database configuration, permissions, migrations, Stage 3B/4, execution or trading. If tests fail, investigate/report without automatic fixes. If new storage errors appear, stop immediately.
- Blockers: full provider acceptance, PostgreSQL validation/schema/grants under permission freeze, unsafe recorded API runtime superuser identity, durable financial/reservation persistence, deferred browser verification and unresolved storage integrity. A successful unit run will not clear these gates.

### Incoming modified and untracked inventory

```text
M docs/DECISIONS.md
M docs/PROJECT_STATUS.md
M docs/ROADMAP.md
M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs
?? docs/PHASE5_STAGE3A21_FOLLOWUP_REMEDIATION.md
?? docs/PHASE5_STAGE3A21_P3_LIFECYCLE_REMEDIATION.md
?? tests/TradeCore.UnitTests/ExactProviderBeginLiteralTests.cs
?? tests/TradeCore.UnitTests/ExactProviderLifecycleTests.cs
```

The present task adds this handoff and appends status/roadmap/decisions documentation. Those three documents were already modified on arrival. Final inventory and exact Release results will be appended after execution. Historical evidence and decisions remain preserved.
Run evidence directory: `E:\Projects\TradeCore\bin\Developer2-Release-20261127T182218Z-51a777ca`.

## Developer 2 final handoff — Release unit run completed, 2026-11-27

**Latest completed task:** unified E: workflow initialized, shared handoff created, product backlog preserved, complete Release unit project built and tested. This final entry supersedes the execution-pending initial checkpoint above; prior history is retained.

| Fresh E: validation | Result |
|---|---|
| Project / configuration | Complete TradeCore.UnitTests / Release, no filter |
| Build | Succeeded, 0 warnings / 0 errors; MSBuild 33.81 seconds, command 34.1308673 seconds |
| Tests | 856 passed / 0 failed / 0 skipped, 856 total |
| Test duration | VSTest reports 6 seconds; TRX run interval 8.6667099 seconds; command 10.1916811 seconds |
| TRX start / finish | 2026-11-27T22:28:59.4794611+04:00 / 2026-11-27T22:29:08.1461710+04:00 |
| Scope | Full unit project only; PostgreSQL/integration projects not run |
| Protected files | All 159 incoming source/test/project/configuration files SHA-256 unchanged |
| Cache verification | All 9 restored project asset files use only E:\Projects\TradeCore\bin\DeveloperCache\packages |
| Storage observations | No new I/O/CRC failure; no new matching System storage error/warning event since the task checkpoint. This is not a disk or Git-object integrity certification. |
TRX: `E:\Projects\TradeCore\bin\Developer2-Release-20261127T182218Z-51a777ca\results\unit-release.trx`.

Evidence root: `E:\Projects\TradeCore\bin\Developer2-Release-20261127T182218Z-51a777ca`. Includes restore/build/test logs and timings, execution settings, protected-before.json and validation-summary.json. Logs/results and offline process-recovery images are preserved on E:. Package/HTTP/scratch/plugin/CLI-home caches and TEMP/TMP were redirected to E:. SDK/tool executables may reside on C:; no C: project/validation copy was created or accessed, and the previous C: snapshot was not used. The F: backup was not accessed.

### Result scope, anomalies and remaining blockers

- Retained Debug 223/0/0 is historical evidence, not this run. The 26-case concurrency test/report remain absent from E:, so this 856-case suite does not include them. Existing follow-up Begin/NULL 57 and lifecycle 17 cases ran in Release. Their prior independent technical acceptance is preserved; independent concurrency review and complete Stage 3A.2.1 acceptance remain pending.
- This is a Release unit-project build, not a full-solution/API build, full integration run, PostgreSQL test or production acceptance. Do not combine overlapping test/benchmark subsets into additional unique passes. Durable financial transactions/reservations, complete provider-inclusive capacity, approved schema/grants, runtime credential security and browser verification remain blockers. Permission freeze, corrected RiskCalculator, completed MessageBuilder and disabled trading are preserved.
- Automatic approval review rejected the initial proposed monitored launcher before execution with only 'blocked by policy'. No launcher script/process was created. Ordinary foreground restore/build/test commands completed safely instead; no restriction or approval bypass was attempted.
- The first invocation with a fresh E: DOTNET_CLI_HOME printed the SDK message 'Installed an ASP.NET Core HTTPS development certificate.' No certificate/trust command was run manually; certificate-store changes were not independently inspected. DOTNET_GENERATE_ASPNET_CERTIFICATE=false now prevents further automatic generation in this validation environment. Do not silently remove, trust or otherwise change certificates; disclose the initialization message for Developer 1's review. No database configuration, role, grant, migration, credential or data operation was performed.

### Final working-tree inventory

Branch main / HEAD 2f332a696b150c572ddd5aa395b6dea13dec031b unchanged; one registered primary worktree. Four modified and five untracked files:

```text
 M docs/DECISIONS.md
 M docs/PROJECT_STATUS.md
 M docs/ROADMAP.md
 M src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs
?? docs/DEVELOPER_HANDOFF.md
?? docs/PHASE5_STAGE3A21_FOLLOWUP_REMEDIATION.md
?? docs/PHASE5_STAGE3A21_P3_LIFECYCLE_REMEDIATION.md
?? tests/TradeCore.UnitTests/ExactProviderBeginLiteralTests.cs
?? tests/TradeCore.UnitTests/ExactProviderLifecycleTests.cs
```

**Changes by this task only:** added DEVELOPER_HANDOFF.md; prepended workflow/result checkpoints to the three already-modified status/roadmap/decisions documents. No production/test/project files were changed. All other modified/untracked files were incoming work and remain preserved. Evidence/cache/default bin/obj artifacts are ignored build outputs on E:, not another repository. No files deleted, branch/worktree created, Git history/index mutation requested, commits, database changes, disk repair, application launch or trading activation.

### Next Developer 1 task and safe account switch

1. Reinspect root/main/HEAD/status/worktrees and read this handoff plus current status/roadmap/decisions; do not reset or discard anything.
2. Review the fresh 856-case Release TRX/logs and protected-file evidence. Review the SDK initialization caveat and unresolved storage-integrity limitations without unapproved certificate changes or disk repair.
3. Decide with the user how the missing 26-case concurrency source/report should be brought into the unified E: project under an explicit scope; do not use the prohibited C: snapshot or claim those tests are already present. Independent concurrency review and broader provider acceptance are still required.
4. Obtain explicit scope for remaining complete-provider/full-solution/integration validation. No PostgreSQL, Stage 3B/4, persistence/execution or trading work is authorized by the successful unit run.

Stop after this handoff and wait for the user to switch developers. Both accounts retain equal development permissions; the next assigned review is not a permanent auditor/developer division.
