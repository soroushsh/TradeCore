# TradeCore execution phases — Mission 00

Date: **2026-12-03, Asia/Dubai**. Repository: `E:\Development\TradeCore`.
Authority: owner request attachment `2d2f2ac9-749d-43a8-8de0-07c6f9f1a0cb/Pasted text.txt`.
**Planning and documentation complete; implementation is not authorized by this roadmap.**

## 1. Actual checkpoint and evidence rules

Observed branch: `main`. Observed HEAD: `bbdc76ef0367b3d3fd1f1f183334eae9da4ceb6e`.
One registered worktree at the requested repository; no branch/worktree was created or switched.
Entry: **10 modified tracked files, 41 individual untracked files, zero staged files**, 314 tracked/untracked project files inventoried. Directory-collapsed `git status --short` has fewer lines; the exact file-expanded inventory is in section 12. HEAD differs from the original shared agreement's old checkpoint; current Git and the current account-foundation report agree. No attempt to restore the historical HEAD or old repository path is appropriate.

| Area | Actual evidence and limit |
|---|---|
| Official Phases 0–1 | Recorded completed foundation; this mission does not recheck tools, connectivity or installed schema |
| Phase 2 | Identity/localization exists; real-browser authentication verification remains deferred, not passed |
| Phase 3 | Corrected risk calculator, profile/channel-policy/preview API and regression tests exist; preview is not execution/admission authority |
| Phase 4 | Independent MessageBuilder/templates and in-app notification delivery exist; no complete Telegram integration inferred |
| Exact arithmetic/capacity/provider | Accepted isolated scopes retained. [Stage 3A.2.1 closure](PHASE5_STAGE3A21_ACCEPTANCE_REVIEW.md) records owner-recognized read-only provider approval with explicit exclusions; it grants no writer permission |
| Settlement | [Exact settlement contract](PHASE5_EXACT_SETTLEMENT_CONTRACT.md) records independent acceptance within its offline limited grammar. No complete durable ledger or Forex acceptance follows |
| Offline reservation contracts | [Archived offline acceptance](PHASE5_STAGE3B_OFFLINE_FINAL_ACCEPTANCE.md) accepts its delivered slice, not all broader 3B.0/3B.1 |
| Protected retention/R1 | [Independent review](PHASE5_STAGE3B1_WORK_BUDGET_INDEPENDENT_REVIEW.md) records accepted O01–O05 TEST-ONLY retention-only/R1 slice; no protected consumption/release, generated ConfirmedFlat or Grow/ReplaceEpoch |
| Stage 3B.2 | Six design documents delivered, pending owner dispositions and independent review; candidate schema/security/recovery proposals remain unapproved |
| Account foundation | [Mission 01 report](READ_ONLY_ACCOUNT_FOUNDATION_01.md): observations/provider port, validator, pure reconciliation and test-only provider implemented; author-validated, pending independent review; no runtime provider registration |
| Paper | Matcher, order state machine, precision helpers, position-action validation and transaction-plan guard exist. No complete concrete paper IExchangeAdapter or production durable paper transaction store was found in the enumerated source tree |
| Official Phase 5 | **Incomplete**: required durable reservations, finance/security/recovery, complete paper adapter and acceptance gates remain |
| Official Phases 6–10 | Full signal pipeline, execution orchestration, dashboard, live adapters and production readiness remain future work; earlier scaffolding does not close these phases |

Fresh work in Mission 00: file/Git/source inspection, documentation generation and preservation/link/coverage checks only. No build, test process, API startup, DB connection, migration, credential access, exchange/broker connection, message send, installation or deployment.

Retained evidence inspected read-only: four final account-foundation TRX counters in `bin/ReadOnlyAccountFoundation01-20261203/` report **87 focused / 1,825 complete unit cases per Debug and Release**, zero failed/not-executed. The focused set overlaps the full set. Their report records clean builds and IntegrationTests built but not run. Reading counters here is neither fresh execution nor source-to-artifact attestation nor independent acceptance. Other historical counts remain source-labelled in their original reports; they are not added into a product completion total.

Historical allocation **99,528 > 16,384 bytes remains UNRESOLVED**. Later passes and R1 acceptance do not prove its cause or a deterministic physical ceiling. Existing runtime-superuser finding, permission freeze, browser deferral, independent-backup/physical-capacity limits and six historically acknowledged Disk Event 7 records retain their original scope. No storage health or repair claim is made. A command glob error during inspection was corrected using directory-based `rg -g`; it was a path syntax error, not evidence of physical IO failure.

## 2. Sources and preserved identifiers

This document supplements, rather than replaces:

- [Canonical master requirements](TRADECORE_MASTER_REQUIREMENTS.md), [original specification](TRADECORE_MASTER_SPECIFICATION_ARCHIVE.md), [product addendum](PRODUCT_REQUIREMENTS_ADDENDUM.md).
- [AGENTS](../AGENTS.md), [shared agreement archive](SHARED_DEVELOPMENT_AGREEMENT_ARCHIVE.md), [current handover](../TRADECORE_HANDOVER_CODEX_02.md), [status](PROJECT_STATUS.md), [roadmap](ROADMAP.md), [decisions](DECISIONS.md), [developer handoff](DEVELOPER_HANDOFF.md).
- Stage 3B.2 [architecture](PHASE5_STAGE3B2_ARCHITECTURE_DESIGN.md), [database](PHASE5_STAGE3B2_DATABASE_DESIGN.md), [security](PHASE5_STAGE3B2_SECURITY_DESIGN.md), [acceptance matrix](PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md), [open decisions](PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md), [implementation handoff](PHASE5_STAGE3B2_IMPLEMENTATION_HANDOFF.md).
- [Stage 3B architecture draft](PHASE5_STAGE3B_ARCHITECTURE_DRAFT.md), [conformance preparation](PHASE5_STAGE3B_DESIGN_PREPARATION.md), [transaction architecture](PHASE5_TRANSACTION_ARCHITECTURE.md), [paper schema review](PHASE5_PAPER_LEDGER_SCHEMA_REVIEW.md), [financial precision audit](PHASE5_FINANCIAL_PRECISION_AUDIT.md), [remaining-work assessment](PHASE5_REMAINING_WORK_ASSESSMENT.md).

Actual backend inspection covers the eight source projects (API, Application, Domain, Infrastructure, Messaging, Exchange.Abstractions, Exchange.Paper, DbMigrator), three test/harness projects, current endpoint registrations, domain scaffolds, account validation/reconciliation and paper/financial module boundaries. Frontend evidence is the complete authored route/actions/layout/style/i18n/messages/test/package tree, not node_modules or generated pages.

**Numbering:** G01–G10 below are management delivery groups, not new official Phase numbers. Mission IDs are `TC-EX-Gnn-Mnn` (short dependency notation `Gnn-Mnn`). They do not replace the existing account-foundation “Implementation Mission 01.” Preserve official Phase 0–10, arithmetic Stage 1/2.1/3A/4, Stage 3B.0–3B.5, PR-01–16, D01–12, O01–10, S01–04, AC/DB/SEC/OPS, A01–22, AF/PDR, TC-MR, MR-AT and MR-OD identities.

Stage 3B.0 contracts → 3B.1 conformance → 3B.2 schema/security review → 3B.3 approved PostgreSQL participant → 3B.4 approved recovery/concurrency → 3B.5 independent reservation acceptance remain ordered. Existing narrow accepted slices are reused. The explicit earlier design exception does not waive later implementation dependencies.

## 3. Actual frontend inventory

Classification is based on source presence plus retained verification limits. “Implemented but not verified” means code for the bounded item exists, without sufficient runtime/browser evidence here. No row is labelled “implemented and verified” for the requested whole page/capability. No completion percentage is estimated.

Paths below are relative to `frontend/tradecore-web/`. There is **one authored page route: `src/app/page.tsx`**. The home title is not a trading dashboard.

| Page / feature | Classification | Evidence and missing dependency |
|---|---|---|
| Dashboard | Not implemented | Home contains title/description, home link, language and auth forms; no portfolio/KPI/trading views. Needs owned committed read models |
| Authentication | Partially implemented | page.tsx login/register/logout and actions.ts server-side API bridge, access/refresh cookies and refresh flow. Browser session/CSRF/origin/error/race evidence deferred; page uses refresh-cookie presence as display state |
| Exchange accounts | Blocked by an API or architectural dependency | No route/UI; only domain account scaffold and unregistered read-only foundation, no complete account administration API |
| Channels | Blocked by an API or architectural dependency | No route; existing source entities and risk source-policy API do not implement channel/subscription management |
| Signals | Blocked by an API or architectural dependency | No route or complete signal ingestion/parser/history API |
| Indicators | Not implemented | No frontend route or backend indicator engine/API |
| Strategies and backtests | Not implemented | No route, evaluator, backtest runtime or management API |
| Trading configuration / saved profiles | Partially implemented | Backend risk profiles/source-policy API exists; no frontend configuration forms; complete advanced resolver absent |
| Risk management | Blocked by an API or architectural dependency | Backend risk preview exists; no risk page or durable full quotas/period/Cross gate API |
| Open positions | Blocked by an API or architectural dependency | No route or operational lifecycle/read API |
| Orders | Blocked by an API or architectural dependency | No route or order submit/reconcile API |
| Trade history | Blocked by an API or architectural dependency | No route; scaffold tables and offline settlement do not supply complete owned history API |
| Analytics / reports | Not implemented | No route or analytic/report service/API |
| Notifications | Partially implemented | Backend list/status/in-app preference endpoints and delivery exist; no notification UI or real-time integration |
| Administration | Partially implemented | Backend role-protected admin/status placeholder exists; no admin UI or complete operational admin API |
| Persian / English | Partially implemented | next-intl, en-US/fa-IR Home dictionaries, language cookie, authenticated preference update and localized auth text exist. Localization test checks same nonempty Home keys; no whole-product formatting/catalog verification |
| RTL / LTR | Implemented but not verified | layout.tsx sets html dir by locale; no recorded full responsive/keyboard/visual browser matrix |
| Dark / light | Partially implemented | globals.css uses prefers-color-scheme variables; no saved theme selector/design system or verified product surfaces |
| Responsive layout | Partially implemented | One home page uses max-width/flex/padding utilities; no viewport evidence or responsive dashboard/table system |
| Real-time updates | Not implemented | No client SignalR subscription or API hub mapped in inspected Program.cs |

Existing runtime API surface: auth register/login/refresh/logout; users/me, preferences and owned-user access; risk profiles, per-source policy, preview; notifications/list/delivery status/in-app preferences; admin/status; health/OpenAPI. No UI may represent absent API data as live or verified.

## 4. Major groups, dependencies and ordering

| Group | Management delivery area | Existing official mapping | Exit gate |
|---|---|---|---|
| G01 | Repository audit and architecture readiness | Phases 0–4 checkpoint + Phase 5 review | Eligible account review and exact scoped design/owner dispositions |
| G02 | Financial foundation and Phase 5 closure | Official Phase 5; 3B.0–3B.5 then arithmetic Stage 4 and complete paper | Independently accepted durable financial/security/recovery/paper evidence and owner-recognized closure |
| G03 | Crypto/Forex, data and accounts | Phase 5 extension contracts; eventual Phase 9 venues | Trusted market-specific metadata/observations and owned accounts; each unsupported market explicit |
| G04 | Multiple channels, ingestion and signal management | Official Phase 6 | Owned immutable source/signal pipeline, independent parser, conflict/deadline handling |
| G05 | Indicators, strategies and backtesting | PR-05 extension feeding Phases 6–7 | Versioned deterministic engines and reproducible simulation |
| G06 | Personalization and risk policies | Phase 3 reuse; advanced PR requirements | Approved configurable policies, exact coherent admission and protection settings |
| G07 | Paper execution and full orchestration | Official Phase 7 | Independently reviewed complete paper signal-to-close/Stop lifecycle |
| G08 | Professional frontend/dashboard | Official Phase 8; deferred Phase 2 browser evidence | Owned API-backed pages, localization/accessibility/responsive/realtime evidence |
| G09 | Discover, analytics, messaging, admin/reporting | PR-12–15; Phase 4 reuse/Phase 8 Telegram | Rights-aware discovery, honest metrics, independent delivery and audited administration |
| G10 | Live venues and production | Official Phase 9 then 10 | Verified adapters, production security/recovery, separately authorized exact live launch |

```mermaid
flowchart TD
  A["G01 audit → account independent review → owner/design gates"]
  B["G02 M01–03: conformance → codec → schema/security artifacts"]
  C["G02 M04–08: separate DB authority → 3B.3 → 3B.4 → 3B.5"]
  D["G02 M09–11: Stage 4 finance → bounded paper → Phase 5 closure"]
  E["G03 market/data/accounts"]
  F["G04 sources → ingestion → parser → unified signals"]
  G["G05 indicators → strategies → backtests"]
  H["G06 policy resolver → quotas/periods → capital/stages → exits/filters"]
  I["G07 paper orchestration → reconciliation → protection → Stop/acceptance"]
  J["G08 shell/auth → observation pages → configuration → lifecycle/realtime"]
  K["G09 Discover → analytics → delivery → administration"]
  L["G10 official venues → non-live validation → production readiness"]
  M["Separate explicit live launch authorization"]
  A --> B --> C --> D --> E --> F --> G --> H --> I --> J --> K --> L --> M
  E --> H
  F --> I
  D --> I
```

Arrows express acceptance dependencies, not implied permission. Design/contract preparation can be separately authorized ahead of implementation. No later official phase starts before preceding completion or explicit owner direction. G02's bounded original Phase 5 paper work uses synthetic reviewed linear-USDT fixtures and the existing Phase 3 risk baseline; it does not depend on later G07 orchestration, G03 Forex or G06 advanced Cross policies. This avoids a circular Phase 5 gate. Any required economic detail not selected even for that narrow paper scope still blocks it. G03's extensions may not be used to claim Forex/whole-product acceptance from the earlier narrow paper slice.

## 5. Mission contract and Definition of Done

All 45 mission cards below include 14 fields. **Scope is a proposed future bounded assignment unless the card is G01-M01, which is the currently authorized documentation mission. No other card confers implementation, review-execution, database or live authority.** Cards covering a family explicitly require one independently deliverable child assignment per operation/page/rule/template/venue. Before starting such a child, give it suffix `-A`, `-B`, etc., freeze its exact files, selected requirements/acceptance rows, dependencies, exclusions and evidence budget, and carry all fourteen fields forward. A family is not permission to implement all children at once.

Common invariant **I** inherited explicitly by every card: server-derived user/action and owned queries/keys; exact decimal settings with explicit storage precision and accepted BigInteger/rational economics; separate Margin/Risk/Logical/ProtectedClose domains; G=Remaining+Consumed+Released; no double pledge or lifetime-grant recycling; receipt/full-byte/source identity and original epochs/profile/work floors; caller alone owns atomic commit; pending/UNKNOWN/filled/protective resources retained; no inferred flatness; valid authorized reducing protection preserved. Parser, strategy and outgoing messaging remain independent and cannot mint finance. No secret access/disclosure or live trading without separate authority.

Common documentation **D**: update PROJECT_STATUS, ROADMAP, DECISIONS and DEVELOPER_HANDOFF additively at each milestone; link exact mission evidence and applicable acceptance/decision rows. Preserve all earlier bytes/evidence and existing identifiers. Mark planned, run, skipped, blocked and independently accepted evidence distinctly.

Common review **R**: eligible reviewer establishes actual contribution history and reviews exact fingerprints, interfaces, security/financial invariants and raw evidence; author verification does not count as independent acceptance. Architecture/security review is required for authority/schema/credential/recovery changes. No concurrent writers in this shared checkout.

Common DoD **Z**: every scoped acceptance criterion met; necessary authorized unit/integration/browser checks actually run with commands/exits/identities and limits recorded; nonapplicable/unrun checks explicit; no unresolved blocking P0/P1/P2; independent review and required owner dispositions retained; D synchronized; incoming work preserved and no unauthorized staged/committed or runtime change. Documentation-only missions use document checks, not unnecessary executable tests. Missing authority or dependencies produce a blocked assignment, never fabricated PASS.

## 6. Implementation mission cards

### G01 — Repository audit and architecture readiness

Official mapping: Official Phases 0–4 baseline; audit supplements Phase 5, no renumbering. Current Mission 00 delivers planning only. A separate review assignment precedes implementation.

#### TC-EX-G01-M01 — Repository checkpoint and traceability

1. **Mission ID:** TC-EX-G01-M01.
2. **Objective:** Repository checkpoint and traceability.
3. **Exact requirements:** TC-MR-P01/P05–P08, Q09; PR-10.
4. **Existing implementation to reuse:** AGENTS.md; existing status, requirements and evidence reports.
5. **Likely files/modules:** docs/TRADECORE_EXECUTION_PHASES.md; docs/{PROJECT_STATUS,ROADMAP,DECISIONS,DEVELOPER_HANDOFF}.md. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** None.
7. **Approved scope:** Authorized Mission 00 documentation only: Record actual Git/files, authority, coverage and bounded backlog; this Mission 00.
8. **Exclusions:** Application changes; tests/build execution; new approvals; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Documentation: verify links, mission IDs, requirement mapping and preserved bytes. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Reproducible checkpoint; incoming inventory preserved; all later gates explicit.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G01-M02 — Independent account-foundation review

1. **Mission ID:** TC-EX-G01-M02.
2. **Objective:** Independent account-foundation review.
3. **Exact requirements:** TC-MR-K01–K04, H02/H09, EV01–EV02; AF01–AF18; MR-AT-29.
4. **Existing implementation to reuse:** READ_ONLY_ACCOUNT_FOUNDATION_01.md; existing immutable observations and pure reconciliation.
5. **Likely files/modules:** src/TradeCore.Exchange.Abstractions/AccountSnapshot.cs; src/TradeCore.Application/Accounts/; tests/TradeCore.UnitTests/Account*; retained bin/ReadOnlyAccountFoundation01-20261203/. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G01-M01; eligible nonauthor and explicit review authorization.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Review existing source, callers, tests and retained provenance; issue scoped findings.
8. **Exclusions:** Reimplementation; credentials; venue selection; runtime wiring; independent acceptance by author; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Future offline Debug/Release account and full-unit reruns only if expressly included; no integration/DB run. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Attributed review verdict and limitations; no scope expansion.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; establish reviewer eligibility before any acceptance verdict.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G01-M03 — Owner dispositions and independent design review

1. **Mission ID:** TC-EX-G01-M03.
2. **Objective:** Owner dispositions and independent design review.
3. **Exact requirements:** TC-MR-Q06–Q07, M05; O06–O10, D06/D12 detail, S01–S04; DB16–DB18, SEC13–SEC14, OPS07–OPS09.
4. **Existing implementation to reuse:** Six existing Stage 3B.2 design documents and MR-OD-01–12.
5. **Likely files/modules:** docs/PHASE5_STAGE3B2_*; docs/PHASE5_STAGE3B_PENDING_DECISIONS.md. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G01-M02; explicit owner decisions for selected scope.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Resolve findings as documentation; record exact authority, environment and exclusions.
8. **Exclusions:** Invented decisions; approval by silence; code/SQL execution; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Design consistency and requirement/evidence review; no executable test required. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Owner dispositions and eligible architecture/security review leave a bounded implementable slice.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

### G02 — Financial foundation, exact accounting, reservations, security and Phase 5 closure

Official mapping: Official Phase 5; arithmetic Stages 1–4 and Stage 3B.0–3B.5 retained. Phase 5 remains incomplete until scoped financial, reservation and integrated paper evidence is independently accepted.

#### TC-EX-G02-M01 — Close remaining pure contract/conformance gaps

1. **Mission ID:** TC-EX-G02-M01.
2. **Objective:** Close remaining pure contract/conformance gaps.
3. **Exact requirements:** TC-MR-Q04–Q05/Q08, H09, L02–L03; Stage 3B.0/3B.1; A01–A20, AC02–AC07.
4. **Existing implementation to reuse:** Accepted offline participant, entry conformance and protected retention/R1.
5. **Likely files/modules:** src/TradeCore.Application/FinancialArithmetic/Reservations/; tests/TradeCore.UnitTests/Entry*; ProtectedDependencyRetentionTests.cs. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G01-M03; selected relevant policy dispositions.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Inventory remaining gaps; implement one explicitly assigned pure owned-fact gap per child mission.
8. **Exclusions:** Reopening accepted R1; generated ConfirmedFlat; protected consumption/release; Grow/ReplaceEpoch without separate approval; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Pure boundary/replay/expiry/cancel/fill races and caller-atomicity tests; offline only. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Gap matrix has exact implemented/rejected/deferred outcomes; existing accepted contracts unchanged.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G02-M02 — Canonical writer envelope and golden vectors

1. **Mission ID:** TC-EX-G02-M02.
2. **Objective:** Canonical writer envelope and golden vectors.
3. **Exact requirements:** TC-MR-Q01/Q03/Q05–Q06; DB03–DB04/DB16–DB18, AC06–AC07.
4. **Existing implementation to reuse:** Existing CanonicalNumbers/ExactJson; exact-reduce-fill-v1 and PDR-S1/PDR-W1.
5. **Likely files/modules:** src/TradeCore.Application/FinancialArithmetic/; proposed bounded outer codec module; tests/TradeCore.UnitTests/. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G02-M01; O10 codec scope approval.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Specify then implement one bounded outer envelope, preserving original inner grammars.
8. **Exclusions:** Changing accepted inner encodings; hash-only identity; generic financial writer; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Golden byte vectors, roundtrip, malformed Unicode/count/ratio/overflow and original-work-floor regressions. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Pinned version/byte order/NULL/time/constants; exact full-byte comparison and resource rejection.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G02-M03 — Executable schema and privilege specification

1. **Mission ID:** TC-EX-G02-M03.
2. **Objective:** Executable schema and privilege specification.
3. **Exact requirements:** TC-MR-Q02/Q06, M01/M04–M05, P05; DB01–DB03/DB07/DB13/DB15–DB18, SEC05/SEC07–SEC08.
4. **Existing implementation to reuse:** Stage 3B.2 32+10-table candidate, current EF mappings and unapplied paper SQL.
5. **Likely files/modules:** docs/PHASE5_STAGE3B2_DATABASE_DESIGN.md; docs/PHASE5_LEDGER_ROLE_PROVISIONING.sql; src/TradeCore.Infrastructure/Persistence/; src/TradeCore.DbMigrator/. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G02-M02; O10 and S01–S04 scope decisions.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Produce reviewed additive mappings/routines/constraints and whole-writer lock audit as artifacts.
8. **Exclusions:** Applying migrations, grants, backfill or cutover; treating existing SQL as approved deployment; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Static model/SQL and codec agreement checks; future real DB enforcement cases specified. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Every selected column/key/routine/privilege and failure path specified; 46-column provenance retained.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G02-M04 — Approved database preflight and provisioning gate

1. **Mission ID:** TC-EX-G02-M04.
2. **Objective:** Approved database preflight and provisioning gate.
3. **Exact requirements:** TC-MR-M01/M05, Q06–Q09; SEC06–SEC08, OPS05; Stage 3B.2 deployment gate.
4. **Existing implementation to reuse:** Existing DbMigrator preflight, ledger role review and test-target refusal.
5. **Likely files/modules:** src/TradeCore.DbMigrator/; docs/PHASE5_TEST_DATABASE_BOOTSTRAP.md; reviewed SQL from G02-M03. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G02-M03; separate explicit DB connection/provisioning/migration approvals and safe capacity/backup evidence.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: First read-only preflight; apply only exact separately approved target/identity/schema operations in individual child assignments.
8. **Exclusions:** Automatic migration; superuser API runtime; destructive reset; reading credentials in reports; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** After each approved mutation verify actual schema, effective privileges/denials and rollback using approved identities. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Safe exact target and separated runtime/migrator/test/admin/recovery identities proven; freeze lifted only as recorded.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G02-M05 — Restricted durable reservation participant

1. **Mission ID:** TC-EX-G02-M05.
2. **Objective:** Restricted durable reservation participant.
3. **Exact requirements:** TC-MR-Q04–Q08, H09; Stage 3B.3; AC01/AC06–AC07, DB04–DB09/DB14–DB15.
4. **Existing implementation to reuse:** Offline ReservationParticipation and accepted read-only numeric provider; synthetic caller marker pattern.
5. **Likely files/modules:** src/TradeCore.Application/FinancialArithmetic/Reservations/ReservationParticipation.cs; proposed Infrastructure transaction-bound adapter; tests/TradeCore.IntegrationTests/. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G02-M04; accepted required 3B.0/3B.1 and O06/O07/O10.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: One owned synthetic account/venue/domain, marker and retention-only participant, incremental per-table child slices.
8. **Exclusions:** Cash ledger; independent participant commit; release/replacement; Cross/Hedge; venue IO; enabling ExactFinancialDbContext.SaveChanges; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Approved real DB: whole-write-set rollback after each participant, duplicate/full-byte/source replay, independent-connection CAS/ownership races. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Entire marker/receipt/events/seal/audit/outbox commit together or none; original backing retained.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G02-M06 — Durable attempts and UNKNOWN resolution

1. **Mission ID:** TC-EX-G02-M06.
2. **Objective:** Durable attempts and UNKNOWN resolution.
3. **Exact requirements:** TC-MR-L05–L06, Q05/Q07; Stage 3B.4; DB10, OPS01/OPS03.
4. **Existing implementation to reuse:** Receipt-first offline replay, operation-control/attempt design.
5. **Likely files/modules:** proposed Infrastructure operation-control repository and worker; src/TradeCore.Application/FinancialArithmetic/Reservations/; tests/TradeCore.IntegrationTests/. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G02-M05; O06/O07/D06 exact approved limits.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Persist bounded attempt charge and resolve original outcomes across restart.
8. **Exclusions:** Blind retry; renewal of deadline/budget; missing receipt treated as abort proof; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Crash windows before/after charge and commit, known rollback vs lost ACK, exhaustion and changed-payload probes. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Original outcome resolved once; attempts remain charged; UNKNOWN cannot create a second writer.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G02-M07 — Recovery, concurrency and physical capacity

1. **Mission ID:** TC-EX-G02-M07.
2. **Objective:** Recovery, concurrency and physical capacity.
3. **Exact requirements:** TC-MR-Q07/Q09, L06; Stage 3B.4; DB11–DB12, OPS02/OPS04/OPS07–OPS09.
4. **Existing implementation to reuse:** Existing capacity harness, checkpoint design, preserved allocation failure.
5. **Likely files/modules:** tests/TradeCore.CapacityHarness/; proposed recovery verification module; tests/TradeCore.IntegrationTests/; Stage 3B.2 designs. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G02-M06; O08/D12/S03–S04 decisions; separate process-fault/restore authorization.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Bounded checkpoint/reconstruction, independently controlled expected head, verified former-writer isolation and measured limits.
8. **Exclusions:** Disk repair; old repository/backup access without authority; local hash as freshness proof; unapproved RPO/RTO; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Approved isolated crash/restore schedules, stale 900 vs 950, witness 940 tail uncertainty, live-old-writer denial; allocation/capacity observations. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Restore holds until independent freshness/isolation evidence; resource claims bounded by measurements; allocation cause either proven or remains open.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G02-M08 — Independent durable reservation acceptance

1. **Mission ID:** TC-EX-G02-M08.
2. **Objective:** Independent durable reservation acceptance.
3. **Exact requirements:** TC-MR-Q04–Q09; Stage 3B.5; OPS06; all applicable AC/DB/SEC/OPS rows.
4. **Existing implementation to reuse:** All retained accepted offline reports plus G02-M05–07 evidence.
5. **Likely files/modules:** docs/PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md; new scoped review report; source/evidence manifests. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G02-M07; eligible independent reviewer.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Review selected reservation scope and evidence, reconcile each required row.
8. **Exclusions:** Self-acceptance; accepting unsupported capabilities or physical guarantee by inference; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Independent source/identity/forced-schedule review and authorized focused reproduction. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** No unresolved P0/P1/P2 in selected scope; excluded/unrun rows remain explicit.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G02-M09 — Exact ledger and settlement integration

1. **Mission ID:** TC-EX-G02-M09.
2. **Objective:** Exact ledger and settlement integration.
3. **Exact requirements:** TC-MR-Q01–Q05, H10, J05; arithmetic Stage 4; AC08, DB02–DB05/DB13, SEC05; MR-AT-36.
4. **Existing implementation to reuse:** Accepted exact settlement oracle; PaperTransactionGuard; 46-column partition.
5. **Likely files/modules:** src/TradeCore.Application/FinancialArithmetic/Settlement/; src/TradeCore.Domain/PaperLedger.cs; src/TradeCore.Application/Paper/PaperTransaction.cs; proposed exact persistence companions. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G02-M08; separate Stage 4 schema/template/admin/migration authority.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Split into reviewed child missions: concrete cash/subsidiary schema, one operation template, per-fill integration, audited admin funding/deficit settlement.
8. **Exclusions:** Arbitrary balanced journal API; rounded-average reconstruction; silent deficit repayment; universal Forex unit assumptions; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Exact partition telescoping, signed-floor/1⁄3 residual, fee-once, forged balanced posting rejection; approved DB conservation/rollback/ownership races. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Full actual-fill/cost/margin/PnL/fee/residual/deficit write-set sealed atomically; wide values retain provenance.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G02-M10 — Complete bounded paper adapter and lifecycle

1. **Mission ID:** TC-EX-G02-M10.
2. **Objective:** Complete bounded paper adapter and lifecycle.
3. **Exact requirements:** TC-MR-A04, K01–K04, L01/L03–L05, J05–J06, M03; original Phase 5 paper deliverables.
4. **Existing implementation to reuse:** PaperMarketSimulator, PaperOrderStateMachine, precision guards, PositionActionCoordinator; observation port.
5. **Likely files/modules:** src/TradeCore.Exchange.Paper/; src/TradeCore.Exchange.Abstractions/; src/TradeCore.Application/Risk/PositionActionCoordinator.cs; tests/TradeCore.UnitTests/Paper*; tests/TradeCore.IntegrationTests/. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G02-M09; reviewed synthetic linear-USDT metadata/policy and explicit original Phase 5 paper scope.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Per-operation child missions for owned Market/Limit submit, fill/cancel, positions, protection and partial/full close against exact durable store.
8. **Exclusions:** Real venues; automatic signal orchestration; Cross/Hedge/Forex economics; unsupported calls return unsupported; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Deterministic liquidity/partial/gap/replay/OCO/manual races; approved DB end-to-end account/order/fill/position/protection/ledger consistency. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Concrete paper adapter complete in declared capability set; no unsupported capability advertised or live path registered.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G02-M11 — Phase 5 closure review

1. **Mission ID:** TC-EX-G02-M11.
2. **Objective:** Phase 5 closure review.
3. **Exact requirements:** TC-MR-P07, Q01–Q09, K01–K04; original Phase 5 acceptance.
4. **Existing implementation to reuse:** Accepted prior scoped artifacts, G01-M02 and G02-M01–10.
5. **Likely files/modules:** docs/PROJECT_STATUS.md; docs/ROADMAP.md; docs/DEVELOPER_HANDOFF.md; new Phase 5 closure report. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G02-M10; all required preceding gates; nonauthor review and owner disposition.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Reconcile original Phase 5 deliverables to actual independently accepted evidence.
8. **Exclusions:** Declaring complete with pending required DB/security/recovery/financial/paper gates; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Independent end-to-end evidence review; authorized final acceptance checks; deferred external modes explicit. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Owner-recognized exact Phase 5 closure or request changes; no automatic Phase 6 start.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

### G03 — Cryptocurrency, Forex, market data and exchange-account integrations

Official mapping: Phase 5 extension contracts, Phase 9 venue work; new market capabilities remain explicitly scoped. Design can be prepared after G01-M03 when authorized; implementation waits for G02-M11 unless owner explicitly directs an earlier bounded exception.

#### TC-EX-G03-M01 — Trusted instruments and market-data snapshots

1. **Mission ID:** TC-EX-G03-M01.
2. **Objective:** Trusted instruments and market-data snapshots.
3. **Exact requirements:** TC-MR-A01–A04, AR04; PR-04/07; MR-AT-17.
4. **Existing implementation to reuse:** ContractSpecifications, PaperInstrumentSnapshot, DecimalPrecision and RiskCalculator.
5. **Likely files/modules:** src/TradeCore.Exchange.Abstractions/; src/TradeCore.Exchange.Paper/PaperInstrumentPrecision.cs; proposed Infrastructure market-data adapter. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G02-M11; market/product and source scope approved.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Versioned canonical identity, tick/step/minimum/cost/freshness ports and synthetic fixture adapter.
8. **Exclusions:** Guessing instrument identity by spelling; unverified endpoint; execution; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Tick/step extremes, stale/gap/revision/unknown capability, same-symbol different-product tests; offline adapter contract integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Every normalized fact has trusted source/version/unit; stale or ambiguous facts cannot authorize growth.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G03-M02 — Owned accounts and credential administration

1. **Mission ID:** TC-EX-G03-M02.
2. **Objective:** Owned accounts and credential administration.
3. **Exact requirements:** TC-MR-A03, K05, M02/M04–M05; PR-08; SEC06/SEC10.
4. **Existing implementation to reuse:** ExchangeAccount scaffold, AccountBinding, Identity owned query patterns.
5. **Likely files/modules:** src/TradeCore.Domain/Entities.cs; src/TradeCore.Api/; proposed Infrastructure credential service and owned account repository. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G03-M01; O10/S02 custody and account-mode decisions; separate DB authority.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Owned multi-account metadata API and reviewed credential-envelope lifecycle as separate child assignments.
8. **Exclusions:** Reading actual credentials during planning; browser decrypt endpoint; withdrawal rights; runtime trading; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Cross-owner API/FK denial, envelope substitution/rotation/redaction and missing key behavior; approved local fixture integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** No plaintext credentials returned/logged; server ownership and least venue rights enforced.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G03-M03 — First read-only venue provider

1. **Mission ID:** TC-EX-G03-M03.
2. **Objective:** First read-only venue provider.
3. **Exact requirements:** TC-MR-K01–K05, A03; PR-08; AF scope plus future transport evidence.
4. **Existing implementation to reuse:** Independently reviewed account foundation and deterministic test provider.
5. **Likely files/modules:** src/TradeCore.Exchange.Abstractions/AccountSnapshot.cs; src/TradeCore.Application/Accounts/; proposed Infrastructure provider; contract tests. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G03-M02; owner selects venue/product; official mapping review and separate credential/network approval.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: One venue read-only balances/positions/open-order pages; actual-fill facts use a separately versioned reviewed extension.
8. **Exclusions:** Order calls, leverage/mode changes, funding, release or interpreting missing row as flat; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Recorded/synthetic pagination/auth/rate/timeout/disconnect/replay tests; controlled read-only integration only when expressly authorized. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Coherent complete owned snapshot or typed conservative failure; provider does not publish financial authority.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G03-M04 — Forex model and additional venue contracts

1. **Mission ID:** TC-EX-G03-M04.
2. **Objective:** Forex model and additional venue contracts.
3. **Exact requirements:** TC-MR-A01–A03, H06–H08, Q01/Q03; PR-07/08.
4. **Existing implementation to reuse:** Existing market-independent ports and exact arithmetic primitives.
5. **Likely files/modules:** proposed Application Forex valuation/settlement module; Exchange.Abstractions; tests/TradeCore.UnitTests/. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G03-M03; selected broker/product/conversion/margin/swap economics and specific approval.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: First design one Forex product and FX conversion/cost oracle; then separately bounded adapters per LBank/Ourbit/other approved venue.
8. **Exclusions:** Copying linear-USDT equations to Forex; presumed API/licensing support; Hedge/quanto/inverse without design; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Pip/lot/multiplier/FX direction/holiday-swap and stale-conversion unit tests; adapter conformance integration with approved fixtures. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Separate reviewed financial model; unsupported products reject; each venue earns independent capability evidence.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

### G04 — Multiple signal channels, ingestion, parsing and signal management

Official mapping: Official Phase 6; outbound Telegram remains Phase 8. Phase 5 closure and approved source rights precede Phase 6 implementation.

#### TC-EX-G04-M01 — Channel registry and owned subscriptions

1. **Mission ID:** TC-EX-G04-M01.
2. **Objective:** Channel registry and owned subscriptions.
3. **Exact requirements:** TC-MR-B01–B02, M04, O03, AR03; PR-13/16; MR-AT-13.
4. **Existing implementation to reuse:** SignalSource/SignalSubscription entities; owned risk-policy endpoints.
5. **Likely files/modules:** src/TradeCore.Domain/Entities.cs; proposed Application Sources and API source endpoints; Infrastructure persistence. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G02-M11; G03-M01; MR-OD-01/12 selected list/rights policy.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Versioned multiple channels, owned subscriptions, enable/disable, allowlist/denylist and action-specific eligibility.
8. **Exclusions:** Subscription as financial authority; undocumented collection; implicit dual-list precedence; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Owned CRUD/list/cursor and source-policy conflict tests; approved persistence/API integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Disabled/denied/unauthorized source cannot admit new signals; existing protection retained.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G04-M02 — Bounded ingestion and immutable revisions

1. **Mission ID:** TC-EX-G04-M02.
2. **Objective:** Bounded ingestion and immutable revisions.
3. **Exact requirements:** TC-MR-B03–B05, P08, AR01; PR-01/13/16.
4. **Existing implementation to reuse:** Inbox/Outbox scaffolds and independent Phase 4 patterns.
5. **Likely files/modules:** proposed Infrastructure ingestion adapters/workers; SignalMessage persistence; API webhook endpoints. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G04-M01; each source transport/rights authorization.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Separate child missions for signed webhook, Bot API and authorized MTProto; preserve original message/edit/cancel/receipt.
8. **Exclusions:** Credentials or real message access without approval; parser/execution inside transport; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Signature/replay/rate/size, duplicate/reordered edit/delete, restart/timeout tests; synthetic transport integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Stable owned original identity/deadline and immutable revision history; retries do not duplicate logical input.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G04-M03 — Independent deterministic signal parser

1. **Mission ID:** TC-EX-G04-M03.
2. **Objective:** Independent deterministic signal parser.
3. **Exact requirements:** TC-MR-C04–C05, B06, AR02; PR-01/15.
4. **Existing implementation to reuse:** Domain signal scaffolds and existing exact decimal parsing.
5. **Likely files/modules:** proposed Application Signals/Parsing module; tests/TradeCore.UnitTests/; parser fixture corpus. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G04-M02; reviewed supported grammar and normalization contracts.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Extract venue/product/side/Market–Limit/entries/ranges/stages/SL/TP/risk/leverage/margin with explicit missing/invalid/ambiguous provenance.
8. **Exclusions:** MessageBuilder dependency; AI-authorized trading; silently guessed values; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Multiformat English/Persian, culture/Unicode, malformed precision, edits and ambiguity fixtures; ingestion-parser contract tests. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Deterministic versioned output; original message preserved; parser has no financial/credential/transport authority.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G04-M04 — Unified signal history and conflicts

1. **Mission ID:** TC-EX-G04-M04.
2. **Objective:** Unified signal history and conflicts.
3. **Exact requirements:** TC-MR-B05–B06, C01/C05, D03, L02, AR07; PR-15/16; MR-AT-14/30.
4. **Existing implementation to reuse:** Existing entry eligibility/cancellation conformance and validated parser facts.
5. **Likely files/modules:** proposed Application SignalManagement; API signal/history endpoints; Infrastructure immutable history. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G04-M03; approved duplicate/conflict/deadline equality policies.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Owned common pipeline for manual/external/internal proposals with stable parent and original receipt.
8. **Exclusions:** Automatic execution; same-instrument opposite-parent merge; renewing parent budget/expiry; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Duplicate across origins, conflicting LONG/SHORT, edits/manual-delay/deadline races and cross-user tests; API/persistence integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** One logical signal history; revisions do not renew deadlines/budgets; every origin proceeds through mandatory future admission.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

### G05 — Indicator Engine, Strategy Engine and backtesting

Official mapping: Preserved PR-05 extension; no replacement for official Phases 6–7. Trusted data and unified signal contracts accepted before executable strategy work.

#### TC-EX-G05-M01 — Versioned indicator engine

1. **Mission ID:** TC-EX-G05-M01.
2. **Objective:** Versioned indicator engine.
3. **Exact requirements:** TC-MR-C01–C02, AR05; PR-05.
4. **Existing implementation to reuse:** Exact numeric/data ports from G03-M01; no current indicator engine found.
5. **Likely files/modules:** proposed Application Indicators; tests/TradeCore.UnitTests/; owned parameter API. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G04-M04; G03-M01; owner selects indicator algorithms/parameters.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: One algorithm per child mission with versioned inputs, warmup and explicit missing/stale behavior.
8. **Exclusions:** Unselected trading strategy; source fetch inside calculator; execution authority; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Known-series vectors, warmup/gap/stale/revision/determinism, precision/resource boundaries; data-contract integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Reproducible bounded indicator output with provenance and no financial side effects.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G05-M02 — Versioned strategy evaluator

1. **Mission ID:** TC-EX-G05-M02.
2. **Objective:** Versioned strategy evaluator.
3. **Exact requirements:** TC-MR-C01–C02, B06, M04, AR06; PR-05/15/16.
4. **Existing implementation to reuse:** Indicator outputs and unified signal-management contract.
5. **Likely files/modules:** proposed Application Strategies; owned versioned configuration API. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G05-M01; approved rule/combination/conflict semantics.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: One configurable rule family and multiple saved owned strategy versions.
8. **Exclusions:** Bypass of common risk/capital; implicit algorithm/default parameters; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Deterministic trigger/no-trigger, duplicate/version/stale data, owned settings and conflicting-intent tests; unified-pipeline integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Only proposed signals emitted; same audit/admission boundary as external signals.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G05-M03 — Reproducible backtest runner

1. **Mission ID:** TC-EX-G05-M03.
2. **Objective:** Reproducible backtest runner.
3. **Exact requirements:** TC-MR-C03, O04–O05, AR06; PR-05/14.
4. **Existing implementation to reuse:** Paper matcher, strategy evaluator, exact financial oracle.
5. **Likely files/modules:** proposed Application Backtesting; bounded offline harness and result provenance store. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G05-M02; accepted simulation cost/liquidity/time model.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: One versioned dataset/window/strategy paper evaluation before broader parameter search.
8. **Exclusions:** Real accounts/orders; look-ahead data; backtest result labelled actual performance; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Known event-time sequences, latency/cost/gap/partial fill and no-look-ahead tests; deterministic replay integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Dataset/config/engine versions reproduce result; incomplete assumptions displayed; no execution authority.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

### G06 — User personalization, risk policies and trading configuration

Official mapping: Phase 3 reuse; advanced PR-01–PR-16 capabilities before official Phase 7. Every policy value, event definition and precedence remains blocked until its exact owner disposition.

#### TC-EX-G06-M01 — Saved profiles and policy resolution

1. **Mission ID:** TC-EX-G06-M01.
2. **Objective:** Saved profiles and policy resolution.
3. **Exact requirements:** TC-MR-D01–D04, H01/H04–H06/H11, L01, N03, M04; PR-01/11/16; MR-AT-15–20.
4. **Existing implementation to reuse:** RiskProfile/RiskPolicy, existing profiles/source-policy/preview API; corrected RiskCalculator.
5. **Likely files/modules:** src/TradeCore.Application/Risk/; src/TradeCore.Api/RiskEndpoints.cs; proposed owned versioned policy resolver. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G05-M03; MR-OD-01/04 and explicit scope decisions.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Independent crypto/Forex, LONG/SHORT/BOTH, Market/Limit, risk/leverage/source/strategy and multiple saved profiles; preserve valid supplied prices; exact minimum-R:R filtering.
8. **Exclusions:** Treating preview as admission; below-minimum override; invented strategy/channel precedence or numeric defaults; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Scope-resolution matrix, missing-vs-invalid fallback, inclusive arbitrary-ratio and ownership/version conflict tests; API integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Effective policy explains original/selected values and reasons; user/system hard limits remain binding.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G06-M02 — Atomic quotas, periods, streaks and cooldown

1. **Mission ID:** TC-EX-G06-M02.
2. **Objective:** Atomic quotas, periods, streaks and cooldown.
3. **Exact requirements:** TC-MR-E01–E08, F01–F09, G, AR08; PR-06/16; MR-AT-01–12; M00-X01–X02.
4. **Existing implementation to reuse:** Existing daily preview checks and exact transaction authority; not complete period enforcement.
5. **Likely files/modules:** proposed Application Admission/PeriodPolicies; persistence counters/authority heads; owned API. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G06-M01; MR-OD-02/03/10 plus M00-X decisions; accepted durable store.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Child missions by counter family, six financial gates, consecutive-loss halt and cooldown; distinguish received/accepted/submitted/filled/open/partial/full.
8. **Exclusions:** Closed-trade cap blocking valid exits; budget reset by Play/config change; monthly/yearly profit gates by analogy; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Concurrent final-slot and period-boundary/late-event/timezone/config-change/restart tests; actual approved DB aggregate races. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** All configured scopes apply coherently to filled/pending/UNKNOWN; no duplicate count or cross-user consumption.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G06-M03 — Cross/Isolated and staged allocation

1. **Mission ID:** TC-EX-G06-M03.
2. **Objective:** Cross/Isolated and staged allocation.
3. **Exact requirements:** TC-MR-H07–H09, I01–I03, D02–D04; PR-02/16; MR-AT-21–23.
4. **Existing implementation to reuse:** Four-dimensional reservations, parent lifetime grants; accepted 30/70 and 20/30/50 directions.
5. **Likely files/modules:** src/TradeCore.Application/FinancialArithmetic/Reservations/; proposed capital/stage evaluators; exact persistence adapter. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G06-M02; MR-OD-05/06 and reviewed applicable market model.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Separate child missions: configured Cross gate, segregated Isolated backing, staged risk allocation; each financial transition independently reviewed.
8. **Exclusions:** Unapproved N/equality; double pledge; recycled lifetime risk; Hedge or automatic replacement; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Boundary-N and pool-admission races, exact remainders, partial/late fills and failed stage transition tests; durable conservation integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** One parent budget, exact domain separation, no unsupported collateral offset or loss of protection.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G06-M04 — Exit and market-filter policy configuration

1. **Mission ID:** TC-EX-G06-M04.
2. **Objective:** Exit and market-filter policy configuration.
3. **Exact requirements:** TC-MR-J01–J06, H04–H05, N03; PR-01/03/09; MR-AT-24–27; M00-X03–X05.
4. **Existing implementation to reuse:** PositionAction validation, risk models and existing protection scaffolds.
5. **Likely files/modules:** proposed Application ProtectionPolicies/MarketFilters; versioned settings API; frontend schema contract. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G06-M03; MR-OD-04/07–09; M00-X policies approved.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Separate bounded policy children: multi-TP percentages, SL fallback, breakeven, trailing, momentum, time/adverse exits, spread/volatility/news filters, symbol/leverage restrictions.
8. **Exclusions:** Activating lifecycle workers; chosen TP count/percentages/thresholds/algorithms without approval; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Exact allocation-total/minimum-residual validation, trigger/freshness/gap and policy-transition tests; API version/ownership integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Every optional rule explicit/versioned; missing required policy blocks relevant capability; no numerical default invented.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

### G07 — Paper execution, orders, positions and complete trade lifecycle

Official mapping: Official Phase 7 orchestration; original Phase 5 paper adapter already accepted in G02. Phase 6 and required policy/data contracts accepted, then separately authorize paper-only orchestration.

#### TC-EX-G07-M01 — Committed intents and manual confirmation

1. **Mission ID:** TC-EX-G07-M01.
2. **Objective:** Committed intents and manual confirmation.
3. **Exact requirements:** TC-MR-L01–L03/L05, H06, M03–M04; PR-15; MR-AT-30.
4. **Existing implementation to reuse:** Accepted paper adapter/store and unified signal/policy/risk ports.
5. **Likely files/modules:** proposed Application Execution caller; API confirmation endpoints; Infrastructure Outbox/Inbox worker. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G06-M04; accepted official Phase 6 and all mandatory admission policies.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: One paper automatic/manual-confirmation path that revalidates current owned facts then commits intent.
8. **Exclusions:** Real orders; stale preview as authority; renewed receipt/deadline; direct source-to-adapter call; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Expired/edited/revoked/duplicate confirmation, concurrent Stop and final admission; approved end-to-end transactional integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Only committed owned current intent dispatches; no second budget or outbox intent.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G07-M02 — Order dispatch and fill reconciliation

1. **Mission ID:** TC-EX-G07-M02.
2. **Objective:** Order dispatch and fill reconciliation.
3. **Exact requirements:** TC-MR-L03–L06, K03–K04, Q03–Q05, AR09/AR11; MR-AT-31.
4. **Existing implementation to reuse:** Paper state machine/matcher, receipt/attempt control, exact fill-source uniqueness.
5. **Likely files/modules:** proposed Infrastructure paper execution worker; Application order/fill lifecycle; exact store. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G07-M01; approved retry/reconciliation/emergency policy.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Paper Market/Limit, partial/late fill/cancel, pending/UNKNOWN and position accounting across worker restart.
8. **Exclusions:** Blind UNKNOWN resubmit; missing order treated terminal; double posting/fee; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Reordered duplicate events, lost ACK, cancel-vs-fill, worker crash/takeover and stale policy tests; independent committed observations. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Truthful fill/fee-once lifecycle; pending/UNKNOWN resources retained; state matches exact ledger.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G07-M03 — Protection and manual reduction runtime

1. **Mission ID:** TC-EX-G07-M03.
2. **Objective:** Protection and manual reduction runtime.
3. **Exact requirements:** TC-MR-J01–J06, L04/L06, H10; PR-03/09; MR-AT-24–27/31/36.
4. **Existing implementation to reuse:** PositionActionCoordinator and accepted exact reduce oracle; G06-M04 policies.
5. **Likely files/modules:** proposed Application protection coordinator; paper worker/adapter; owned close API. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G07-M02; reviewed native/emulated protection and close grammar.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: One exit rule per child mission: multi-TP partial, SL, breakeven/trailing/momentum, time/adverse, manual partial/full.
8. **Exclusions:** Over-close/reversal; unverified replacement/release; rewriting prior fills; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** SL/TP/manual simultaneous schedules, partial target fills, restart/gap/UNKNOWN replacement, deficit and fee tests; durable integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Actual residual stays covered through verified transitions; every close idempotent and authorized.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G07-M04 — Stop/Play, emergency and paper acceptance

1. **Mission ID:** TC-EX-G07-M04.
2. **Objective:** Stop/Play, emergency and paper acceptance.
3. **Exact requirements:** TC-MR-G01–G04, F07, L06, M03; D03/D05/D11; MR-AT-28.
4. **Existing implementation to reuse:** Authority causes, exact reservations, accepted paper order/protection paths.
5. **Likely files/modules:** proposed Application controls; API stop/play endpoints; workers; new paper acceptance report. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G07-M03; MR-OD-10 and emergency authority/envelope decisions.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Authenticated scoped Stop/Play plus separately bounded emergency policy and independent complete paper review.
8. **Exclusions:** Automatic flattening without authority; clearing unrelated causes; resetting counters; live activation; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Stop-vs-submit/fill, Play with weekly/deficit/recovery causes, queued restart and emergency failures; full paper lifecycle integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Growth held while authorized exits/protection continue; no queued replay loophole; independent scoped acceptance.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

### G08 — Professional frontend and dashboard

Official mapping: Official Phase 8 frontend/SignalR, preserving deferred Phase 2 browser verification. UI design/contracts may be prepared separately with explicit authority; implementation follows predecessors or an explicit bounded exception.

#### TC-EX-G08-M01 — Application shell, auth and design system

1. **Mission ID:** TC-EX-G08-M01.
2. **Objective:** Application shell, auth and design system.
3. **Exact requirements:** TC-MR-N01–N02/N04, P02/P06, M01; MR-AT-33.
4. **Existing implementation to reuse:** Existing page/actions/layout/globals, next-intl dictionaries and localization test.
5. **Likely files/modules:** frontend/tradecore-web/src/app/; src/i18n/; messages/; tests/; package.json. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G07-M04 for normal sequence; accepted API contracts; any earlier UI slice needs explicit owner direction.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Reusable responsive navigation/forms/tables/theme controls; complete deferred auth browser verification and persisted language/direction.
8. **Exclusions:** Trading calculations in browser; installing requested UI libraries without authority; marking cookie presence authenticated proof; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Authorized lint/types/build/localization tests; real browser auth/refresh/logout/failure, fa/en RTL/LTR, keyboard and small-screen checks. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Auth state derives trusted session; no secret exposure; shell verified on recorded viewport/theme/locale matrix.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G08-M02 — Dashboard, accounts, channels and signals UI

1. **Mission ID:** TC-EX-G08-M02.
2. **Objective:** Dashboard, accounts, channels and signals UI.
3. **Exact requirements:** TC-MR-N02–N04, A03, B01–B06, K; PR-08/16.
4. **Existing implementation to reuse:** G08-M01 shell and accepted owned account/source/signal APIs.
5. **Likely files/modules:** frontend/tradecore-web/src/app/ proposed dashboard/accounts/channels/signals routes; shared components. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G08-M01; G03-M02–03/G04-M04 APIs.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Separate page missions for dashboard observations, multi-account metadata, channels/subscriptions and signal revision history.
8. **Exclusions:** Mock data labelled real; credentials returned; mutation where API unavailable; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Owned API contract tests; browser loading/empty/stale/error/forbidden/pagination/locale/responsive checks per page. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** All read models identify source/freshness/unavailable state; foreign data never renders.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G08-M03 — Indicators, strategies, configuration and risk UI

1. **Mission ID:** TC-EX-G08-M03.
2. **Objective:** Indicators, strategies, configuration and risk UI.
3. **Exact requirements:** TC-MR-C02–C03, N03–N04, D–J; PR-01–PR-06/11/16.
4. **Existing implementation to reuse:** Accepted versioned settings/profile/strategy/backtest APIs and shared forms.
5. **Likely files/modules:** frontend/tradecore-web/src/app/ proposed strategies/indicators/settings/risk/backtests routes. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G08-M02; G05/G06 APIs and approved value/precedence definitions.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Independent market/user/channel/strategy profile forms, rules, counters/period causes and safe risk preview display.
8. **Exclusions:** Invented defaults; frontend admission/math; hiding inherited policy or ambiguous value; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Server validation/version-conflict/ownership; browser enum/decimal-string/localized display/accessibility and saved-profile tests. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Effective policy/reason is clear; unavailable/unapproved capabilities disabled; preview conveys no execution permission.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G08-M04 — Orders, positions, history and real-time UI

1. **Mission ID:** TC-EX-G08-M04.
2. **Objective:** Orders, positions, history and real-time UI.
3. **Exact requirements:** TC-MR-N02–N04, L/J/G, P06; MR-AT-31/33.
4. **Existing implementation to reuse:** Accepted paper lifecycle APIs and authentication; current frontend has no real-time implementation.
5. **Likely files/modules:** frontend/tradecore-web/src/app/ proposed orders/positions/history/controls routes; proposed API SignalR/read-model bridge. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G08-M03; G07-M04; reviewed SignalR authorization/version contract.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Separate read pages, confirmation/partial/full-close controls, Stop/Play, then owned real-time projection subscriptions.
8. **Exclusions:** SignalR as command authority; optimistic close as confirmed fact; cross-user broadcast; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Event gap/duplicate/reconnect/version replay and current-owner subscription tests; browser race/stale confirmation/history filters. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** UI reconciles committed snapshots after gaps; pending/UNKNOWN shown; exact financial strings and all stop causes preserved.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

### G09 — Discover, analytics, messaging, administration and reporting

Official mapping: PR-12–PR-15 extensions; Phase 4 reuse and Phase 8 Telegram, operational admin precedes production. Requires accepted provenance, action-specific source rights and paper/actual data classification.

#### TC-EX-G09-M01 — Discover and source eligibility

1. **Mission ID:** TC-EX-G09-M01.
2. **Objective:** Discover and source eligibility.
3. **Exact requirements:** TC-MR-O01–O03/O06, B02, M04; PR-12/13/15; MR-AT-34.
4. **Existing implementation to reuse:** G04 source registry/subscriptions and owned UI patterns.
5. **Likely files/modules:** proposed Application Discover/SourceEligibility; API catalog; frontend discover/provider routes. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G08-M04; MR-OD-12 selected rights/governance.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Catalog/filter/favorite/profile/compare/subscription with separate action-specific eligibility.
8. **Exclusions:** Assuming candidate API/license availability; scraping restricted/private content; popularity grants execution; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Rights expiry/revocation, missing evidence/filter/pagination and cross-user favorites tests; API/UI integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Display/subscription/collection/processing/ingestion/execution permissions remain independently proven.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G09-M02 — Analytics, rankings and reports

1. **Mission ID:** TC-EX-G09-M02.
2. **Objective:** Analytics, rankings and reports.
3. **Exact requirements:** TC-MR-O04–O06, C03, N02, AR12; PR-14; MR-AT-34.
4. **Existing implementation to reuse:** Exact ledger/fill history, backtest provenance and versioned reporting contracts.
5. **Likely files/modules:** proposed Application Analytics/Reports; owned report APIs; frontend analytics/report routes. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G09-M01; approved metrics/cohorts/windows/weights and accessible data rights.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: One metric family per child mission, then separately reviewed ranking/comparison and bounded export.
8. **Exclusions:** Invented missing trades; mixing paper/backtest/provider-reported/verified actual; guarantees from history; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Known PnL/cost/drawdown/streak fixtures, missing/sample/bias/confidence and cohort tests; exact API/export reconciliation. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Five evidence classes labelled separately; methodology/data version reproduce results; rankings cannot bypass risk.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G09-M03 — Notifications and outbound Telegram

1. **Mission ID:** TC-EX-G09-M03.
2. **Objective:** Notifications and outbound Telegram.
3. **Exact requirements:** TC-MR-P03–P04, N01–N02, C05, M04.
4. **Existing implementation to reuse:** TradeCore.Messaging templates/MessageBuilder, InAppNotificationChannel and NotificationProcessor.
5. **Likely files/modules:** src/TradeCore.Messaging/; src/TradeCore.Infrastructure/Messaging/; src/TradeCore.Api/Notification*; proposed Telegram channel; frontend notifications route. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G09-M02; separately authorized Telegram destination/credential/message-send scope.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Reuse existing in-app delivery; separate adapter escaping/splitting/keyboards and owned notification/preferences UI.
8. **Exclusions:** Parser in MessageBuilder; financial mutation from notification delivery; sending real messages during development without authority; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Existing template/localization/dedup regressions; synthetic Telegram escaping/size/retry/preferences and API/UI tests. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Transport-neutral messages; owned outbox dedupe; no raw secrets; real delivery only within explicit authorization.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G09-M04 — Administration, audit and operational reporting

1. **Mission ID:** TC-EX-G09-M04.
2. **Objective:** Administration, audit and operational reporting.
3. **Exact requirements:** TC-MR-M01/M04–M05, H10, P06–P07; SEC03/SEC05/SEC11.
4. **Existing implementation to reuse:** Identity roles, admin/status placeholder, narrow audited funding/deficit templates.
5. **Likely files/modules:** proposed API admin/report endpoints; Infrastructure audit views; frontend admin route. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G09-M03; approved admin scopes, step-up/audit/retention.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Separate user/role/health/audit/report read pages and explicitly authorized narrow financial-admin operations.
8. **Exclusions:** Generic balance edit; arbitrary journal; account takeover; audit deletion; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Current-role/revocation/step-up/cross-scope denial, immutable audit and admin funding/deficit tests; browser/API integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Server-derived administrator and exact amount/reason/key; success audit atomic; ordinary runtime denied.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

### G10 — Live exchange/broker integrations and production readiness

Official mapping: Official Phase 9 live integrations, then official Phase 10 production readiness. No live submission follows from planning, a read-only provider, sandbox evidence or paper acceptance.

#### TC-EX-G10-M01 — Official venue capability and execution design

1. **Mission ID:** TC-EX-G10-M01.
2. **Objective:** Official venue capability and execution design.
3. **Exact requirements:** TC-MR-A03–A04, K05, L04–L06, M02–M03; PR-08.
4. **Existing implementation to reuse:** Accepted exchange-independent ports, read-only mapping and paper evidence.
5. **Likely files/modules:** new per-venue official capability/mapping report; Exchange.Abstractions extension review; future Infrastructure venue adapter. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G09-M04; owner chooses first venue and research/network scope.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Verify official LBank/Ourbit or selected broker interfaces, product/precision/protection/idempotency and restrictions; one venue per assignment.
8. **Exclusions:** Assuming historical candidates still support required APIs; live credentials/orders; invented endpoints; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Recorded response/golden mapping contract tests; unsupported capability and network ambiguity design review. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Exact official source/version and supported operations documented; no live flag enabled.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G10-M02 — Controlled non-live venue adapter validation

1. **Mission ID:** TC-EX-G10-M02.
2. **Objective:** Controlled non-live venue adapter validation.
3. **Exact requirements:** TC-MR-K03–K05, L04–L06, M02–M04, Q05.
4. **Existing implementation to reuse:** G10-M01 reviewed mapping, deterministic transport fixtures and paper lifecycle.
5. **Likely files/modules:** proposed Infrastructure per-venue adapter; controlled contract/integration test harness. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G10-M01; separate venue/network/credential/sandbox authority and reviewed no-real-trade controls.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: One venue and operation at a time using recorded responses or officially supported non-live environment.
8. **Exclusions:** Assumed sandbox existence; real submission; uncontrolled account/margin/leverage change; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Auth/rate/timeouts/partial pages, duplicate/lost ACK/UNKNOWN, late fill/reconnect and protection capabilities; authorized controlled integration. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Adapter conforms without real trade; unsupported non-live facility remains blocked instead of substituted with live testing.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G10-M03 — Security, load and production recovery readiness

1. **Mission ID:** TC-EX-G10-M03.
2. **Objective:** Security, load and production recovery readiness.
3. **Exact requirements:** TC-MR-M01–M05, P01/P07–P08, Q07–Q09; official Phase 10; SEC/OPS obligations.
4. **Existing implementation to reuse:** Accepted reservation/recovery/paper/venue evidence, health checks and BackgroundService/outbox.
5. **Likely files/modules:** deployment/config artifacts; API readiness/observability; approved performance/fault harness; runbooks. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G10-M02; selected production custody/backup/incident/RPO/RTO/capacity and deployment authority.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Reviewed least privilege, secret custody, monitoring, restore/fencing, alerting, capacity and production configuration; child missions per gate.
8. **Exclusions:** Deployment/install/restore/migration without separate authority; claiming historical storage health resolved; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Independent security review; approved workload/native/DB/WAL/outbox capacity and restore drills; redaction/runtime/readiness tests. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Measured approved envelope and restore/isolation evidence; no unresolved blocking security/recovery findings; runbooks operationally owned.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

#### TC-EX-G10-M04 — Explicit live launch and staged operations acceptance

1. **Mission ID:** TC-EX-G10-M04.
2. **Objective:** Explicit live launch and staged operations acceptance.
3. **Exact requirements:** TC-MR-M03, A03, L06, Q07/Q09; official Phase 9 activation and Phase 10 release.
4. **Existing implementation to reuse:** G10-M01–03 reviewed evidence and paper acceptance; approved stop/emergency protocols.
5. **Likely files/modules:** future deployment/launch checklist and venue-specific enablement configuration; release evidence. “Proposed” paths/modules are future artifacts, not observed implementation.
6. **Dependencies:** G10-M03 plus explicit owner live-trading, exact account/product/limits, deployment and real-order authorization.
7. **Approved scope:** Future scope proposal; separate explicit assignment required: Only a separately authorized bounded launch with monitored reconciliation and independently reviewed expansion gates.
8. **Exclusions:** Treating this roadmap as real-trade authority; automatic broader venue/account rollout; all Mission 00 safety restrictions remain until separately authorized.
9. **Required unit/integration verification:** Exact checks selected in launch authorization; real-order tests only when explicitly permitted, plus rollback/hold/reconciliation evidence. All future checks remain PLANNED / NOT RUN here.
10. **Security/financial invariants:** I, limited to this mission's relevant boundaries; no broader acceptance implied.
11. **Acceptance criteria:** Owner accepts the exact live scope; ongoing Stop/protection/UNKNOWN and incident/recovery controls verified; no universal completion claim.
12. **Documentation updates:** D and the requirement/acceptance artifacts listed above; preserve historical evidence.
13. **Independent review:** R; required before implementation acceptance; planning review grants no runtime authority.
14. **Definition of Done:** Z plus this card's acceptance criteria; missing dependencies/authority block progression.

## 7. Requirement coverage and complete personalization

Canonical ranges below retain each individual original ID and classification in [master requirements](TRADECORE_MASTER_REQUIREMENTS.md). Referencing a range means all IDs in that inclusive domain range. The mission-card selections narrow implementation scope; this coverage index prevents omission. None of these mappings declares delivery.

| Canonical requirements | Primary missions |
|---|---|
| TC-MR-A01–A04; AR04/AR10 | G03-M01–04, G10-M01–02 |
| TC-MR-B01–B06; AR01–AR03/AR07 | G04-M01–04, G09-M01 |
| TC-MR-C01–C05; AR05–AR06 | G04-M03–04, G05-M01–03 |
| TC-MR-D01–D04 | G06-M01/M03; unsupported Hedge remains explicitly future |
| TC-MR-E01–E08 | G06-M02; all counters and aggregate scopes distinct |
| TC-MR-F01–F09 | G06-M02, G07-M04; six specified period gates, no inferred extra gates |
| TC-MR-G01–G04 | G06-M02, G07-M04 |
| TC-MR-H01–H11; AR08 | G06-M01–03, G02-M09, G07-M03 |
| TC-MR-I01–I03 | G06-M03 |
| TC-MR-J01–J06; AR09 | G06-M04, G07-M03 |
| TC-MR-K01–K05 | G01-M02, G03-M02–03, G07-M02 |
| TC-MR-L01–L06 | G02-M06–07/M10, G04-M04, G07-M01–04 |
| TC-MR-M01–M05 | G01-M03, G02-M03–08, G03-M02, G09-M04, G10-M03 |
| TC-MR-N01–N04 | G08-M01–04, G09-M02–04 |
| TC-MR-O01–O06 | G09-M01–02; candidates retained without assumed current rights |
| TC-MR-P01–P08 | G01-M01, G02-M03–11, G04-M02, G08-M01–04, G09-M03, G10-M03 |
| TC-MR-Q01–Q09; AR11 | G02-M01–11, G10-M03 |
| TC-MR-AR12 | G06-M01–04, G09-M02 |
| TC-MR-EV01–EV04 | Evidence labels only: section 1 and G01-M02; do not convert to whole-product completion |

PR-01–PR-16 and D01–D12/O01–O10/S01–S04 continue to map through the canonical inventory's preserved ID table and the mission cards. Original A01–A22 and all 56 AC/DB/SEC/OPS design acceptance rows remain in their matrix with original statuses. AF01–AF18 remain account-foundation author evidence; PDR/R1 acceptance retains its exact grammar/fingerprint scope. The 36 MR-AT-01–36 scenarios remain **PLANNED / NOT RUN**; this roadmap neither executes them nor changes their status. G02-M11 and G10-M03 must reconcile every applicable existing acceptance ID before closure, including any not selected in an earlier bounded card.

| Required user control | Delivery / unresolved semantics |
|---|---|
| Independent Crypto and Forex | G03-M01/M04 + G06-M01; product-specific valuation/collateral and independent policy scopes |
| Long / Short / Both | G06-M01; direction policy limits new exposure, retains valid opposite-side reductions |
| Market / Limit | G02-M10 and G07-M01–02; separate type/price validation and explicit supported capabilities |
| Cross / Isolated | G06-M03; Follow Signal, missing Isolated and unsupported reject/notify preserved; N/equality/economics open |
| Leverage, fixed/percent/custom monetary risk | G06-M01; independent risk/leverage source policies; hard limits binding, no silently raised budget |
| Multiple accounts / channels / strategies | G03-M02, G04-M01, G05-M02, G06-M01; all server-owned/versioned |
| Allowlists / denylists | G04-M01 + G06-M01; conflict/empty-list/precedence must be selected |
| Automatic / manual confirmation | G06-M01, G07-M01; confirmation rechecks live policy/deadline and is not a bypass |
| Daily new/opened trades and simultaneous positions | G06-M02; distinct event definitions with pending/UNKNOWN admission reservations |
| Received / accepted signals and closed-trade limits | G06-M02; received quota explicitly included; retries not counted as new logical events under selected policy; close caps never suppress authorized exits |
| Daily / weekly / monthly / yearly financial limits | G06-M02; six approved directions: daily profit/loss, weekly profit/loss, monthly loss, yearly loss. Other profit periods require owner decision |
| Consecutive losses / cooldown | G06-M02; M00-X01–02 below; count/reset/clock/scope/overlap policy unresolved |
| Multiple entry stages / allocation | G06-M03; one parent monetary-risk ceiling, accepted 30/70 and 20/30/50 directions; custom/N triggers/reallocation/remainders await decisions |
| Multiple TP / per-level partial percentages | G06-M04, G07-M03; count/sum/residual/minimum-close/rounding policy open |
| SL / breakeven / trailing | G06-M04, G07-M03; original effective protection retained until verified change; triggers/anchors/algorithms open |
| Missing SL / TP fallback | G06-M01/M04; fallback only corresponding missing valid field; valid supplied facts preserved; invalid/ambiguous explicit |
| Time-based / adverse-movement exits | G06-M04, G07-M03; M00-X03–04 below; threshold/units/time source and precedence open |
| Spread / volatility / news filters | G06-M04; M00-X05 below; licensed trusted inputs, freshness/outage/comparator/model decisions open |
| Symbol restrictions / leverage limits | G06-M01/M04; canonical instrument restrictions independent of display spelling; approved scope and effective limit source |
| Manual partial / full close | G07-M03 + G08-M04; authorized exact residual, idempotency, simultaneous TP/SL and UNKNOWN handling |
| Stop / Play / emergency | G07-M04 + G08-M04; cause/scope/reopen authority open; no automatic liquidation/release |
| Multiple saved profiles | G06-M01 + G08-M03; explicit active version and retained history; no reset of obligations/counters by switching |
| Independent user / channel / strategy settings | G06-M01 + G08-M03; display original/resolved values and reasons; precedence beyond approved policies remains an owner decision |

The current Mission 00 explicitly requests controls not individually named in the current canonical table. The following **roadmap-local trace labels** preserve that request without inventing TC-MR IDs, defaults or approval. A later owner-reviewed canonical amendment may allocate official IDs; these labels must remain traceable.

| Local trace | Exact Mission 00 scope | Blocking owner policy |
|---|---|---|
| M00-X01 | Maximum consecutive losses | Loss/trade/stage definition, fee basis, scope, equality, history correction, reset/clear authority |
| M00-X02 | Cooldown periods | Start/end event, duration/unit/clock, scope, interaction with Stop/period/streak causes, persistence/restart |
| M00-X03 | Time-based exits | Position/fill/receipt reference, horizon, supported order action, partial/gap/UNKNOWN handling and protection precedence |
| M00-X04 | Configurable adverse-movement exits | Entry/mark/actual-average anchor, price/percent/pip unit, trigger source/comparator, freshness, reducing action and failure behavior |
| M00-X05 | Spread, volatility and news filters | Data rights/provider, models/thresholds/window/timezone, relevance, stale/outage behavior, scope and interaction with valid exits |

These are required configurable capabilities, not selected numeric values. “Custom” never authorizes client-supplied arbitrary code, price authority, finance or policy bypass.

## 8. Outstanding owner decisions and blockers

The existing [open register](PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md) remains authoritative; this section is an additive routing index, not a disposition.

| Gate | Still needed | Blocks |
|---|---|---|
| Account independent review | Eligible actual nonauthor, exact source/evidence scope and review authorization | G01-M02 verdict; reusing foundation as accepted |
| O06 | Contradiction scope, hold/escalation/reconcile/resume authority | Durable contradiction workflows |
| O07 / detailed D06 | Attempts, deadline/timeout/backoff, persistent charges, exhaustion/UNKNOWN incident owner; historical numbers remain proposals | Durable retry controller and execution ambiguity handling |
| O08 / detailed D12 / S04 | Independent expected-head reference, named custodian/destination/retention, acknowledged tail-loss/RPO/RTO, old-primary isolation/promotion/resume | Recovery/deployment and production guarantees |
| O09 / MR-OD-01–10 | Detailed selected economics/policy precedence, authority and triggers for each narrow capability | Financial admission, advanced staged/Cross/protection/period execution |
| O09-CM / MR-OD-05 | Cross N value/unit/basis, trusted freshness/aggregation/equality/scope/reopening and collateral/liquidation/conversion model | Working Cross safety/settlement |
| O10 / S01 | Exact schema/codec/routines/lock protocol; trusted-service versus independently verifiable user/service authority; revocation/queued/machine-grant linearization | Durable writer and finance authorization |
| S02 | Credential encryption/key custody/rotation, session/federation/step-up decisions and production secret storage | Credential administration and production auth |
| S03 | Calibrated ingress/operation/query/audit/physical capacity and reserved protection/recovery resources | Production workload and availability claims |
| MR-OD-01 | User/channel/strategy/list/direction precedence and source conflict/empty-list resolution | Effective policy resolver |
| MR-OD-02 | Quota values/event definitions/scopes/periods and relation of new/opened trades; received-signal quota included | All advanced quotas |
| MR-OD-03 | Six gate accounting basis, fees/funding/swap, currency/FX, amount/percent base, calendar/timezone/week/equality/late facts/reset/latch | Period enforcement |
| MR-OD-04 | Missing entry/SL/TP source/anchor, multi-stage/multi-TP ratio basis/cost horizon | Automatic fallback/minimum-R:R application |
| MR-OD-06–09 | Stage triggers/custom/N allocation/reallocation; TP count/percentages/residual; breakeven/trailing/momentum/indicator/strategy algorithms | Advanced entries/protection/backtesting |
| MR-OD-10 | Stop/Play scope/cause/queue, expiry equality/clock, conclusive final non-use/release and emergency authority | Controls and authorized release |
| MR-OD-11 | First venue/product, official available-balance semantics, supported modes, production freshness/limits/reset, transport/persistence activation | Real account provider and venue mapping |
| MR-OD-12 | Source rights, discovery/subscription governance and analytic metrics/cohorts/weights/sample/windows | Discover and rankings |
| M00-X01–05 | Exact new control policies from section 7 | Streak/cooldown/time/adverse exits and market filters |
| Separate operational authority | Target DB/preflight/provisioning/migration/grants/fault drill/deployment, network/credential/message-send/live scope as applicable | Each external/state-changing action; design approval does not grant these |

Approved directions remain: Follow Signal / Isolated fallback / unsupported reject-notify; independent existing risk/leverage selection; ONE-WAY V1; one lifetime parent monetary-risk budget, increasing two-stage 30/70 and three-stage 20/30/50 with no recycling; configurable minutes and 30-minute validated-receipt default with no automatic extension; inclusive arbitrary-positive minimum Reward:Risk without below-minimum override; retain actual fills/pending/UNKNOWN/protection and authorized reductions across Stop/Play. Preserve all original examples as examples, never new defaults.

The historical allocation cause remains open even though R1 is accepted. Missing exact legacy cost basis requires quarantine/reconciliation, not reconstruction from rounded averages. Runtime privilege, real financial PostgreSQL tests, independent custody/backup, physical capacity and deferred browser evidence are acceptance blockers in their relevant scopes. This mission does not inspect secrets, DB/server/roles, health or source licensing availability.

## 9. Safe parallel workstreams and stable seams

Shared agreement: one checkout, one branch, **one writer at a time**. No second writer or subagent was dispatched. No separate worktree/copy is proposed under the current agreement.

| Work that can overlap after scope authorization | Stable interface / isolation | Integration gate |
|---|---|---|
| Read-only independent review while future contract issues are analyzed | Frozen fingerprints/evidence; reviewer writes only when sole writer role is handed over | Review verdict before relying on acceptance |
| Backend DTO/validation design and frontend design/fixture work | Versioned OpenAPI DTOs, string financial values, enums, nullable/unavailable facts, page/filter/error contracts | DTO/schema review before either implementation; sequential edits in shared tree |
| Deterministic parser and MessageBuilder/transport analysis | Immutable parser facts versus existing MessageModels; no shared financial action interface | Explicit no parser→delivery or delivery→finance authority |
| Indicator vectors and strategy/backtest fixtures | Versioned market-data/indicator/proposed-signal contracts | No future data, no implicit execution authorization |
| Read-only account mappings and owned account UI specification | AccountBinding/coherent observation completeness/freshness and explicit nonauthority | First-venue/credential/transport approval before real IO |
| Analytics metric vectors and report/UI design | Classified provenance, exact settled facts, versioned methodology and read projections | Rights and methodology approved before activation |

“Overlap” means independently bounded analysis/review or future isolated development only if the owner changes the shared-workspace agreement. Current implementation remains sequential. Use explicit writer handoff, recheck Git and hashes each time, integrate one reviewed mission at a time. Never assume another process is stopped merely because no tool was called here.

Sequential critical path: account review → selected owner/design gates → remaining pure contracts → envelope/schema/security → separate DB authority → durable participant → attempts/recovery/capacity → independent reservation acceptance → exact settlement/ledger → complete bounded paper → Phase 5 closure → Phase 6 and later authorized work.

Stable seams to freeze before frontend/backend work: authenticated principal and owned resource IDs; typed errors/status; decimal/integer/rational string representations with units; immutable policy/source/data versions; paginated committed read projections; explicit stale/partial/UNKNOWN states; idempotency/confirmation identity; event version and reconnect resnapshot protocol. Never send domain entities, credential payloads or client-computed financial decisions.

Reuse existing Identity/session logic, risk profiles/policies and RiskCalculator, exact arithmetic/provider/settlement, accepted reservations/profile/history/work floors, paper matcher/state/precision helpers, DbMigrator safe-target checks, Phase 4 templates/dispatcher/in-app preferences, next-intl/actions/layout and fixture patterns. Avoid a second account-provider port, parallel decimal ledger, second risk calculator, strategy-specific order path, parser inside MessageBuilder, custom message retry finance, generic journal endpoint, duplicate source-fill namespaces or microservice/infrastructure rollout. Existing unapplied SQL is input to review, not an instruction to apply it.

## 10. Acceptance and milestone controls

Every mission requires a reviewable bounded assignment and its card's fourteen fields. For actual implementation, choose the smallest single operation/page/policy/venue child, pin source/evidence and approved decisions, and declare exact tests before editing. A green broad unit suite does not prove a missing runtime, DB privilege, live capability, restore freshness or browser behavior.

Group acceptance:
- G01: checkpoint/coverage and actual independence/owner decisions; Mission 00 closes only planning.
- G02: all required reservation/financial/security/recovery/paper evidence accepted; no deferred required row hidden.
- G03: each supported market/venue earns separate model/mapping/provenance/capability evidence.
- G04–G05: deterministic owned histories and versioned inputs; ingestion/parser/strategy cannot bypass common admission.
- G06–G07: selected configurable policies enforced atomically against actual filled/pending/UNKNOWN state; valid protection/reductions retained.
- G08: recorded API/browser/locale/direction/theme/viewport/accessibility/reconnect evidence for every delivered page.
- G09: rights and performance classes honest; MessageBuilder independent; administrator actions narrow/audited.
- G10: explicit environment/account/product launch authority, independent security/recovery acceptance and staged operations evidence.

At each milestone append current outcome, exact changed paths and commands/exits/identities/evidence limits to status/roadmap/decisions/handoff; preserve original content. A review with blocking findings creates a narrowly scoped remediation assignment and fresh review, not automatic progression. No percentages, guessed dates or invented delivery/owner approvals are used.

## 11. Recommended next action and exact prompts

**Next action: separately authorize G01-M02, eligible independent review of the existing read-only account foundation.** It is a review assignment, not a new account implementation. Owner dispositions and independent design review follow before the first future implementation. Rebuilding the foundation now would duplicate delivered work.

Exact next Codex prompt (copy as one assignment):

> Perform TC-EX-G01-M02: independent review of the existing read-only account foundation in E:\Development\TradeCore. Read AGENTS.md, TRADECORE_HANDOVER_CODEX_02.md, docs/PROJECT_STATUS.md, docs/ROADMAP.md, docs/DECISIONS.md, docs/DEVELOPER_HANDOFF.md, docs/TRADECORE_EXECUTION_PHASES.md, docs/READ_ONLY_ACCOUNT_FOUNDATION_01.md and the six Stage 3B.2 design documents. Capture actual branch, HEAD, staged/unstaged/untracked state and preserve all incoming work. Establish reviewer eligibility from actual contribution history; do not self-accept. Review AccountSnapshot.cs, Application/Accounts, the three Account*Tests classes, AccountObservationFixture, the Application project-reference change, callers and retained final evidence against AF01–AF18 and the stated bounded contracts. Check ownership/provenance, completeness/pagination, freshness/sequence/replay, exact disjoint holds, pending/UNKNOWN/protection retention, atomic failure, no release/no new exposure and dependency direction. Read retained TRX/log/identity/fingerprint evidence; do not treat it as fresh execution. This assignment authorizes read-only source/evidence inspection and additive review/status/roadmap/decisions/handoff documentation only; do not execute builds/tests without a separate explicit scope. Report concrete findings with exact source locations and evidence limits, or a scoped independent verdict if eligible. Do not modify source/tests/configuration/SQL, access credentials or DB/exchanges, select a venue, register runtime providers, install anything, stage/commit/reset/switch, clean/delete or enable trading. Keep Phase 5 incomplete and open O06–O10, detailed D06/D12, S01–S04 and allocation limitation unchanged. Stop after the review and handoff; request changes rather than starting remediation or a later phase.

**First future implementation recommendation: TC-EX-G02-M01-A — pure owned reservation recovery-verification contract**, subject to confirming this gap still exists and approving its exact contract in G01-M03. The current conformance preparation records missing owned checkpoint/receipt/event correspondence and restore-head verification; existing Capacity/ReservationJournal.cs supplies a primitive recovery oracle, while no complete owned recovery verifier was found in the enumerated Reservations tree. Reuse that oracle rather than rewrite it. This is an offline supplied-fact verifier, not durable recovery, freshness custody, writer promotion or release authority. The first durable implementation remains G02-M05's one-account/venue/domain synthetic caller reservation harness with marker and retention-only protection, after G02-M01–04 and their authority gates.

Child card TC-EX-G02-M01-A inherits the fourteen-field contract of G02-M01: objective is reject corrupt/incomplete/stale owned reconstruction; requirements TC-MR-Q04–Q05/Q07, A13–A16, AC07, DB11–DB12 and MR-AT-35 in offline supplied-fact scope only; reuse Capacity/ReservationJournal.cs, ReservationParticipation.cs and original profile/grammar registries; likely new files src/TradeCore.Application/FinancialArithmetic/Reservations/OwnedReservationRecovery.cs and tests/TradeCore.UnitTests/OwnedReservationRecoveryTests.cs (proposed, absent at audit). Dependencies are G01-M02/M03 and the approved pure expected-head/owned-image contract, including explicit treatment of unavailable independent authority. Scope is one bounded immutable image/verifier with explicit fixture policy and no IO. Exclusions are custody, DB, transport, promotion, new grants, release or generated flatness. Required unit cases cover owner/account/domain substitution, missing/reordered event or receipt/effect membership, missing historical profile/grammar, tampered bytes, valid old image versus supplied newer trusted expected head, absent trusted expectation, budget exhaustion and atomic rejection. Integration is offline composition with the existing deterministic oracle only, not PostgreSQL or real restore. Invariant I, documentation D, independent review R and DoD Z apply. Acceptance is exact immutable reconstructed state only for complete matching supplied facts, otherwise rejection/hold without financial authority; local consistency never proves independent freshness. The approved contract must pin bounds before coding and cannot select production D12 policy by using fixture values.

Conditional implementation prompt (not ready to execute):

> Perform TC-EX-G02-M01-A only after explicit implementation authorization and completed TC-EX-G01-M02/M03 dispositions. Recheck AGENTS/status/roadmap/handoff and actual Git/source first. Confirm the owned recovery-verification gap remains; if already delivered, stop and report rather than duplicate it. Implement only the approved bounded immutable owned recovery image and pure verifier, likely in Application/FinancialArithmetic/Reservations/OwnedReservationRecovery.cs with OwnedReservationRecoveryTests.cs. Reuse Capacity/ReservationJournal.cs and original registries/grammars; cover TC-MR-Q04–Q05/Q07 and A13–A16/AC07/DB11–DB12 in offline supplied-fact scope only. Require backend-supplied owned origin/checkpoint/events/receipt/effect membership, original profile/epoch/domain and an explicitly trusted expected head; pin fixture bounds and absence/stale-head handling in the approved contract before editing. Reject or hold foreign, missing, reordered, contradictory, stale, unavailable-authority, tampered and over-budget images without publishing partial authority. Prove matching-image reconstruction and immutable failure with unit tests plus offline deterministic-oracle composition. Do not claim that a supplied/local head authenticates independent freshness or former-writer isolation. Preserve accepted arithmetic/reservations/work floors, all four resource dimensions, receipt-first replay and caller atomicity. No DB/transport/API/runtime wiring, custody/promotion, new grants, protected release/consumption, ConfirmedFlat, Grow/ReplaceEpoch, Cross/Hedge/Forex, installation/restore, credentials, staging/commit or later-phase work. Run only the installed offline build/tests explicitly included in the authorization, retain exact evidence, synchronize the four shared documents additively and stop for eligible independent review. This roadmap is not the required implementation authorization.

## 12. Preservation, exact Git inventory and closure checks

Only these five documents are created/changed by Mission 00:
1. New `docs/TRADECORE_EXECUTION_PHASES.md`.
2. Additive dated checkpoint in `docs/PROJECT_STATUS.md`.
3. Additive dated checkpoint in `docs/ROADMAP.md`.
4. Additive dated checkpoint in `docs/DEVELOPER_HANDOFF.md`.
5. Additive dated checkpoint in `docs/DECISIONS.md`.

All other incoming tracked/untracked project files retain their captured SHA-256. The four synchronized files retain their original bytes as an exact suffix after a new dated prefix; suffix lengths/hashes are checked against the entry inventory. No historical handover/design/acceptance report is modified, and no existing source/test/config/SQL is edited. Retained raw evidence is read only.

Expected and verified final checkpoint: same branch/HEAD, one worktree, zero staged; **10 modified tracked / 42 individual untracked files**. The only added status path is this new document; the four synchronized paths were already modified on entry. The entry inventory follows verbatim in file-expanded porcelain form.

```text
 M TRADECORE_HANDOVER_CODEX_02.md
 M docs/DECISIONS.md
 M docs/DEVELOPER_HANDOFF.md
 M docs/PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md
 M docs/PHASE5_STAGE3B_PENDING_DECISIONS.md
 M docs/PRODUCT_REQUIREMENTS_ADDENDUM.md
 M docs/PROJECT_STATUS.md
 M docs/ROADMAP.md
 M src/TradeCore.Application/TradeCore.Application.csproj
 M tests/TradeCore.UnitTests/OfflineReservationTransaction.cs
?? docs/PHASE5_STAGE3B1_B1_ACCEPTANCE_REVIEW.md
?? docs/PHASE5_STAGE3B1_B1_INDEPENDENT_REVIEW_HANDOFF.md
?? docs/PHASE5_STAGE3B1_B1_REMEDIATION.md
?? docs/PHASE5_STAGE3B1_FIRST_SLICE_ASSIGNMENT.md
?? docs/PHASE5_STAGE3B1_FIRST_SLICE_IMPLEMENTATION.md
?? docs/PHASE5_STAGE3B1_FIRST_SLICE_INDEPENDENT_REVIEW.md
?? docs/PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_INDEPENDENT_REVIEW.md
?? docs/PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_RESOURCE_CONTRACT.md
?? docs/PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_RETENTION_IMPLEMENTATION.md
?? docs/PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_SELF_AUDIT.md
?? docs/PHASE5_STAGE3B1_SUCCESSOR_PROFILE_IMPLEMENTATION.md
?? docs/PHASE5_STAGE3B1_SUCCESSOR_PROFILE_INDEPENDENT_REVIEW.md
?? docs/PHASE5_STAGE3B1_WORK_BUDGET_BYPASS_REMEDIATION.md
?? docs/PHASE5_STAGE3B1_WORK_BUDGET_INDEPENDENT_REVIEW.md
?? docs/PHASE5_STAGE3B2_ARCHITECTURE_DATABASE_SECURITY_HANDOFF.md
?? docs/PHASE5_STAGE3B2_ARCHITECTURE_DESIGN.md
?? docs/PHASE5_STAGE3B2_DATABASE_DESIGN.md
?? docs/PHASE5_STAGE3B2_IMPLEMENTATION_HANDOFF.md
?? docs/PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md
?? docs/PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md
?? docs/PHASE5_STAGE3B2_SECURITY_DESIGN.md
?? docs/PHASE5_STAGE3B_OFFLINE_FINAL_ACCEPTANCE.md
?? docs/READ_ONLY_ACCOUNT_FOUNDATION_01.md
?? docs/TRADECORE_MASTER_REQUIREMENTS.md
?? docs/TRADECORE_MASTER_REQUIREMENTS_RECONCILIATION_REPORT.md
?? src/TradeCore.Application/Accounts/AccountReconciliation.cs
?? src/TradeCore.Application/Accounts/AccountSnapshotValidator.cs
?? src/TradeCore.Application/FinancialArithmetic/Reservations/EntryCancellationConformance.cs
?? src/TradeCore.Application/FinancialArithmetic/Reservations/EntryEligibility.cs
?? src/TradeCore.Application/FinancialArithmetic/Reservations/EntryProfileHistoryConformance.cs
?? src/TradeCore.Application/FinancialArithmetic/Reservations/ProtectedDependencyRetention.cs
?? src/TradeCore.Exchange.Abstractions/AccountSnapshot.cs
?? tests/TradeCore.UnitTests/AccountObservationFixture.cs
?? tests/TradeCore.UnitTests/AccountProviderContractTests.cs
?? tests/TradeCore.UnitTests/AccountReconciliationTests.cs
?? tests/TradeCore.UnitTests/AccountSnapshotValidationTests.cs
?? tests/TradeCore.UnitTests/EntryAttributionPinRemediationTests.cs
?? tests/TradeCore.UnitTests/EntryCancellationConformanceTests.cs
?? tests/TradeCore.UnitTests/EntryEligibilityTests.cs
?? tests/TradeCore.UnitTests/EntryProfileSuccessorTests.cs
?? tests/TradeCore.UnitTests/ProtectedDependencyRetentionTests.cs
```

Closure verification: all 314 entry project paths checked; 310 non-target files retain exact SHA-256, four synchronized documents retain exact original suffix hashes/lengths. The new roadmap has ten groups, 45 unique parent mission IDs and the explicitly conditional child G02-M01-A, each with a fourteen-field contract. Local document links resolve; original IDs and historical acceptance rows are unchanged. Git diff whitespace checking covers these documentation changes only; pre-existing unrelated changes are preserved. No executable build or test was run. No stage, commit, reset, branch switch, cleanup or deletion occurred.

**STOP — Mission 00 ends at documentation delivery. Await explicit authorization for the recommended independent review; later implementation remains gated.**

