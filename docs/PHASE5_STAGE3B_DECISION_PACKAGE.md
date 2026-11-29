# Phase 5 Stage 3B — D01–D12 decision package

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

## PR-11 minimum-filter clarification — 2026-11-29 (supersedes conflicting PR-11 text below)

Authority: Project Owner's “PR-11 Reward-to-Risk Filter Clarification”. [PR-11](PRODUCT_REQUIREMENTS_ADDENDUM.md) now confirms the **minimum acceptable Reward:Risk ratio** as the primary user-facing automatic filter. The user enters the minimum as any valid positive Reward:Risk pair, including 2:3; no finite preset list or default minimum is selected. Automatic signals supply Entry/SL/TP/stage facts through authorized ingestion and parsing, not a mandatory user price form.

**Confirmed behavior:** resolve signal facts and only approved corresponding missing-SL/TP percentage fallbacks; derive trusted effective venue-rounded values/specifications; compute exact cost-aware ratio; reject below minimum; equality or above passes only this filter; continue all remaining mandatory checks; revalidate on relevant changes and record ratio/reason/provenance. Minimum 3:1 accepts 4:1 and 3:1, rejects 2:1. A below-threshold signal cannot use the earlier proposed manual-review-versus-reject option to bypass the minimum.

**Requirement-status correction:** TargetWithTolerance/exact-ratio and Range modes are optional **unapproved alternatives**. Earlier descriptions of them as confirmed required choices are historical and superseded. They must not appear as mandatory controls/defaults or replace this minimum-only primary flow. Questions about their tolerance/range behavior apply only if separately approved later. Threshold value is user-configured; inclusive equality and below-minimum rejection are now confirmed, not unresolved choices.

**Still unresolved:** multi-target/multi-stage calculation basis, complete scenario/exit coverage, lifecycle horizon and related previously outstanding architecture policies. Weighted net planned reward / total modeled risk remains recommended for review, not approved. These unresolved internals do not require users to manually supply per-signal prices. Unknown/invalid/uncomputable facts must not silently pass; detailed failure handling remains reviewed independently of the confirmed below-threshold rejection.

**Existing D dependencies unchanged:** D01 expiry cannot reset on retry/review; D02/D03 preserve filled exposure and close resources; D04/D05 preserve supported exact-domain/protective-exit rules; D06 retains idempotency; D07/D08 preserve owned margin/ONE-WAY; D09 one parent budget and stage revalidation; D10/D11/D12 mandatory period/Stop/recovery gates remain. No new D identifier or approval of other decisions. PR-12–PR-15 and unrelated manual request paths remain intact. Valid protective/risk-reducing exits cannot be blocked by PR-11; actual fills cannot be undone.

Future documentation acceptance specifications: automatic source inputs without user price entry; approved missing-only fallbacks; exact comparison above/equal/below including 2:3; relevant revision/rounding/cost revalidation; ratio and rejection reason recorded; ratio pass distinct from final admission; protected exits unaffected. These specifications are unimplemented/unrun. **Documentation only; stop after recording.**

## PR-11–PR-15 dependency addendum — 2026-11-29 (current scope; no new D identifiers)

Authority: Owner attachment `8f2d1422-d3e5-445d-8027-4d5e11160da0/Pasted text.txt`. [PR-11–PR-15](PRODUCT_REQUIREMENTS_ADDENDUM.md) are confirmed additional product scope, not approval of implementation, new defaults or unresolved financial policies. All prior records below, including D01's confirmed **30-minute default**, per-signal margin requirements and stage-allocation choices, remain preserved. Previous proposed defaults/precedence/algorithms remain proposals.

### Dependency overlay for the existing register

| Existing ID | New requirement interaction | Approval boundary retained |
|---|---|---|
| D01 | PR-11/15 review and revalidation must account for expiry; a manually reviewed signal cannot silently receive a fresh deadline | Duration default confirmed; origin/manual-delay/extension semantics unresolved |
| D02 | Cancel only unfilled obligations even when revised ratio/filter blocks growth; PR-14 evidence preserves actual fills and fees | No automatic flatten, refund or confirmed-cancel inference |
| D03 | Ratio computation/analytics work needs separate bounded resources; filter failure or source revocation cannot reclaim live close obligations | Protected pool/provisioning policy unresolved |
| D04 | PR-11 uses actual effective tick/step/price/fee domains; unsupported product/rate data is not approximated to pass | Domain/widening behavior unresolved |
| D05 | PR-11 filter and provider ranking must not prevent valid protective/reducing exits; source incidents need an approved safety path | No new emergency algorithm/authority approved |
| D06 | Duplicate source events, review retries and unknown outcomes preserve identity; no retry-driven budget or deadline reset | Operational retry budgets remain unresolved |
| D07 | Ratio does not model collateral/maintenance sufficiency; Cross group checks remain independent | Per-signal modes required; proposed defaults and pooled policies still unapproved |
| D08 | LONG/SHORT ratio calculations do not authorize Hedge Mode or wrong-leg netting | ONE-WAY V1 preserved |
| D09 | One parent exit/entry plan governs filled/pending/unknown stages and weighted reward/risk; revisions revalidate without recycling budgets | Risk basis/presets/rounding/reallocation still proposed |
| D10 | Provider net-return metrics do not replace the user's actual ledger/mark-derived periodic limits | All six limits retained; metric/calendar/scope policies unresolved |
| D11 | Discovery subscription/favorite/ranking or manual review does not mean Play; all current gates still apply | Stop/Play precedence/resume remains unresolved |
| D12 | Lawfully retained source revisions, effective configs, receipts and evidence lineage support replay/reproducibility, never prove commitment by checksum alone | Restore/high-water authority remains unresolved |

No D13 or other new decision ID is created. PR identifiers describe product requirements; they are not a parallel set of approved financial decisions.

### Ratio policy options requiring Owner selection

**Required choices:** explicit Reward:Risk; enabled/disabled; minimum, target+tolerance, inclusive/exclusive range policy; positive custom numerator/denominator including 3:1, 2:1, 2:3; scoped user/account/channel/strategy settings; manual-review or rejection. Threshold values, enabled default, tolerance units/bounds, invalid-input behavior and scope precedence are unselected.

**Alternatives:** TP1/TP2/TP3/final target use a named scenario and explicitly defined exit quantities; weighted planned exits use actual planned fractions with costs. Recommend **weighted net reward / total modeled risk** for review because it reflects the configured plan rather than pretending all units exit at the most attractive target. It depends on reliable stage/exit weights and cannot imply a target will execute. Dynamic momentum exits need a fixed approved planning scenario or explicitly bounded alternatives; never infer a profitable exit distribution after the fact.

**Required financial behavior:** correct LONG/SHORT; effective rounded entries/stop/targets and quantities; instrument/multiplier; applicable costs/slippage once; exact arithmetic; one parent with filled/pending/unknown exposure. Revalidate on relevant changes. Ratio is not a profitability probability, guarantee or substitute for risk/collateral/capacity. Zero/negative modeled risk or nonpositive net reward is an explicit not-computable/nonqualifying case under a reviewed policy, not an infinite or silently passing ratio. Disabling this optional filter disables none of the mandatory gates.

**Review versus execution:** a nonqualifying signal may be routed to manual consideration or rejected under selected policy. Manual review grants no blanket bypass, deadline restart, budget increase or submission. Genuinely executed fills remain recorded even if the realized ratio differs; a failed new-exposure filter cannot undo an execution or disable a valid close/SL/TP.

### Discovery, source eligibility and analytics decisions still open

Discover covers Persian/Iranian and international Telegram, crypto/Forex, analysts, strategies, authorized indicators and legitimate services. Filters/profile/favorites/comparison/subscriptions are requirements, not ranking endorsement or content-access permission. Proposed source registry distinguishes discovery/display/performance access/collection/processing/ingestion/redistribution/automated-execution rights, with provider/market/content/provenance/access/license/region/evidence/status.

TradingView Ideas/Editors' Picks, MQL5/MetaTrader, cTrader Copy, Darwinex, Myfxbook, TGStat, Telemetrio, authorized Telegram and licensed API/webhook sources are future research candidates only. Owner-supplied TradingView and Telegram restrictions are binding eligibility requirements; current terms, APIs and exceptions were not researched. No public page or webhook implies commercial processing/execution rights. Unsupported/unlicensed integrations stay disabled.

Analytics separates provider claims, independently verified actual, TradeCore paper, backtest and insufficient evidence. Definitions of trade grouping, returns/costs, win/loss/breakeven, profit factor, realized Reward:Risk, drawdown, expectancy, completeness, confidence, sample/window/cohort/risk adjustment and score weights need approval. Popularity metrics never prove financial superiority. No missing trade is fabricated or retrospectively changed to improve results; historical performance guarantees nothing about future returns.

### Proposed acceptance and implementation boundary

Future specifications: exact ratio directions/costs/stages/target bases/tolerance boundaries; lawful provenance and action-specific eligibility denial/revocation; no duplicate signals/fills; unchanged protected exits under ratio/source failures; reproducible evidence-class-separated metrics including missing/unexecutable signals and edit/deletion uncertainty; rankings cannot override risk/security; manual/internal/external paths share applicable admission gates. These are unimplemented/unrun obligations, not acceptance evidence.

Foundation contracts should reserve owned source/revision/evidence/configuration/currency/scenario identity and admission participation. Actual Discover, provider research/connectors, collection/ingestion, ranking/strategy algorithms and UI remain later explicit scopes with dependencies, not arbitrarily assigned phases or new conditions on the already accepted read-only provider. See [architecture additions](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md). **Stop for manual review.**

## Owner clarification addendum — 2026-11-29, revision 2 (current register)

Authority: Project Owner message “TradeCore — Stage 3B Product Owner Design Clarifications” in this chat. This additive section supersedes conflicting earlier statements **only** within the clarified scope. The original package below remains historical design evidence, including D01's former “no approved default lifetime” statement. **Confirmed:** entry expiration is configurable in minutes and its default is **30 minutes**. Required product choices now include per-signal margin-mode resolution and increasing/decreasing/equal/custom staged allocation. All implementation facts and provider/Phase 5 limitations remain unchanged. This is documentation, not implementation or approval of the rest of D01–D12.

### Updated D01–D12 disposition

| ID | Current disposition | Remaining Owner review |
|---|---|---|
| D01 | **Partially confirmed:** minute-based configuration; 30-minute default. Expiration does not silently close filled positions; confirmed cancel releases only unused entry commitments, preserving SL/TP and close resources. UNKNOWN cancellation retains obligations. | Deadline reference/manual-approval/delay semantics, hierarchy, signal deadline interaction, no-auto-expiry availability, notifications, fill/deadline race and parent/stage scope |
| D02 | Existing proposal retained; cancellation safeguards reaffirmed | Fee-buffer/residual policy, exact external cancellation workflow |
| D03 | Existing proposal retained; close obligations survive entry expiration/reallocation | Durable retention/release/provisioning policy |
| D04 | Unresolved; no change | Certified domains and unsupported-market handling |
| D05 | Unresolved; no change | Emergency triggers, authority, protection failure/escalation |
| D06 | Unresolved; no change | Operational retry budgets/exhaustion |
| D07 | Product scope clarified: margin mode resolved per signal, with independent user/account/channel settings and explicit capability validation | Follow Signal / Isolated fallback / reject-and-notify are **proposed defaults**, not confirmed; override precedence, scope conflicts and pooled-model policies remain |
| D08 | Unresolved; approved ONE-WAY V1 retained | Future Hedge Mode semantics/enablement |
| D09 | Product scope clarified: single/two/three/N stages; increasing/decreasing/equal/custom choices | Monetary-risk basis is **proposed primary basis**; preset defaults, quantity/margin bases, remainder allocation, triggers and reallocation remain unresolved |
| D10 | Unresolved; all six periodic limits preserved | Accounting/calendar/currency/scope/position disposition/resume |
| D11 | Unresolved; no change | Scope precedence, Stop/Play/pending behavior |
| D12 | Unresolved; no change | Recovery trust/high-water/restore/resumption |

### D01 clarification: confirmed value, proposed policy

**Confirmed requirement:** positive minute-based entry-expiration configuration with **30 minutes as the default duration**. Confirmation of this value does not confirm the timer's reference event, configuration precedence, all time-in-force choices or a production scheduler. No executable implementation exists.

**Configuration options for review:** Inherit; Timed with a custom positive integer minute value; explicitly named NoAutoExpiration where venue and restrictive policies permit; use/consider validated signal deadline; configurable notification preferences with mandatory safety audit retained. NoAutoExpiration is not encoded as zero, a negative number or an enormous duration. Validate integer representation and UTC arithmetic overflow with explicit bounds; no arbitrary maximum is selected. User default plus independent account and channel overrides must expose provenance. Conflicting overrides require a reviewed deterministic precedence model, not an implicit channel override.

**Proposed time authority:** trusted server-side UTC deadline anchored to the initial validated signal receipt, stored once with source/receipt identity and validation provenance. Parser, client clock, later queue delivery, duplicate signal or worker restart cannot manufacture a new receipt time. Clarify whether “validated receipt” means original authenticated ingress time retained through validation or validation-completion time; recommend retained original authenticated ingress time for review, not silent approval.

**Reference alternatives:** original validated receipt (bounds total delay); manual-approval time (fresh execution window but can admit stale signals); ready-to-submit time (operational convenience but resets queue delay). Proposed original-receipt semantics mean a 10:00 UTC receipt defaults to 10:30 even if approved at 10:25 (five minutes remain); processing at 10:40 must not submit a new paper entry under that proposal. These are conditional examples, **not confirmed manual-approval/delay rules**. Pending approval must not itself authorize orders; deadline evaluation cannot bypass approval.

**Earlier-deadline evaluation:** recommend `effectiveDeadline = min(configuredDeadline, validatedSignalDeadline, mandatoryApplicableDeadline)` over applicable finite deadlines. Example: 10:00 receipt + confirmed default duration 30 minutes gives candidate 10:30; signal deadline 10:20 yields proposed 10:20, while signal 10:45 cannot extend it. Benefit: no weakening through a later signal/config deadline. Cost: shorter entry window and need to define conflicting/invalid/expired signals and permitted no-auto-expiry interactions. An explicitly permitted absent automatic deadline supplies no finite bound; it must not erase an applicable signal/safety deadline. Whether/how signal deadlines apply requires approval.

**Lifecycle:** parent/stage expiry boundaries and equality/race rules remain unresolved. Recommend retaining the parent origin/deadline across staged activation, edits, duplicate delivery, retries and restart unless a separately approved revision changes it after full risk review. A delayed stage cannot obtain a fresh 30-minute budget implicitly. Already filled positions stay open with effective SL/TP and protected-close resources; only proven unused entry remainder can be released. Pending external cancel is not confirmed expiration. Late fills, including those learned after the deadline, are accounted truthfully and protected; no fictitious rollback. Expiration may therefore prevent new local submissions without guaranteeing an in-flight venue order can never fill later.

**Transactional implications:** preserve the proposed shared authority/account/group/parent/position/reservation/order protocol and caller-owned financial commit. Deadline decision, blocked/expired remainder, confirmed release, receipt and outbox notification intent commit together where applicable. UNKNOWN retains worst-case pending obligations; worker lease expiry cannot release them. Notifications are proposed preferences/delivery behavior, not authority to trade or release; use the independent messaging boundary.

**Acceptance additions (specifications only):** default 30 and custom positive minutes; reject fractional/zero/negative/overflow; explicit no-auto-expiry eligibility; user/account/channel conflicts; original time versus delayed approval/processing; earlier signal deadline; expired/ambiguous deadline; timezone display independent of UTC; stage activation/edit/retry/restart cannot reset timer; fill/cancel/deadline races; late external fills; effective protection and reservation reconciliation; repeated notification intent is idempotent.

**Owner questions:** confirm origin/validation meaning, manual-approval and delay rules, earlier-deadline rule, permitted no-auto-expiry scopes, signal-only deadline option, maximum minute range, settings precedence, notifications and parent/stage/race semantics. **Do not ask to reconfirm the already confirmed 30-minute duration.**

### D07 clarification: signal-specific margin resolution

**Required scope:** signals from the same channel may request different modes. Provide Follow Signal, Force Isolated, Force Cross and explicit configured missing-signal fallback. User/account/channel settings are independent. Channel identity is not a margin-mode constant. No silent unsafe substitution or conversion of active positions is permitted.

**Proposed defaults requiring confirmation:** Follow Signal; Isolated fallback for a genuinely missing mode; Reject and notify for unsupported selected mode. Force modes are explicit user policy selections, not silent substitutions; record original signal mode, selected rule, effective mode and override explanation. Missing, malformed, ambiguous and unsupported are different states; an unsupported Cross request must not be treated as missing and fall back to Isolated. Follow Signal does not mean accepting untrusted/unvalidated values.

**Practical alternatives:** use explicit force policy to control each new intent; follow per-signal requests within account safety permissions; restrict an account to allowed modes with explicit rejection of conflicts. Venue support must include mode-setting scope (account/symbol/position), simultaneous-mode support, active-order/position restrictions and change side effects. A mode enum alone is insufficient.

**Recommended design:** immutable resolved mode/capability/configuration provenance on the parent intent and owned margin-group link. Validate venue/account/symbol constraints and existing ONE-WAY exposure before admission. Example: signal A Isolated and signal B Cross can be separately resolved in one channel, but not necessarily concurrently executed on the same venue account/instrument. A venue-wide mode toggle cannot be invoked merely to satisfy B while A remains active. Reject or await a separately approved nonconverting conflict workflow; never silently flip A, net across groups or create an extra ONE-WAY position.

**Risks/concurrency/dependencies:** account/symbol mode conflicts serialize with group/position authorities; no double-pledged collateral or reservation reclassification. New configuration applies through an explicit revision policy, not in-place mutation of active margin groups. D03/D05/D08/D09/D10/D12 remain dependencies; venue API/mode changes need later explicit implementation authorization.

**Acceptance additions:** alternating channel signal modes; all force/follow/fallback cases; invalid/missing distinction; independent settings provenance; unsupported capabilities; existing-position conflict; account-wide toggles; simultaneous incompatible admissions; retained mode/profile on replay/restart. **Owner choices:** defaults, precedence, permissible override authority and reject-versus-defer conflict policy, plus all unresolved pooled financial semantics.

### D09 clarification: allocation choices and basis

**Required scope:** support increasing, decreasing, equal and custom allocations for one/two/three/extensible N stages without duplicating the parent budget. **Proposed:** primary basis is parent monetary risk. Three-stage 20/30/50 increasing and 50/30/20 decreasing are illustrative presets, not approved defaults. A single stage uses the whole configured parent allocation; two-stage illustrative choices could be 40/60 or 60/40, also not approved presets/defaults. Equal means exact 1/N weights; custom accepts explicit validated stage weights.

| Basis | Meaning | Financial consequence |
|---|---|---|
| Monetary risk (proposed primary) | Divide the parent's potential-loss allocation, including applicable modeled costs | Quantity differs with stage price/SL, fees/slippage/multiplier |
| Position quantity | Divide a separately validated total quantity | Equal units do not imply equal monetary risk; recompute parent loss before admission/fill |
| Margin | Divide a separately validated collateral budget using selected margin model | Leverage/maintenance can change quantities without controlling loss; independent risk ceiling still binds |

**Numerical example:** parent risk 100, hypothetical per-unit adverse risks 10/5/2, no additional costs outside those rates. 20/30/50 risk weights give risk allocations 20/30/50 and quantities 2/6/25, before actual venue steps/minimums. Equal quantities of ten instead imply risks 100/50/20 = 170 and must fail the 100 ceiling. If one of the first two units fills, actual risk 10 + stage-one pending 10 + later pending 30+50 = 100. Confirmed cancellation of stage-one remainder leaves 90 committed, not permission to spend the unused ten automatically.

**Recommended validation:** immutable allocation basis plus weights and risk policy on the parent; exact sums and stage identity/order; custom weights positive and normalized under an explicitly chosen input convention. Reject invalid count, ambiguous percent-versus-weight units, zero/negative or silent truncation. Equal thirds remain exact rational shares; display 33.33% does not authorize loss of 0.01%. Quantity steps can leave unallocated headroom: propose retaining it unused until an approved allocation/reallocation rule authorizes otherwise. No silent normalization, rounding-up or final-stage bonus. Whether zero-weight disabled stages are represented separately is an Owner choice.

**N-stage choices:** explicit weight lists or reviewed generated curves; the three-stage presets do not define an arbitrary N-stage formula. Fees, slippage, contract specs, effective stop/price, group margin and all actual/unknown/pending stages revalidate under one ceiling. Existing close epoch survives failed growth/reallocation. Changing allocation basis/configuration cannot reset historical consumed risk or create a new parent entitlement.

**Acceptance additions:** single/two/three/N and all four shapes; exact sums/equal thirds/custom validation; risk-versus-quantity-versus-margin examples; tick/step/minimum/cost effects; partial and late fills; cancel/reallocation races; snapshot revisions and replay; no automatic recycling. **Owner choices:** default shape/preset, primary/allowed bases, N-stage generation, input/rational rounding and leftover handling, stage triggers and explicit reallocation policy.

### Configuration review and unaffected invariants

See the current [configuration architecture addendum](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md#owner-clarification-addendum--2026-11-29-revision-2-current-configuration-proposal) for Basic/Advanced settings, candidate precedence models, provenance, lifecycle and acceptance. No resolution precedence is selected by this document. All D02–D12 approvals outside the above confirmed product constraints remain pending. The original 12-field decision analyses below remain applicable where not specifically superseded.

Affected invariants are strengthened, not relaxed: one parent risk ceiling for filled/pending/unknown stages; exact cost/quantity/fee/slippage accounting; protected-close preservation; no silent margin conversion or double pledge; caller-owned atomic reservation/financial transitions; actual-fill immutability; ownership and capability enforcement; UTC timing without implicit restart; deterministic explainable settings independent of parsing. Mandatory risk, deficit, period/Stop/recovery gates and all security constraints always apply. No implementation or financial validation occurred. **Stop for manual review.**

2026-11-29, Asia/Dubai. **DESIGN REVIEW ONLY. All recommendations below are proposed, not approved decisions. No implementation is authorized.**

## 1. Authority, evidence and review rules

The current Project Owner assignment, attachment `9a3d4760-d152-42ee-940d-177e6cb638e5/Pasted text.txt`, recognizes the Technical Lead's reviewed independent **APPROVE — STAGE 3A.2.1**. That closes the isolated read-only provider on EF Core 10.0.15 / Npgsql 10.0.4 / PostgreSQL 18.7, using retained 1,322 passing units per Debug/Release, 283 unique native passes including 57 new AUD-01 cases, independent AUD-01 offline and final provider acceptance, and verified source-to-artifact linkage. This task records that authority; it does not perform another acceptance review. See the additive closure in [acceptance review](PHASE5_STAGE3A21_ACCEPTANCE_REVIEW.md).

Optional citext remains unavailable/unqualified; actual unknown-OID delivery remains unverified; five installed-ledger cases remain excluded. The retained native discovery has 31 exclusions in total, including citext and 25 unrelated cases. Interrupted final manifest sealing remains a limitation; present checksums are not retroactive immutable attestation. Physical/account-wide capacity is outside provider acceptance. Production financial persistence and durable recovery remain unimplemented/unaccepted. Permission freeze, runtime identity, browser verification and independent backup assurance remain open. **Phase 5 is incomplete.**

This package extends the exact D01–D12 register in [historical draft](PHASE5_STAGE3B_ARCHITECTURE_DRAFT.md), which remains unchanged. D10's historical heading, “Daily/monthly/yearly loss limits,” is expanded here to **Periodic financial limits**, incorporating PR-06 daily/weekly profit/loss without deleting monthly/yearly loss. No D identifier is reassigned. Historical “pending provider acceptance” labels describe their earlier checkpoints and are superseded only by the closure above.

Reviewed requirements and constraints: [AGENTS](../AGENTS.md), [status](PROJECT_STATUS.md), [roadmap](ROADMAP.md), [decisions](DECISIONS.md), [handoff](DEVELOPER_HANDOFF.md), [PR-01–PR-10](PRODUCT_REQUIREMENTS_ADDENDUM.md), [Developer 1 handover](../MEE_PROJECT_HANDOVER.md), [Developer 2 handover](../TRADECORE_HANDOVER_CODEX_02.md), [transaction proposal](PHASE5_TRANSACTION_ARCHITECTURE.md), [exact settlement](PHASE5_EXACT_SETTLEMENT_CONTRACT.md), [replay amendment](PHASE5_EXACT_SETTLEMENT_REPLAY_REMEDIATION.md), [capacity safety](PHASE5_STAGE2_CAPACITY_SAFETY.md), [capacity remediation](PHASE5_STAGE21_CAPACITY_REMEDIATION.md), [final offline capacity acceptance](PHASE5_STAGE21_FINAL_INDEPENDENT_AUDIT.md). Historical locations in those records are evidence, never working locations.

**Approved policy constraints (A):** ONE-WAY V1; valid reducing/protective exits may create DeficitLiability from loss/exit fees; deficit blocks new exposure until explicit audited administrative settlement; positive PNL does not silently repay it; no manufactured funds. Trusted server-controlled deterministic frames, liquidity and versioned fee/slippage/instrument schedules require explicitly configured freshness. Invalid frames reject Market entry, leave otherwise valid Limit entry pending; failed risk revalidation blocks remainder until explicit revalidation/cancel. Corrected RiskCalculator and independent messaging/parser boundaries remain intact. Exact weighted-average/cumulative settlement, signed book-floor, exact residuals and original replay grammar retain their accepted limited scope. None approves pooled settlement or active-protection execution.

**Product requirements (R):** PR-01–PR-10 are confirmed scope, not approved detailed algorithms or delivery phases. All numbers in examples are hypothetical, not production defaults, venue facts, fee schedules or suggested investments.

**Implementation facts (F):** static source inspection confirms `ExactFinancialDbContext` rejects SaveChanges; `IReservationJournal`, `ISettlementReplaySource`, `IPositionActionStore` and `IPaperTransactionStore` have no production implementation found in `src`. Deterministic test providers are offline evidence. Enum/preview support does not implement Cross Margin, Hedge Mode, staged execution or durable limits. No builds/tests/database access occurred in preparing this package. Acceptance criteria below are future obligations, not passing results.

## 2. Executive decision map

| ID | Proposed direction | Approval that remains necessary |
|---|---|---|
| D01 | Explicit trusted time-in-force/deadline; expire verified remainder | Deadline source, supported modes, late-fill/race policy |
| D02 | Cancel only unfilled remainder; close is distinct | Buffer allocation, residuals and unknown cancellations |
| D03 | Retain close obligation while exposure exists; atomic proven replacement | Ceilings, release rules, operational provisioning |
| D04 | Certify explicit paper price/fee domain; no clamping or unchecked widening | Domain and out-of-domain handling |
| D05 | Separately certified reducing-only emergency workflow | Triggers, authority, capabilities and escalation |
| D06 | Bounded whole-transaction retries; resolve unknown outcomes first | Attempt/time/backoff budgets and exhaustion response |
| D07 | Owned venue-aware margin group with one collateral authority | Collateral eligibility, PNL/maintenance/liquidation/deficit semantics |
| D08 | Preserve ONE-WAY; explicit leg identity for future Hedge Mode | Whether/when Hedge Mode and its financial behavior |
| D09 | One parent budget covering filled and pending stages | Allocations, triggers, stop/reallocation policy |
| D10 | Versioned ledger/mark-derived period state and exposure gate | Accounting basis, scope/currency/calendar, positions and resume |
| D11 | Separate entry halt from protective actions; fresh checks on Play | Scope precedence, pending cancellation/flattening and permissions |
| D12 | Crash authority from committed DB; separately evidenced restore gate | Threat model, high-water trust, availability and recovery authority |

## D01 — Pending-entry expiration

1. **Existing approved requirements:** A requires actual fills and exact reservation accounting; PR-02/PR-09 preserve staged/owned operations. No approved default lifetime, expiry scheduler or inactivity rule exists. Expiration must not erase executed exposure.
2. **Current implementation:** pure order states include Expired; no durable expiry worker or transaction-bound release exists.
3. **Unresolved policy:** time-in-force choices, explicit deadline origin/timezone, venue versus application deadline, and whether deadline eligibility uses frame/event time or processing time. A late reported pre-deadline venue fill cannot be discarded.
4. **Alternatives:** no automatic expiry; explicit absolute deadline/time-in-force; inactivity timeout. The first retains commitments indefinitely, the second is reproducible, the third depends on activity semantics and can change under delays.
5. **Recommendation:** version a trusted UTC deadline with an explicit calendar/source; process expiry as an idempotent remainder cancellation. A durable worker lease is separate from order expiry. No guessed duration. External expiry is CancelRequested until final outcome is reconciled.
6. **Advantages/disadvantages:** bounded entry lifetime and explainable release; needs trusted time, scheduler/recovery and venue reconciliation, and can retain resources during uncertainty.
7. **Financial/operational risks:** premature release can fund two orders; client clocks can extend exposure; timeouts alone cannot prove cancellation.
8. **Transaction/concurrency:** lock policy/account/group/intent/order according to the single protocol in the companion proposal. Compare deadline/state inside the transaction; a fill winner changes the cancellable remainder. Release only proven unused margin/risk/resources in the same commit. External requests use an outbox and explicit outcome state.
9. **Dependencies:** D02, D03, D06, D09, D11, D12; authoritative clock and fill identity.
10. **Required acceptance:** deadline equality and delayed processing; fill/expiry in both serial orders; partial fill, restart, repeated expiry, late venue fill, unknown cancel, cross-owner denial. Check exact remaining encumbrance after each committed outcome.
11. **Example:** ten units ordered, four filled before expiry. Expire six; retain four units of live-position margin/protection. If a fifth fills before cancellation becomes effective, expire five and retain five, without losing that fill.
12. **Owner approval:** which time-in-force modes/deadline authority, equality and late-event rules, per-stage versus parent expiry, and how long unknown outcomes may retain resources before escalation?

## D02 — Partial-fill cancellation

1. **Existing approved requirements:** A preserves actual fills, reduce-only close and fee-once accounting; PR-02/PR-09 require partial fills and authorized closing. No approved automatic flatten-on-cancel policy exists.
2. **Current implementation:** pure matcher/state/action/settlement contracts exist; no durable cancel transaction or external cancel reconciliation.
3. **Unresolved policy:** fee-buffer attribution, rounding/residual release, parent-stage cancellation scope, and cancel-request acknowledgement versus confirmed cancellation.
4. **Alternatives:** cancel remainder only; cancel plus a distinct user-requested reducing close; implicit flatten. Explicit paired operations can meet a user intent but cannot promise one atomic external action; implicit flatten changes economics without approval.
5. **Recommendation:** cancel verified unfilled remainder; retain actual fees, filled-position margin, realized PNL and all dependent close resources. Closing is a separate owned, idempotent command. Allocate reservation consumption with exact cumulative prefixes; final cancellation releases the exact unused residual.
6. **Advantages/disadvantages:** predictable accounting, no surprise close; user may still hold exposure and cancellation may wait on venue status.
7. **Financial/operational risks:** double release, refund of already incurred fees, removal of stops, or reporting a cancelled entry as a flat position.
8. **Transaction/concurrency:** fill, cancel and expiry serialize over the same owned aggregate; use fill-source uniqueness. Unknown venue outcome retains sufficient obligations; reconcile fills first, then release remaining commitments exactly once. Cancellation receipt and release journal share the caller commit.
9. **Dependencies:** D01, D03, D06, D07, D09 and D12; protection coverage and buffer policy.
10. **Required acceptance:** cancel at zero/partial/full execution; duplicate cancels and changed-key payloads; cancellation racing final fill; uneven prefix allocations; consumed fee preserved; pending versus live obligations independently reconstructed.
11. **Example:** reserve 100 margin and 2 fee buffer for ten equal-price units; four fill consuming 40 margin and 0.8 entry fee under this illustrative fee model. Confirmed cancellation releases 60 margin plus 1.2 unused fee buffer, not the spent 0.8 or the four units' 40 margin. A live venue may require a separately reserved cancel fee.
12. **Owner approval:** buffer model, cancellation charges, dust/residual handling, parent-versus-stage scope, and permitted paired cancel/close UX?

## D03 — Protected-close capacity

1. **Existing approved requirements:** accepted offline capacity pins original profile/certificate and prevents failed growth/rebase draining old close allowance. Valid in-domain reducing exits retain approved deficit behavior. No approved durable retention or physical provisioning guarantee exists.
2. **Current implementation:** pure reservation/epochs and deterministic journal/recovery contracts; no durable pool, physical quota or account-wide admission authority.
3. **Unresolved policy:** retained logical ceilings, emergency/retry overhead, retention after flat, capacity exhaustion and operational provisioning ownership.
4. **Alternatives:** expire/reclaim live close allowances; retain indefinitely while dependent exposure exists; atomically replace with a fully provisioned proven successor. Reclamation improves utilization but invalidates closure assumptions.
5. **Recommendation:** non-expiring dependent close obligation; release only proven unused future work, retain spent/evidence accounting, and replace only when the successor and all financial changes commit atomically. Bound new admission and budget recovery/verification/retries independently.
6. **Advantages/disadvantages:** preserves admitted proof/provenance; stranded/long-lived exposure ties up resources and historical evidence consumes storage even after flat.
7. **Financial/operational risks:** admitting on theoretical ceilings without provisioning; starvation by stale reservations; assuming logical allowance guarantees RAM, disk, DB availability or a market fill.
8. **Transaction/concurrency:** lock shared physical/logical admission authority where actually shared, then owned account/pools/reservations. Consume actual settlement intent with the fill; failed transaction leaves committed close state unchanged, but cannot refund real CPU/IO spent. Lease expiry does not release the obligation.
9. **Dependencies:** D04–D07, D09, D12; pinned immutable profiles and calibration.
10. **Required acceptance:** concurrent over-reservation; failed growth; close/rebase race; old-profile recovery; remaining/consumed/released reconciliation; retained evidence quotas; no expiration on worker crash. Physical claims need separate measured workload evidence.
11. **Example:** pool ceiling 1,000 logical units, existing close obligation 600, proposed additional obligation 500. Reject growth or independently provision more; do not borrow the old 600. A new profile costing 400 cannot replace the old one until every remaining obligation and retained cost is proven.
12. **Owner approval:** non-expiry/release/replacement rules, pool ownership/ceilings, overhead and evidence retention, admission behavior when storage is constrained, and operator duties?

## D04 — Market prices or fees exceeding the certified domain

1. **Existing approved requirements:** accepted conditional certificates bound price/fee/quantity/work; A requires trusted versions, exact economics and exits not denied solely for insufficient funds. Insufficient funds and unsupported arithmetic/provenance are different failures.
2. **Current implementation:** `CloseReservation.Reduce` checks MaximumPriceUnits and MaximumFeeRateUnits; no certified out-of-domain settlement path.
3. **Unresolved policy:** configured deterministic paper domain, positive/negative fee representation, fee changes, real-market gap handling and source incident classification.
4. **Alternatives:** bounded paper universe; prospective domain expansion after proof; separately certified wider emergency path. Clamp price/fee or bypass limits is unacceptable because it falsifies settlement or removes the resource proof.
5. **Recommendation:** document/prove the supported paper domain before exposure; refuse unsupported new exposure; widen prospectively only with proven resources and retained old obligations. Treat an out-of-domain observation as a material incident, not a fictitious fill. Wider live-market behavior needs its own design under D05.
6. **Advantages/disadvantages:** truthful, testable guarantees; bounded paper scope cannot claim universal live exit availability and expansion may be expensive.
7. **Financial/operational risks:** a gap or fee change can strand unsupported exposure; silently reusing a cheaper certificate underestimates costs; rejecting a genuine venue fill from the audit trail hides liabilities. Preserve raw facts in bounded incident evidence until authorized settlement can represent them.
8. **Transaction/concurrency:** exact prospective re-certification and aggregate headroom acquisition precede atomic epoch replacement; old epoch survives rejection. Versioned market schedules bind each fill. No half-committed domain upgrade.
9. **Dependencies:** D03, D05, D06, D07, D12; instrument/fee capability models.
10. **Required acceptance:** exact-boundary and just-outside prices/fees; stale/wrong schedule; rejection leaves financial state intact; failed expansion preserves old resources; no clamping/downcast; genuine external-fill ingestion remains durably distinguishable from settled state.
11. **Example:** certified maximum price 1,000; observed 1,001. Recording a fill at 1,000 changes PNL and fees. Either a separately proven extension handles 1,001 or it remains an explicit unresolved incident; existing 1,000 certificate proves neither availability nor settlement at 1,001.
12. **Owner approval:** paper domain values and authority, violations, fee/rebate coverage, external-fill evidence obligations, and whether a wider emergency domain must exist before activation?

## D05 — Emergency risk-reducing exits

1. **Existing approved requirements:** A permits loss/fee deficit during valid reductions, blocks new exposure with deficit and requires explicit admin settlement. PR-03/PR-06/PR-09 preserve protection and authorized closing. No approval exists to invent prices, funds or bypass exactness.
2. **Current implementation:** bounded offline reduction planner; no runtime emergency workflow, live adapter or protection execution integration.
3. **Unresolved policy:** emergency triggers, operator/system authority, missing/stale data, out-of-domain arithmetic, venue unavailable, liquidation, and response-time obligations.
4. **Alternatives:** independently certified reducing-only emergency path; venue-native pre-positioned protection; operator-assisted reconciliation/exit. These can complement each other; none guarantees liquidity or uptime. Unchecked emergency writes are rejected.
5. **Recommendation:** capability-specific workflow with separate resources, authenticated authorization and audit, quantity-capped reducing actions, trusted executable price provenance and no new position/reversal. Use confirmed native protection where supported; escalate unsupported states without manufacturing a fill. Activation remains blocked until required cases are proven.
6. **Advantages/disadvantages:** narrow emergency authority reduces accidental growth; still depends on venue/infrastructure availability and needs rehearsed operational handling.
7. **Financial/operational risks:** panic duplicate close, wrong hedge leg, protection gaps, real slippage/deficit, operator impersonation and assuming stop trigger equals execution price.
8. **Transaction/concurrency:** emergency/manual/stop/TP fills share position and protection authority; commit only actual execution with exact fee/PNL/deficit. External intent is outboxed; uncertain submit/cancel reconciles before replacement. It cannot be made atomic with PostgreSQL by holding a database transaction across network IO.
9. **Dependencies:** D03/D04/D06/D07/D08/D11/D12; venue reduce-only and protection capabilities.
10. **Required acceptance:** gap, partial liquidity, missing mark, venue timeout, unknown close, concurrent stop/manual fill, restart and denial of unauthorized emergency use. Deficit cases preserve no-growth gate; test no reversal and effective residual protection.
11. **Example:** two units remain; a stop fills 0.7 while manual emergency close is pending. Reconcile the stop, cap any remaining close to 1.3 and update protection. Never execute another two units from a stale snapshot.
12. **Owner approval:** trigger classes, authorities, permitted instruments/actions, fallback/escalation and response obligations, and treatment of missing executable prices or unsupported domain?

## D06 — Retry-budget exhaustion

1. **Existing approved requirements:** receipt-first same-command replay and capacity separation are accepted offline; external UNKNOWN outcomes must not be blindly resubmitted. No production retry count/time budget is approved.
2. **Current implementation:** deterministic journal replay/CAS and notification-specific retries; these do not supply a financial transaction retry service or shared operational authority.
3. **Unresolved policy:** retryable error classes, attempt/time/IO budgets, jitter/backoff, operational resource partition, reducing-path escalation and fairness.
4. **Alternatives:** bounded whole-transaction retries with escalation; indefinite retries; immediate failure/manual resolution. Indefinite retries can starve protection; immediate failure limits load but needs reliable incident handling.
5. **Recommendation:** bounded classified retries with the original command identity, fresh snapshot and complete revalidation; resolve unknown commit before mutation. Separate spent operational work from economic capacity. Exhaustion leaves an explicit durable pending/incident state where possible, with new exposure halted for unresolved financial authority.
6. **Advantages/disadvantages:** bounded load and explainable outcomes; introduces queue/fairness design and may delay execution during contention.
7. **Financial/operational risks:** duplicate charges/fills after lost acknowledgement, retry storms, consuming protection allowance, loss of attempt history after restart.
8. **Transaction/concurrency:** serialization/deadlock abort restarts the entire caller transaction, never final SaveChanges alone. Permanent policy/ownership/domain errors are not retried as transient faults. Attempt telemetry may be independently durable operational evidence but grants no financial authority and cannot decrement committed close state outside settlement.
9. **Dependencies:** D03/D05/D10/D11/D12; transaction classification and bounded reconciliation.
10. **Required acceptance:** forced serializable abort/deadlock/timeout; crash before/after commit; changed payload; budget exhausted across restarts; operational accounting under failed transactions; exit escalation without new key or hidden capacity reset.
11. **Example:** commit succeeds, response is lost. A repeated original key returns its receipt even if current position is now closed. A new key can create a second command; it is not a safe retry. A sample three-attempt scenario is an acceptance fixture, not a selected retry default.
12. **Owner approval:** count/time/backoff/queue budgets, retry classification, exhausted-entry and exhausted-exit response, escalation owner and observability obligations?

## D07 — Cross Margin

1. **Existing approved requirements:** PR-02 requires Isolated and Cross Margin with unified staged risk; PR-04/07/08 require venue-aware owned accounts/products. A retains deficit/reducing policies. Approved isolated settlement is not pooled settlement approval.
2. **Current implementation:** margin enums/previews and isolated segregated-margin offline settlement; no pooled equity, maintenance, liquidation or persistent margin-group authority.
3. **Unresolved policy:** eligible collateral/haircuts, unrealized credit, order/position margin, maintenance tiers, offsets, fees/funding, deficit scope, liquidation and negative-equity handling; venue semantics differ.
4. **Alternatives:** isolate all positions; pool one settlement currency per owned venue account; multi-asset haircut/conversion pool; portfolio offsets. Complexity and model risk increase across those choices. Never pool distinct owners or assume balances on different venues are freely transferable.
5. **Recommendation:** explicit owned MarginGroup and model version, initially propose a single-settlement-currency capability; maintain one authoritative collateral encumbrance and aggregate valuation snapshot. Venue-specific calculators produce typed initial/maintenance/stress requirements. Group lock prevents double pledge. Multi-asset and offsets require separate policy/evidence. See companion section 4.
6. **Advantages/disadvantages:** reuse collateral with coherent audit and exposure limits; correlated losses affect all group members, calculation/protection/recovery are materially more complex than isolated mode.
7. **Financial/operational risks:** duplicate collateral, crediting unrealized profit twice, stale mark/conversion, funding drain, venue liquidation before application response and one position consuming another's close overhead.
8. **Transaction/concurrency:** orders/fills/cancel/funding/mark-limit updates serialize on the group with user-limit/account authorities; atomically transfer encumbrance without creating cash. Unknown external orders remain encumbered. Cross-model reductions require new exact settlement contracts, not unchanged isolated release formulas.
9. **Dependencies:** D03–D06/D09/D10/D12; instrument/mark/fee/venue capabilities and aggregate stress proof.
10. **Required acceptance:** two orders competing for one pool; funding/mark crossing maintenance during fill; multi-position close/deficit; no cross-owner or cross-venue pledge; isolated/cross segregation; recovery reconstructs aggregate encumbrance and all pending unknown obligations.
11. **Example:** eligible equity 1,000, open requirement 400, pending initial requirement 300, fee/exit buffer 50 gives 250 entry headroom under a model subtracting these disjoint obligations. Two new orders each requiring 200 cannot both be admitted. Margin transfer changes these buckets, not wallet wealth.
12. **Owner approval:** exact eligible assets/group scope, valuation and unrealized credit, offsets/haircuts/tiers, fees/funding, liquidation/deficit liability, protected-exit resources and mode-conversion policy?

## D08 — Hedge Mode

1. **Existing approved requirements:** A explicitly approves ONE-WAY V1, opposite-side reductions and no reversal; PR-04/08 preserve future venue capabilities. A future Hedge option does not repeal ONE-WAY.
2. **Current implementation:** net-position validators and account/symbol active-position assumptions; no independent opposing legs or per-leg protection/settlement integration.
3. **Unresolved policy:** leg netting, margin offsets, simultaneous long/short risk, mode changes while orders/positions exist and venue leg identifiers.
4. **Alternatives:** retain ONE-WAY; explicit independent Hedge legs; separate accounts per direction. Inferring legs from order side is unsafe because a sell can close long or open short.
5. **Recommendation:** preserve ONE-WAY now; carry explicit PositionMode/Leg identity at future abstraction boundaries, rejecting unsupported modes. Approve Hedge only with separate leg risk/margin/protection/reconciliation semantics and reviewed uniqueness migration.
6. **Advantages/disadvantages:** explicit identity avoids wrong-leg actions and future schema ambiguity; adds keys, routing and combined-risk complexity, with no current execution benefit.
7. **Financial/operational risks:** net zero hiding gross obligations, wrong-leg reduce-only, double-close and assuming a hedge removes fees/liquidation risk.
8. **Transaction/concurrency:** group/account authorities coordinate both legs; lock legs in stable order. Protections and fill receipts include target leg; ONE-WAY uniqueness remains until an approved schema change. Reject mode switch with outstanding obligations unless a reviewed conversion workflow proves safety.
9. **Dependencies:** D03/D05/D07/D09/D10/D12; venue semantics and ownership keys.
10. **Required acceptance:** ambiguous side rejected; wrong leg denied; long/short closes cannot reverse or consume the other leg; gross risk tested when net exposure is zero; mode-switch race and historical replay preserve original mode.
11. **Example:** long five and short four are two gross legs, not a single long one for fees/protection/margin unless an explicitly approved venue model allows an offset. Closing long two must leave long three and short four.
12. **Owner approval:** enablement/scheduling, leg ownership/netting, offsets, gross risk measurement, venue mappings and allowed mode changes? No Hedge implementation is requested here.

## D09 — Two-stage and three-stage entries

1. **Existing approved requirements:** PR-02 requires single, two, three and multi-stage shared risk; existing requirements demand unified margin/reservations. Leverage changes margin, not monetary risk budget. A protects old close capacity during failed growth.
2. **Current implementation:** pure risk/weighted-average/rebase primitives; no durable parent intent/stage orchestration or unified staged admission.
3. **Unresolved policy:** stage weights/triggers, risk reference, cross-parent limits, spending realized profits, stop changes, cancelled-stage reallocation and how gross historical losses constrain remaining budget.
4. **Alternatives:** immutable stage allocations; conservative reallocation after fresh parent proof; adaptive allocations within one approved risk measure. Independent full budget per stage violates the requirement.
5. **Recommendation:** one versioned parent budget plus explicit stage suballocations; count actual filled risk, pending worst-case risk, fees/slippage and applicable historical losses under an approved metric exactly once. Unused allocation is not automatically reusable; every change/fill re-proves parent and account/group constraints. No automatic profit recycling or stop-loosening entitlement.
6. **Advantages/disadvantages:** prevents budget multiplication and makes intent auditable; conservative reservations can reduce filled quantity and adaptive plans require frequent revalidation.
7. **Financial/operational risks:** asynchronous fills after cancellation, stage race, risk measured at favorable average price, fee/stop mismatch and budgets resetting on revision/restart.
8. **Transaction/concurrency:** lock parent alongside group and stages; fill transfers pending commitment to actual exposure without double counting. Certify successor close capacity before growth/rebase; all stage/margin/risk/protection changes share the commit. External in-flight stages retain worst-case obligations until reconciled.
9. **Dependencies:** D01–D07/D10–D12; fallback-stop configuration, trigger provenance and exact average/cost anchor.
10. **Required acceptance:** examples in companion section 5; partial fills; simultaneous stages; parent revision; stop loosening/tightening; cancel/reallocate; unknown stage outcome; old-profile replay; attempted N-times budget consumption rejected.
11. **Example:** parent risk 100, allocations 40/35/25. Half of stage one executes at its planned risk: 20 actual + 20 pending + 35 + 25 = 100. Cancelling only stage one's unfilled remainder reduces committed risk to 80; that 20 cannot be reused without approved reallocation and fresh proof.
12. **Owner approval:** allocation/trigger method, metric and loss/profit treatment, stage minimums, stop revision rules, reallocation authority, expiry hierarchy and protection failure response?

## D10 — Periodic financial limits

1. **Existing approved requirements:** PR-06 confirms daily profit, daily loss, weekly profit, weekly loss, monthly loss and yearly loss limits. Reaching any applicable limit must stop applicable new exposure; existing protection remains effective. Existing positions must not be silently selected for liquidation or retention.
2. **Current implementation:** daily hypothetical preview checks; no durable period ledger aggregates, cross-account halt or approved calendar/conversion basis.
3. **Unresolved policy:** realized versus unrealized, net versus gross loss/drawdown, fees/funding/swap, amounts/percent base, account/user/exchange scope, multiple currencies/conversion, timezone/week start, latching/reset/resume, pending entries and existing positions.
4. **Alternatives:** realized net economic PNL (stable/auditable but misses floating loss); marked equity change adjusted for transfers (more responsive but data-dependent); separate realized profit and marked loss gates (asymmetric, needs explicit approval). Gross loss and peak drawdown are additional distinct metrics, not synonyms for net PNL.
5. **Recommendation:** versioned period policy with explicit metric/currency/calendar/scope and evidence; ledger-derived realized facts plus separately sourced marks/conversion when selected. Atomically enforce the union of all applicable halt causes. Propose a latched new-exposure gate and safe pending-entry block/reconciliation; position disposition is an explicit Owner choice. No accounting basis/calendar is selected here.
6. **Advantages/disadvantages:** clear causality and concurrent enforcement; realized-only lags risk, marked basis can fluctuate, user-wide aggregation costs more and cross-venue facts may be delayed.
7. **Financial/operational risks:** double fees, transfer-as-profit, missing funding, FX arbitrage between conversions, timezone switching/reset loopholes, late fills and reading a stale aggregate as permission.
8. **Transaction/concurrency:** shared user/scope-period authority precedes account locks. Entry/fill/fee/funding/valuation/halt transitions use the same versioned gate. Re-evaluate reservation admission on every operation. Real losses/gaps can exceed a threshold; a limit cannot undo a fill or guarantee a maximum loss. External pending cancels retain obligations until confirmed.
9. **Dependencies:** D01/D02/D06/D07/D09/D11/D12; exact accounting, marks and currency capabilities.
10. **Required acceptance:** all six limit types at equality/over threshold; simultaneous accounts crossing; overlapping daily/weekly/monthly/yearly gates; fees/funding/swap; DST/week/year and policy changes; transfers/FX/late facts; existing positions; restart; unauthorized resume; protective exit survives halt.
11. **Example:** daily profit cap 100, PNL 95; first close realizes 8 net, now 103. Gate blocks applicable new exposure. Another already executed fill is recorded truthfully. With daily loss cap 50, net -45 plus a 7 fee is -52 if fees are included; fee-excluded basis remains -45. The Owner must select the basis. A weekly loss halt remains even after the daily period resets.
12. **Owner approval:** complete policy matrix in companion section 7, including whether open positions are retained/protected, optionally reduced or liquidated; pending cancellation; latched versus dynamic halt; percentages/base; scope/currency/calendar and resume authority?

## D11 — Master Stop/Play

1. **Existing approved requirements:** existing roadmap requires authenticated/audited global/account/user controls, preservation of valid reducing/protective exits, fresh checks on Play, no loss/deficit reset or duplicate replay. PR-08 requires independent user/channel/account settings; exact precedence remains unresolved.
2. **Current implementation:** no trading Master Stop/Play engine or persistent switch hierarchy.
3. **Unresolved policy:** system/user/account/channel/strategy scope, restrictive precedence, queued work, pending cancel, open-position disposition, authorized issuers and resume rules.
4. **Alternatives:** block new exposure; block plus cancel pending entries; block plus separately authorized flatten. Pausing all actions would disable protection and is inconsistent with preserved reducing policy.
5. **Recommendation:** independent immutable halt causes with scoped policy revisions; propose deny-wins for exposure gates, explicit pending handling and separate close authority. Play removes only the authorized stop cause and revalidates all other gates. It must not resume unknown or stale queued intents automatically.
6. **Advantages/disadvantages:** composable controls and reliable audit; multiple active causes can make resumption operationally less simple and permissions must be clearly explained.
7. **Financial/operational risks:** lower-scope Play overriding global halt, mass duplicate submissions, overbroad permissions or accidental unprotected flatten.
8. **Transaction/concurrency:** stop authority locks precede account mutation; a concurrent entry either commits before Stop or sees it. External submissions already in flight remain tracked; Stop cannot retract executed fills. Resume checks current deficit, periods, metadata, risk, capacity, ownership and expiry inside the financial transaction.
9. **Dependencies:** D01/D02/D05/D06/D09/D10/D12; control authorization and venue reconciliation.
10. **Required acceptance:** entry/Stop race; scoped Play while global/period/deficit/recovery halt remains; pending unknown orders; no protection disabled; unauthorized switch; command replay/restart; no automatic loss-budget reset.
11. **Example:** user presses Play while account has a weekly loss halt and deficit. User Stop is removed, but new exposure stays blocked by both remaining causes. Closing remains separately eligible under valid reducing checks.
12. **Owner approval:** scope precedence and permissions, pending cancellation, optional flatten semantics, resumption workflow, confirmation/audit requirements and in-flight external behavior?

## D12 — Recovery high-water authority

1. **Existing approved requirements:** accepted offline recovery assumes trusted roots/heads/receipts; immutable profile and original request grammar are required. Hashes prove consistency, not authenticated commitment or anti-rollback. Independent backup assurance is unresolved.
2. **Current implementation:** deterministic backing simulates crashes/restores; no production durable replay/high-water or independently trusted restore authority.
3. **Unresolved policy:** crash-only versus rollback/administrator threat model, authoritative high-water storage, access/writer independence, acknowledgement boundary, missing/unavailable authority, retention and disaster reconciliation.
4. **Alternatives:** database commit history for crash-only recovery; independently retained verified checkpoints with a controlled restore gate; stronger independent append authority before acknowledging operations. Same-database hash chains cannot detect an entirely old valid restore; asynchronous exports leave an explicit lag window.
5. **Recommendation:** use committed DB receipts/heads for ordinary crash recovery; for disaster restore, freeze new exposure, compare independently retained expected heads and source evidence, reconcile all uncertainty, obtain controlled resumption. If zero acknowledged-loss anti-rollback is required, separately design synchronous independent attestation/acknowledgement and its availability tradeoff. No new service is selected.
6. **Advantages/disadvantages:** honest trust model and bounded replay; independent authority can be unavailable, exports may lag and strong acknowledgement requires more operational coordination.
7. **Financial/operational risks:** old backup loses receipt so retry duplicates a fill, stale worker writes after restore, compromised same-owner checkpoints, loss of profiles or assumed venue history completeness.
8. **Transaction/concurrency:** receipt/profile/event/head/checkpoint references join financial commit; use restore generation and writer fencing. External evidence publication follows committed outbox; do not independently advance financial head before commit. Reconcile export lag against durable receipts/venue fills before enabling growth; unknown history cannot be declared flat.
9. **Dependencies:** D03/D05/D06/D07/D10/D11; independent backup/restore, immutable profiles, authenticated identities and bounded evidence retention.
10. **Required acceptance:** crash before/after commit, lost acknowledgement, process restart, stale worker fence, missing/reordered/altered events, entirely self-consistent old restore against newer independent head, absent witness, export lag and missing profile. Demonstrate controlled resume after reconciliation, without resetting budgets or receipts.
11. **Example:** DB restored to event 900, independent checkpoint expects 950. Chain 1–900 can be internally valid; it cannot prove events 901–950 never committed. Freeze growth and reconstruct authority; never create fresh reservations or erase the difference. Checkpoint 940 alone also does not prove there were no acknowledged events 941–950.
12. **Owner approval:** threat model, evidence authority/location/access/retention, acceptable lag/RPO and acknowledgement meaning, restore/fencing procedure, witness outage policy and who may authorize resumption?

## 3. Additional product approvals attached to the register

PR-01 requires Owner decisions on percentage reference (signal entry, effective entry, average actual entry or another approved anchor), missing-value behavior, user/channel/account precedence, rounding and revisions. Preserve every valid supplied SL/TP; classify malformed/unsafe values explicitly rather than silently overriding them. PR-03 requires selection of a configurable strategy family and all momentum/volatility/trailing/reversal/freshness/failure parameters before any algorithm runs. PR-07 requires reviewed product-specific finance; it does not expand Phase 5 linear-USDT acceptance. These approvals interact with D04/D05/D07/D09/D10, but are not silently new D identifiers.

## 4. Financial invariants and dependency review

The companion [architecture proposal](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md) specifies the common transaction, lock order, Cross Margin, staged-risk examples, exit alternatives, limit matrix, signal/manual boundaries, product abstractions and acceptance sequence. Its invariants apply to every decision above: owned references; quantity conservation; no double pledge; one parent budget; exact cash/residual conservation; actual-fill-only settlement; fee/slippage once; receipt-first replay; original profile history; no autonomous reservation commit; protected obligations survive failed growth; explicit deficit liability; no fabricated funds or retroactive fill cancellation.

Decision dependencies are design cycles to resolve together, not a reason to start code: D03/D04/D05/D06 define the supported close envelope; D07/D09/D10 define aggregate admission; D01/D02/D11 define pending and halt behavior; D12 anchors all recovery. D08 can remain deferred while ONE-WAY and explicit unsupported-mode rejection are preserved. Cross Margin and multi-stage features may remain later implementations, but their ownership/aggregate keys must influence foundational contracts now.

Review disposition must record each ID as **approved / approved with explicit conditions / deferred with restrictions / rejected**, policy version, authorized product scope, selected numerical/configuration values, acceptance obligations and approver. Blank disposition means unresolved. No recommendation in this package is selected by document creation. Approving this design does not implicitly approve schema deployment, database permissions, implementation, Stage 4, later phases or trading.

**Stop for manual design review and approval.**
