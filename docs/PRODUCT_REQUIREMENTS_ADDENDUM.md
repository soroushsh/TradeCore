## Master requirements reconciliation — 2026-12-03 (current)

**MASTER REQUIREMENTS RECONCILED — DOCUMENTATION SYNCHRONIZED — IMPLEMENTATION NOT STARTED BY THIS MISSION.** The [canonical inventory](TRADECORE_MASTER_REQUIREMENTS.md) additively consolidates PR-01–PR-16, D01–D12, original specification/shared agreement and the current owner directive. Existing text below remains historical and unchanged. Requirements are not implementation or acceptance claims; no historical approval is broadened.

The current owner confirms separate crypto Futures/Forex, independent internal/external signals, source allowlist/denylist, LONG/SHORT/BOTH controls, distinct signal/order/fill/position/partial/full-close counters and configurable daily signal/new/opened/closed-trade plus channel/strategy/market limits. TC-MR-A–N preserves every mission domain, O preserves Discover/licensing/ranking, P preserves the original technical/messaging/API/quality requirements, Q preserves exact finance/recovery and AR01–AR12 records bounded responsibilities. No numeric quota default is selected. Closed-trade quotas must not block authorized reducing exits; counting/admission policy remains an owner decision.

All six period gates remain required: daily profit/loss, weekly profit/loss, monthly loss, yearly loss, with configurable maximum losses for all four periods. Financial accounting, timezone/calendar/currency/reset and realized/unrealized semantics remain open. TP count/percentages, breakeven condition/anchor, trailing/momentum algorithms, source conflict/precedence and stage triggers/reallocation remain unresolved. Preserve valid supplied entry/SL/TP; fallback only for missing values under approved configuration. Existing 30/70, 20/30/50, one parent budget/no recycling, minimum-R:R inclusive rejection, Follow Signal/Isolated fallback/reject-notify and 30-minute validated-receipt/no-extension directions remain intact.

[MR acceptance scenarios](PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md) are PLANNED / NOT RUN; [open settings](PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md) remain open. Incoming account foundation is implemented/author-validated pending independent review; Stage 3B.1 retention-only/R1 acceptance is unchanged. No source/test/build/database/credential/exchange-selection/trading/Git commit action occurs. See [preservation report](TRADECORE_MASTER_REQUIREMENTS_RECONCILIATION_REPORT.md). STOP.

---

# Confirmed product requirements addendum

## PR-16 — Concurrent multi-signal and multi-position trading — 2026-11-29

Authority: Owner attachment `cc2dffaf-2d51-45bf-91e5-d9e4923ba3db/Pasted text.txt`. **Confirmed additional product scope**, preserving PR-01–PR-15 and all approved financial/security/master/shared contracts. Simultaneously process independent signals from multiple authorized channels, indicators, strategies and external providers; manage multiple owned exchange/broker accounts and concurrent LONG/SHORT positions across instruments with independent signal/parent identities, protection and risk accounting. Support **LONG_ONLY, SHORT_ONLY, BOTH** for new exposure; valid reducing/protective actions remain allowed under their own checks.

Provide configurable maximum concurrent positions, directional exposure, aggregate monetary risk and instrument/channel/strategy/account/venue limits; no numerical defaults are approved. Include pending orders and UNKNOWN execution obligations in applicable individual/aggregate finance, margin/risk and operational-capacity gates. Prevent duplicate signals, collateral double pledge, risk-budget multiplication and periodic-limit bypass; never silently merge unrelated parents or conflicting protection sets.

Concurrent Cross/Isolated positions require actual venue support and owned segregated/pool authority. Preserve ONE-WAY V1: simultaneous LONG/SHORT on different instruments is compatible; same-instrument opposite legs require explicit future Hedge semantics. Reserve position-mode/leg identity, implement no Hedge or active mode switch. Reject/defer conflicting same-instrument ONE-WAY growth until reviewed attribution policy; do not allocate one net position independently to unrelated signals.

The Owner also approves defaults/high-level D01–D12 directions recorded in the [decision package](PHASE5_STAGE3B_DECISION_PACKAGE.md) and [architecture proposal](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md), including Follow Signal/Isolated missing fallback/reject-notify, increasing monetary-risk allocation (two-stage 30/70; three-stage 20/30/50), one parent budget, and 30-minute validated-receipt expiration without automatic extension. Optional momentum/break-even/trailing capabilities remain unimplemented; no parameters/percentages/precedence invented. D10 default blocks growth, cancels unfilled entries and retains protection; net realized economics is a **proposed primary accounting contract for technical review**, not resolution of currency/calendar/residual/reset details.

Only the dependency-safe first offline Stage 3B reservation contract slice and deterministic validation are authorized. Product concurrency requirements do not enable production execution, Cross settlement, Hedge, financial persistence, later phases or any database/credential/permission action. Historical provider approval remains bounded. See [offline scope/evidence](PHASE5_STAGE3B_OFFLINE_CONTRACTS.md). Other requirements remain preserved.

## PR-11 clarification — automatic minimum Reward:Risk filter — 2026-11-29 (current authority)

Authority: Project Owner's “TradeCore — PR-11 Reward-to-Risk Filter Clarification” message. This additive clarification supersedes conflicting PR-11 requirement/proposal statements below; historical content is preserved. All other requirements and approved financial policies remain unchanged.

**Confirmed primary user-facing filter:** the user configures only the **minimum acceptable Reward:Risk ratio**, using arbitrary valid positive ratios such as 1:1, 2:1, 3:1, 4:1 or 2:3. These are examples, not a restricted preset list or a selected default minimum. Users do **not** manually enter Entry, Stop Loss, Take Profit or other per-signal trading parameters for the automatic filter.

Signal facts originate automatically from Telegram channels, indicator-generated signals, Strategy Engine signals, authorized external providers and licensed API/webhook sources. The system must:

1. Receive and parse the authorized signal.
2. Resolve Entry, SL, TP and staged-entry information from that signal.
3. Apply previously approved user-configured percentage SL/TP fallbacks only for the corresponding missing value; preserve valid supplied values. This clarification invents no percentages, precedence or new fallback authority.
4. Resolve effective venue-rounded prices/quantities and trusted instrument specifications.
5. Calculate the applicable exact Reward:Risk including relevant costs.
6. Compare against the user's minimum using inclusive equality.
7. Reject a signal whose calculated ratio is below that minimum.
8. On a ratio pass, continue through every remaining mandatory financial/risk/ownership/capacity/security and applicable source/venue/operational check.
9. Revalidate whenever relevant signal or execution parameters change.
10. Record the calculated ratio and the ratio-pass/rejection reason, separately from overall admission/execution status.

For minimum **3:1**, calculated **4:1 passes**, **3:1 passes**, **2:1 fails and is rejected**. A below-minimum ratio is not routed to a manual-review override of this confirmed filter. Passing the ratio alone never authorizes execution or implies profitability. Missing/uncomputable facts cannot silently pass; resolving them must not create a mandatory manual price-entry workflow for automatically received signals.

**Status correction:** exact-target-with-tolerance and range-filter modes are optional, **unapproved design alternatives**, not confirmed PR-11 requirements or mandatory Basic/Advanced controls. Historical statements treating them as required choices are superseded. The automatic primary flow requires only the minimum ratio; technical calculation-basis options are architecture questions, not per-signal user price inputs. Prior unrelated optional-filter/configuration discussions do not authorize bypass of the confirmed minimum when applied.

Multi-target and multi-stage calculation basis remains under architecture review, including TP-specific/final/weighted planned exits, costs/coverage and lifecycle horizon. Weighted net reward / total modeled risk remains a proposal, not an approved default. The clarification confirms comparison and automatic input provenance without selecting that unresolved financial model.

Protective/reducing exits remain exempt from blocking by the admission ratio filter; actual fills stay immutable. Parent risk ceilings, protected-close obligations, exact/cost-once accounting, ownership, venue/source rights, expiration (confirmed 30-minute default with other timing semantics unresolved), and all D01–D12 dispositions otherwise remain unchanged. Other manual trade-request pathways under PR-15 are not removed; they cannot be imposed on this automatic signal flow.

See [configuration/architecture clarification](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md) and [decision-package correction](PHASE5_STAGE3B_DECISION_PACKAGE.md). Documentation only; no implementation or validation execution authorized. **Stop after recording this clarification.**

## Additional confirmed product scope — PR-11 through PR-15 — 2026-11-29

Authority: Project Owner's “TradeCore — Additional Product Requirements PR-11 Through PR-15”, attachment `8f2d1422-d3e5-445d-8027-4d5e11160da0/Pasted text.txt`. **PR-11–PR-15 extend confirmed product requirements; they authorize no immediate implementation, collection, integration, ranking/trading algorithm or external-service access.** PR-01–PR-10, shared development contracts, existing financial/security invariants, accepted provider scope and all recorded Stage 3B clarifications/proposals remain intact. Confirmed D01 minute-based expiration and **30-minute default** remain; proposed margin defaults, allocation defaults/basis, configuration precedence and unresolved D01–D12 policies are not approved here.

This additive section supplements the earlier PR-01–PR-10 record below without rewriting it. Its historical provider-review continuation has been superseded by the recorded bounded Stage 3A.2.1 closure and current documentation-only review gate. Phase 5 linear-USDT acceptance is unchanged and incomplete as a whole.

### PR-11 — Configurable Reward-to-Risk filtering

Users must be able to restrict admission using explicit **Reward:Risk** notation, with:
- enabled/disabled filter;
- minimum acceptable ratio;
- specific target ratio with configurable tolerance;
- acceptable ratio range;
- custom positive numerator/denominator, including **3:1, 2:1 and 2:3**;
- independent user/account/channel/strategy settings;
- manual-review or rejection behavior for nonqualifying signals.

Calculations must correctly handle LONG and SHORT, effective entry and Stop Loss, multiple Take Profits, staged entries and planned exit quantities, multipliers/instrument specifications, applicable fees and adverse slippage, exact arithmetic and effective venue-rounded prices/quantities. Revalidate when relevant entry prices, stops, targets, allocations or specifications change.

Provide TP1, TP2, TP3, final-target and weighted-planned-exit alternatives. **Recommend weighted net reward relative to total modeled risk for Owner review; it is not an approved default.** Ratio policy, tolerance units, missing-target behavior, staged assumptions, scope precedence and filter failure behavior need detailed approval. A ratio is not proof of profitability. Filtering is an admission control and must never prevent valid protective or risk-reducing exits.

### PR-12 — TradeCore Discover

Provide a future discovery capability for Iranian/Persian-language and international Telegram channels, cryptocurrency and Forex signal providers, analysts, strategy providers, authorized indicator-generated sources and other legitimate financial signal services.

Future filters cover language, region, market, provider type, performance, risk, trading style, subscription cost and evidence quality. Support favorites, provider profiles, comparison and user-controlled subscriptions. A favorite/subscription or popular listing is not verified financial performance, data access, execution authorization or a risk-policy override. No Discover implementation or actual provider collection/listing is performed by this assignment.

### PR-13 — External signal source research and integration

Future legitimate research candidates include:
- TradingView Ideas and analyst discovery; TradingView Editors' Picks;
- MQL5 Signals and the MetaTrader ecosystem;
- cTrader Copy, Darwinex and Myfxbook;
- TGStat and Telemetrio;
- authorized Telegram channels, licensed signal providers, official APIs, authorized webhooks, and other reputable sources identified during separately authorized research.

These are **candidate names, not approved integrations or verified API/licensing availability**. Discovery, human-readable display, performance-data access, signal ingestion and automated execution permissions are separate. Public availability does not establish permission for automated collection, processing, commercial redistribution or execution; webhook availability supplies no automatic execution right.

Record the Owner-supplied restriction that TradingView standard content/data terms restrict non-display processing and automated trading, including prohibited alert/webhook uses. Treat this as an eligibility constraint supplied by the Owner, not a fresh terms review or claim of an available contractual exception. Applicable contracts/official supported interfaces/access rights/licensing/commercial-use authorization must be evidenced before enabling any action. Source-specific current terms and permissible exceptions require future authorized review; none was accessed here.

Respect Telegram content-access, redistribution and automated-collection restrictions. Do not scrape restricted content, bypass access controls, access private channels without authorization or use undocumented endpoints. Unsupported or unlicensed integrations remain disabled.

The future source-eligibility registry must record provider identity, supported markets/content, provenance, access method, licensing status, separate display/collection/processing/automated-execution permission, regional availability, evidence reliability and integration status. Also distinguish performance access, ingestion and redistribution rights in the conceptual design so one allowed use cannot silently enable another. Registry design/permissions evidence, revocation and enforcement require review; no registry implementation or provider authorization is created here.

### PR-14 — Signal provider analytics and ranking

Provide an independent future evaluation/ranking engine considering verified trading history; net returns after costs; win rate; profit factor; average realized Reward:Risk; maximum drawdown; expectancy; frequency; sample size and track-record duration; consistency; exposure/leverage; consecutive losses; publication timestamps; lawfully available edit/deletion history; execution delay; completeness; reproducibility; and evidence confidence.

Keep the following performance classes distinct:
1. Provider-reported performance.
2. Independently verified actual performance.
3. TradeCore paper-simulated signal performance.
4. Backtested performance.
5. Insufficient or unavailable performance evidence.

Prevent cherry-picking, survivorship/look-ahead bias, duplicate signals, retrospective signal modification and misleading comparisons. Do not fabricate missing trades or assume every signal was executable. Subscriber counts, likes, advertising and self-reported win rates cannot establish financial superiority. Future methodology, score weights, sample minimums, time windows and risk adjustment require design review/approval. Historical performance does not guarantee future returns. No scoring method or ranking default is approved.

### PR-15 — Signal quality and unified admission

Every intent passes applicable source authorization, signal validation, configured user filters, financial risk admission, venue capabilities and operational safety. Apply consistently to Telegram, authorized external providers, licensed API/webhook sources, internal indicators, strategies and manual requests where applicable. Manual or internal provenance cannot bypass relevant mandatory controls; manual requests may have a different legitimate authority path from an external provider.

Discovery, analytics, incoming parser, configuration resolver, risk admission, execution and outgoing messaging remain separate responsibilities. Rankings cannot override user limits, ownership, financial/security controls or mandatory gates. Discovering, evaluating, recommending for manual consideration and authorizing actual execution are separate states. Review/approval of a nonqualifying signal is not permission to bypass mandatory risk/security controls.

### Architectural dependencies and next gate

The [Stage 3B decision package](PHASE5_STAGE3B_DECISION_PACKAGE.md) maps PR-11–PR-15 to existing D01–D12 dependencies without creating new D identifiers. The [architecture proposal](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md) adds conceptual boundaries for exact ratio evaluation, source eligibility, independent evidence analytics and unified admission. Requirement confirmation is not architecture/default approval. No arbitrary phase, implementation date or new acceptance scope is assigned.

Foundation influence now: owned provider/source/signal/revision/configuration identity; exact cost/currency/scenario contracts; immutable effective settings/evidence provenance; action-specific eligibility; consistent admission and caller-transaction participation. Discovery UI/catalog, research/connectors, live collection/ingestion, analytics/ranking and algorithms remain future separately authorized implementations. Existing Indicator/Strategy/Backtesting/Multi-Exchange/Multi-Broker requirements are preserved.

**Unresolved Owner review:** ratio basis/threshold/tolerance/range/exit-plan and staged assumptions; enabled/default/failure and precedence behavior; source/license evidence and revocation governance; discovery comparison/subscription semantics; analytics metric definitions/cohorts/weights/samples/windows/risk adjustments; admission review/revalidation handling. Preserve protection and actual fills in every case. No external services, credentials, code/tests, builds/tests, PostgreSQL, permissions/migrations, installations, commits/pushes or deletion were accessed/performed. **Stop for manual review; Stage 3B production implementation remains unauthorized.**

2026-11-29, Asia/Dubai. **PR-01 through PR-10 are approved additional product scope. Implementation and unresolved policy decisions are not authorized by this addendum.**

Authority: the Project Owner's “Additional Project Owner Product Requirements” message and subsequent continuation authorization, attachment `dcd67632-f219-4bb6-b3e4-432add6b2746/Pasted text.txt`. This record preserves the fuller original requirements alongside the continuation's summaries, including minimum quantities/notional, venue fees, independent channel settings and Forex broker abstractions.

The requirements supplement the original specification, shared development contract, roadmap, decisions and handovers. They replace none of those requirements or approved financial/security/architectural constraints. The current Phase 5 **linear-USDT** acceptance scope remains unchanged. No Stage 3B, arithmetic-program Stage 4, Phase 6, exchange integration, execution or trading implementation is started or authorized here.

## PR-01 — Channel signal execution

Receive trading signals from authorized channels, open positions and manage Stop Loss and Take Profit orders. When either protective value is missing, use the corresponding user-configured percentage-based fallback. Preserve valid values supplied by the signal.

Percentage reference, precedence, validation, failure behavior and application to later signal revisions require explicit design approval. Preserve the independent messaging/signal-parsing boundaries, authentication, ownership and previously established user/channel default requirements.

## PR-02 — Cross Margin and staged entries

Support both Isolated Margin and Cross Margin, single-stage and multi-stage entries, and one unified risk budget across all stages. Preserve the previously established staged-entry and shared margin/reservation requirements.

Margin models, venue capabilities, concurrent stage allocation, partial fills/cancellation and revalidation dependencies must be reviewed before implementation. No new allocation or margin policy is selected here.

## PR-03 — Momentum-aware Take Profit management

Support configurable intelligent exit management that can avoid premature partial exits when market momentum indicates rapid movement toward subsequent profit targets.

Protective exits and approved risk limits must remain effective. Executed fills must not be retroactively altered. Exact momentum criteria, target allocations and protective behavior require Project Owner approval.

## PR-04 — Multi-venue instrument normalization

Support differences in symbol names, contract multipliers, contract sizes, tick sizes, quantity steps, minimum order quantities, minimum notional, settlement currencies, fee schedules and venue-specific trading rules.

Preserve trusted/versioned venue metadata and instrument identity requirements; symbol spelling alone does not establish equivalence. Normalization, rounding and capability validation depend on approved instrument/venue contracts. This addendum invents no exchange endpoints, metadata, fee rates or execution rules.

## PR-05 — Configurable Indicator and Strategy Engines

Support indicator-generated signals, configurable indicator parameters, combinations of indicators, strategy execution and future backtesting.

Market-data provenance, strategy/configuration versioning, execution boundaries, backtesting assumptions and acceptance criteria require design review. No indicator, strategy, combination rule or backtest model is selected.

## PR-06 — Periodic profit and loss limits

Support user-configured **daily and weekly profit and loss limits**, while preserving the previously established **monthly and yearly loss limits** and existing daily loss requirements.

When an applicable limit is reached, prevent new exposure according to the approved risk policy. Existing position protection must remain effective. Position closing, profit/loss calculation semantics, fee/funding/swap/conversion treatment, period/reset boundaries and concurrent enforcement require explicit decisions. This record does not choose realized versus unrealized treatment, automatic closing or reset timezones.

## PR-07 — Cryptocurrency and Forex

The final product must support both cryptocurrency and Forex markets. Design suitable instrument, settlement, margin, profit/loss, contract-size, lot-size, pip-value, currency-conversion, swap and broker abstractions.

Do not generalize the existing linear-USDT settlement formulas to Forex. Market-specific formulas, currency conversion/provenance, broker capabilities and acceptance suites require reviewed contracts. Current Phase 5 acceptance is not expanded to Forex or other settlement models.

## PR-08 — User-controlled multi-exchange and multi-broker configuration

Users must be able to configure supported exchange/broker accounts, venue selection, trading preferences, independent risk and leverage policies, and execution settings.

Preserve independent user and channel settings, strict account ownership and venue capability validation. Credential handling, configuration precedence, account isolation and capability contracts require review. No runtime identity, credential-store or permission changes are authorized here.

## PR-09 — Manual position closing

Users must be able to issue an authorized manual position-closing command. Validate account ownership, current position state, actual execution outcomes, idempotency and protection consistency.

The command must integrate with the reviewed execution/state/protection contracts. Partial fills, retries, concurrent protective fills and reconciliation require explicit acceptance criteria; this addendum selects no unapproved closing policy.

## PR-10 — Existing requirements preservation

Every previously established requirement in the original specification, shared development contract, roadmap, decisions and developer handover reports remains preserved. Do not silently discard an existing requirement when reconciling this addendum.

Existing safeguards and requirements, including independent messaging/parsing, user ownership, approved deficit handling, adverse rounding, global Stop/Play, periodic loss limits and prior risk/execution constraints, retain their existing authority. Historical handovers remain unchanged.

## Dependency and scheduling boundary

Before implementation, review detailed policies, architecture, acceptance criteria and dependencies with the Project Owner. The dependencies identified above describe analysis still needed; they are not approved architecture or new product decisions.

No implementation phase or delivery sequence is assigned by this addendum. Roadmap placement requires dependency analysis and approval where required. Completion of isolated provider review would not authorize these features, production persistence, later phases or trading automatically.

Current continuation: complete independently attributable Stage 3A.2.1 review coverage. See [acceptance readiness record](PHASE5_STAGE3A21_ACCEPTANCE_REVIEW.md), [roadmap](ROADMAP.md), [decisions](DECISIONS.md), [status](PROJECT_STATUS.md) and [developer handoff](DEVELOPER_HANDOFF.md).
