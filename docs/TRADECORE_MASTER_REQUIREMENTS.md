# TradeCore canonical master requirements

Revision MR-01 — 2026-12-03, Asia/Dubai. Mission: master product requirements reconciliation, documentation only.

**MASTER REQUIREMENTS RECONCILED — DOCUMENTATION SYNCHRONIZED — IMPLEMENTATION NOT STARTED BY THIS MISSION.** Phase 5 remains incomplete. The already delivered read-only account foundation remains implemented and author-validated, pending independent review; this mission neither removes that implementation nor accepts it independently.

## Authority and reading rules

This is the canonical consolidated inventory and ID index, read together with the preserved source documents. It does not replace their detailed contracts, qualifications, evidence, historical text or original scenario identities. Later explicit owner dispositions govern only their stated scope. Unresolved conflicts remain visible. Missing original material is never reconstructed as owner authority. Current mission authority is attachment `c9a6524b-af06-43dc-89fe-8115d2b65dd3/Pasted text.txt`.

Each inventory row has one of the owner's classification labels. **OWNER APPROVED** records a confirmed direction, not implementation. **OWNER CONFIRMED — CONFIGURATION VALUES PENDING** records required configurability without selected values. **HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING** carries an original requirement without asserting delivery. **PROPOSED DESIGN — NOT APPROVED** and **OPEN OWNER DECISION** confer no authority. **IMPLEMENTED**, **VALIDATED** and **INDEPENDENTLY ACCEPTED** are evidence classifications confined to the exact slice in the evidence table below; none implies the entire product requirement is complete. “Implementation pending” means the full requirement is not established by this reconciliation; partial historical work may exist.

New IDs `TC-MR-*` supplement PR-01–PR-16, D01–D12, O01–O10, package-local S01–S04, A01–A22, AC/DB/SEC/OPS, AF and historical PDR identifiers. No existing ID is renamed. New future scenarios `MR-AT-*` live in the [acceptance matrix](PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md); all are **PLANNED / NOT RUN**.

## Source index

| Key | Actual available authority / evidence |
|---|---|
| SRC-M | [Original master specification archive](TRADECORE_MASTER_SPECIFICATION_ARCHIVE.md), exact original attachment `b4fe0baf-2c33-44cf-b5be-1b29e281b8a4/Pasted text.txt` also available locally |
| SRC-W | [Shared development agreement archive](SHARED_DEVELOPMENT_AGREEMENT_ARCHIVE.md), amendments in [handover](../TRADECORE_HANDOVER_CODEX_02.md); current path E:\Development\TradeCore, interchangeable sequential team, no self-acceptance |
| SRC-P | [Product addendum](PRODUCT_REQUIREMENTS_ADDENDUM.md); original PR-01–PR-10 attachment `dcd67632-f219-4bb6-b3e4-432add6b2746`, PR-11–PR-15 attachment `8f2d1422-d3e5-445d-8027-4d5e11160da0`, and approval/PR-16 attachment `cc2dffaf-2d51-45bf-91e5-d9e4923ba3db` available locally |
| SRC-D | [Decision package](PHASE5_STAGE3B_DECISION_PACKAGE.md), latest dated approval and PR-11 clarification; [pending decisions](PHASE5_STAGE3B_PENDING_DECISIONS.md); [architecture proposal](PHASE5_STAGE3B_ARCHITECTURE_PROPOSAL.md). Historical pending labels do not reopen later approved portions |
| SRC-2 | Six Stage 3B.2 documents: [architecture](PHASE5_STAGE3B2_ARCHITECTURE_DESIGN.md), [database](PHASE5_STAGE3B2_DATABASE_DESIGN.md), [security](PHASE5_STAGE3B2_SECURITY_DESIGN.md), [matrix](PHASE5_STAGE3B2_REQUIREMENT_ACCEPTANCE_MATRIX.md), [register](PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md), [handoff](PHASE5_STAGE3B2_IMPLEMENTATION_HANDOFF.md). The separate architecture/database/security handoff remains an additional historical source |
| SRC-C | [Status](PROJECT_STATUS.md), [roadmap](ROADMAP.md), [decisions](DECISIONS.md), [developer handoff](DEVELOPER_HANDOFF.md), [TradeCore handover](../TRADECORE_HANDOVER_CODEX_02.md), and earlier [MEE handover](../MEE_PROJECT_HANDOVER.md) |
| SRC-A | [Read-only account foundation report](READ_ONLY_ACCOUNT_FOUNDATION_01.md); owner attachment `2485c3b8-184a-4362-87fa-d4b565679cec/Pasted text.txt` available locally |
| SRC-F | [Exact settlement contract](PHASE5_EXACT_SETTLEMENT_CONTRACT.md), [offline reservation contracts](PHASE5_STAGE3B_OFFLINE_CONTRACTS.md), [protected resource contract](PHASE5_STAGE3B1_PROTECTED_DEPENDENCY_RESOURCE_CONTRACT.md), [independent acceptance](PHASE5_STAGE3B1_WORK_BUDGET_INDEPENDENT_REVIEW.md) |
| SRC-R | Current reconciliation directive above; explicitly reconfirms A–N, quotas, allowlist/denylist, TP/breakeven/trailing and twelve responsibilities without approving unspecified settings or implementation |

The original PR-11 minimum-filter clarification and older trading examples are available as source-labelled repository records; a separate original clarification attachment and the lost earlier conversation history were not located. The current directive and SRC-A explicitly reconfirm the $100 / 2% / 3:1 example. Do not invent its missing historical price assumptions. Source availability and SHA-256 provenance are in the [reconciliation report](TRADECORE_MASTER_REQUIREMENTS_RECONCILIATION_REPORT.md).

## A. Markets and instruments

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-A01 | OWNER APPROVED | Separate Cryptocurrency Futures and Forex support; market-specific instrument and financial models. Existing Phase 5 linear-USDT acceptance does not include Forex, inverse or quanto settlement | PR-07; SRC-M/P/R |
| TC-MR-A02 | OWNER APPROVED | Independent contract size/multiplier, precision/tick/step, lot, pip size/value, directed conversion and settlement currencies, margin/maintenance, fee/rebate, funding and swap semantics. Never reuse crypto settlement formulas or assume USDT=USD for Forex | PR-04/07; D04/D07; SRC-D |
| TC-MR-A03 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | LBank and Ourbit remain requested independent exchange integrations. Multi-exchange/multi-broker and multiple owned accounts remain required. No first exchange is selected; eventual initial V1 venue does not remove extensibility | SRC-M §11/18; PR-08; SRC-A |
| TC-MR-A04 | OWNER APPROVED | Versioned trusted instrument identity and original/effective prices; symbol spelling alone cannot normalize products. Enforce minimum quantity/notional, side-aware adverse rounding and capability validation; unknown capability unavailable, no invented endpoints/metadata | PR-04; SRC-M §10–11; SRC-D |

## B. Sources and signal history

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-B01 | OWNER APPROVED | Multiple independent channels and external/internal sources; per-user and per-channel enable/disable, source selection, subscriptions and independent settings | SRC-M §6–9; PR-16; SRC-R |
| TC-MR-B02 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Explicit source allowlist and denylist configuration; precedence/conflict rules and empty-list semantics require disposition. No implicit access permission from enabling a source | SRC-R; PR-13/15 |
| TC-MR-B03 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Telegram Bot API and authorized MTProto ingestion; message edits, updates and cancellations. Access only authorized channels/accounts and preserve original messages separately | SRC-M §7–8 |
| TC-MR-B04 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | External API and authenticated webhooks, validation, applicable signature verification, idempotency and rate limits; legitimate licensed sources only | SRC-M §7; PR-13/15 |
| TC-MR-B05 | OWNER APPROVED | Preserve owned source/message/signal identity, revisions, original validated receipt/deadline, original and normalized facts and immutable history. Revisions/retries cannot mint a fresh parent budget/deadline | D01/D09/D12; PR-16 |
| TC-MR-B06 | OWNER APPROVED | Detect duplicates, invalid/ambiguous messages and conflicts across external/internal sources; no silent unrelated-parent merging or incompatible protection. Conflict-resolution policy remains open | PR-15/16; SRC-M §8; SRC-R |

## C. Parsing, internal signals and strategy

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-C01 | OWNER APPROVED | Independent external-signal and internal-signal engines feed common signal management and mandatory risk/capital admission; neither may bypass authorization | PR-05/15; SRC-R |
| TC-MR-C02 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Indicator Engine: indicator-generated signals, configurable parameters and combinations. Strategy Engine: multiple versioned configurable strategies with data/configuration provenance; no selected algorithm | PR-05; SRC-R |
| TC-MR-C03 | OWNER APPROVED | Backtesting, historical evaluation and performance analytics; explicit simulated data/time/liquidity/cost assumptions, no look-ahead or live authority. Models/windows remain reviewed future design | PR-05/14; SRC-D |
| TC-MR-C04 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Deterministic extensible parser extracts symbol/venue, side, type, entry/range, SL/TP, risk, leverage, margin and instructions across formats. Flag unknown/ambiguous values; optional future AI must pass deterministic validation and has no credentials/order authority | SRC-M §8 |
| TC-MR-C05 | OWNER APPROVED | Parser remains independent of outgoing MessageBuilder and delivery; no channel/parser/indicator/strategy output directly authorizes a financial operation | SRC-M §5/8; PR-15; SRC-R |

## D. Direction and position mode

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-D01 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | User-selectable LONG/LONG_ONLY, SHORT/SHORT_ONLY or BOTH for new exposure. Valid reducing/protective exits remain eligible; no numeric directional cap selected | PR-16; SRC-R |
| TC-MR-D02 | OWNER APPROVED | Follow Signal remains the approved margin-mode policy; missing mode Isolated; unsupported mode rejects and notifies. Leverage follows approved independent user/channel policy, with no new precedence inferred | D07; SRC-D |
| TC-MR-D03 | OWNER APPROVED | ONE-WAY V1 initial mode; simultaneous opposite directions on different instruments permitted. Same-instrument opposite legs require future Hedge; conflicting ONE-WAY growth rejects/defers until attribution review, no reversal or silent merge | D08; PR-16 |
| TC-MR-D04 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Future Hedge support has explicit mode and leg identity, venue capability and distinct gross risk/economics; no Hedge activation or active mode switch is authorized | D08; SRC-R |

## E. Position, signal and trade quotas

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-E01 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Maximum simultaneous open positions; directional exposure, aggregate monetary risk, instrument/account/venue caps; no numerical defaults | SRC-M §10; PR-16 |
| TC-MR-E02 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Maximum new trades per day and daily opened-trade limit remain separately named requirements until their event definitions/overlap are approved; do not silently collapse them | SRC-R |
| TC-MR-E03 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Maximum accepted signals per day, independently of messages received or orders submitted | SRC-R |
| TC-MR-E04 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Daily closed-trade limit. Its event/count semantics need approval; exhausting it must never block an authorized risk-reducing close/protection | SRC-R; D05/D11 |
| TC-MR-E05 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Independent channel and strategy limits; independent market limits where configured, alongside applicable user/account/venue/instrument limits. Scope precedence not invented | PR-16; SRC-R |
| TC-MR-E06 | OWNER APPROVED | Separate counters: received signals, accepted signals, submitted orders, filled entries, current open positions, partial closes, fully closed trades. Retries/duplicate delivery do not multiply logical events; definition of a trade across stages/parents remains open | SRC-R; PR-16 |
| TC-MR-E07 | OWNER APPROVED | Conservative admission includes pending orders and UNKNOWN commitments in applicable position/quota, risk/margin/collateral and capacity checks. Committed counts and reserved admission commitments stay distinguishable; no guessed UNKNOWN terminal state | PR-16; SRC-R |
| TC-MR-E08 | OWNER APPROVED | Concurrent users/strategies/channels cannot over-admit or consume another user's budget. Individual and aggregate checks must participate coherently; unrelated parents and protection remain distinct | PR-16; D09; SRC-R |

## F. Periodic financial gates

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-F01 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Daily profit gate | PR-06; D10; SRC-R |
| TC-MR-F02 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Daily loss gate and configurable maximum daily loss | SRC-M §10; PR-06; D10; SRC-R |
| TC-MR-F03 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Weekly profit gate | PR-06; D10; SRC-R |
| TC-MR-F04 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Weekly loss gate and configurable maximum weekly loss | PR-06; D10; SRC-R |
| TC-MR-F05 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Monthly loss gate and configurable maximum monthly loss | SRC-W; PR-06; D10; SRC-R |
| TC-MR-F06 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Yearly loss gate and configurable maximum yearly loss | SRC-W; PR-06; D10; SRC-R |
| TC-MR-F07 | OWNER APPROVED | A triggered applicable gate blocks new financial growth, requests unfilled-entry cancellation and retains effective protection; UNKNOWN stays committed until verified. Optional closing needs explicit authority; no automatic liquidation | D10; SRC-D/R |
| TC-MR-F08 | OPEN OWNER DECISION | Accounting basis (net/gross/drawdown), realized/unrealized and residual treatment, fees/funding/swap, amount/percent base, currency/FX, scope, timezone/week start/calendar and UTC boundaries, equality, late facts, latching/reset/resume and policy transitions | D10/O09; SRC-2 |
| TC-MR-F09 | PROPOSED DESIGN — NOT APPROVED | Net realized economic PnL including applicable fees/funding/swap is the proposed primary technical contract; marked-equity alternatives remain. No monthly/yearly profit gate is added by analogy | D10; SRC-D |

## G. Stop and Play

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-G01 | OWNER APPROVED | Stop prevents new financial growth and requests cancellation of confirmed unfilled remainder; confirmed cancellation and verified non-use precede any authorized release | D02/D11; SRC-R |
| TC-MR-G02 | OWNER APPROVED | Preserve filled exposure, fees/history and valid protection; never block authorized risk-reducing exits. Pending and UNKNOWN obligations survive Stop, expiry, retry, restart and Play | D02/D03/D11; SRC-R |
| TC-MR-G03 | OWNER APPROVED | Play clears only authorized stop causes and freshly checks every remaining gate; no loss-budget reset, duplicate queued order, stale intent replay or release by resumption | D11; SRC-R |
| TC-MR-G04 | OPEN OWNER DECISION | Global/account/user scope and permission hierarchy, cause precedence, queue/in-flight handling, audit/confirmation, authorized closing and resumption rules | D11/O09; S01/O10 |

## H. Risk, margin and capital

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-H01 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Fixed USDT, percentage and custom per-trade risk; independent custom/max leverage, margin mode, max exposure/open risk/position notional and minimum available margin. Leverage changes margin, not the monetary-risk budget by itself | SRC-M §9–10; SRC-C |
| TC-MR-H02 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Preserve $100 wallet, 2% risk ($2 budget) and 3:1 reward-to-risk examples; sizing uses explicit stop distance plus applicable costs and metadata. Examples are not defaults or guaranteed returns | SRC-A/R; SRC-C |
| TC-MR-H03 | OWNER APPROVED | User-configured arbitrary positive minimum Reward:Risk, including 2:3; inclusive equality. Minimum 3:1: 4:1/equal 3:1 pass the ratio filter, 2:1 rejects; no below-minimum manual override. Ratio pass grants no execution authority; valid exits unaffected | PR-11 latest clarification; SRC-D |
| TC-MR-H04 | OWNER APPROVED | Automatically resolve Entry/SL/TP/stages from authorized signal facts; configured approved fallback only for corresponding missing valid entry/SL/TP value. Preserve valid supplied values, classify invalid/ambiguous distinctly, revalidate revisions; no mandatory manual price form for automatic filtering | PR-01/11; SRC-D/R |
| TC-MR-H05 | OPEN OWNER DECISION | Entry fallback source, percentage anchors/values, missing/invalid behavior, scope precedence; multi-TP/stage ratio basis, modeled exits/horizon and exact cost coverage. Weighted net reward/total modeled risk is proposed, not selected; target+tolerance/range are optional unapproved alternatives | PR-01/11; SRC-D |
| TC-MR-H06 | OWNER APPROVED | Independent Risk Engine and dedicated risk preview API before execution; preview success never grants execution authority. Cost-aware exact sizing uses stop distance, contract multiplier, fee/slippage once, effective adverse tick/step, min quantity/notional, available balance and margin. Never silently increase risk or clamp actual observations | SRC-M §10; PR-04/11; D04 |
| TC-MR-H07 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Cross Margin safety gate with configurable N; independent Isolated Margin protection and owned collateral groups; no double pledge or draining isolated collateral without authority | PR-02; D07; O09-CM; SRC-R |
| TC-MR-H08 | OPEN OWNER DECISION | N value/unit/basis, trusted inputs/freshness, aggregation, equality, scope and reopening; Cross collateral/valuation/maintenance/liquidation/offset/deficit and settlement model. “Reaches N” does not choose > or >= | O09-CM; SRC-2 |
| TC-MR-H09 | OWNER APPROVED | S3 exact resource allocation, no double reservation. USD 1,000 initial / 400 filled / 600 remaining is a fixture, not a release formula. Retain filled/UNKNOWN/protective/shared obligations until conclusive owned final non-use; any future authorized release is exact per original domain, once | S3; D02/D03; SRC-2/R |
| TC-MR-H10 | OWNER APPROVED | Valid supported reducing loss/exit fees may create explicit DeficitLiability; deficit blocks growth until explicit audited administrator settlement. Positive PnL cannot silently repay it; never manufacture funds | SRC-F; SRC-C/D |
| TC-MR-H11 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Independent USER_SETTINGS / CHANNEL_SETTINGS selection for risk and leverage, each originally default USER_SETTINGS; source-specific AUTOMATIC / MANUAL_CONFIRMATION, originally AUTOMATIC. Missing channel value can use configured user fallback or reject; over-user-limit value REJECT or explicitly configured CAP_TO_USER_MAXIMUM, default REJECT. Never silently adjust; retain original channel/user values, selected policies, final risk/leverage and reasons, with user/system hard limits always binding | SRC-M §9 |

## I. Staged entries

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-I01 | OWNER APPROVED | One parent monetary-risk budget covers filled/pending/UNKNOWN stages and lifetime grants; no automatic multiplication or recycling after cancellation/release/realized gain/revision/Play | D09; PR-02/16 |
| TC-MR-I02 | OWNER APPROVED | Increasing monetary-risk default: two stages exactly 30/70; three stages exactly 20/30/50. Stages follow signal subject to user configuration; preserve single/two/three/N capability and increasing/decreasing/equal/custom choices | SRC-D; PR-02 |
| TC-MR-I03 | OPEN OWNER DECISION | Trigger/order/gap behavior, custom/N-stage curves, reallocation authority, exact rounding/remainders, actual fill/stop-risk attribution, gains/loss treatment and protection replacement. No new presets or automatic recycling | D09/O09 |

## J. TP, breakeven, trailing and manual reductions

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-J01 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Configurable number of TP levels and close percentage per level, partial close at each target; count/percentages, remainder/minimum-exit and total allocation policy UNRESOLVED | SRC-M §12; SRC-R |
| TC-MR-J02 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Optional configurable move SL to entry after selected target/condition; trigger, entry anchor (planned/actual average), costs, tick and replacement policy UNRESOLVED | SRC-D/R |
| TC-MR-J03 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Optional trailing stop; algorithm, activation/distance/step, trigger source, freshness, gap/restart/failure and venue semantics UNRESOLVED | SRC-D/R |
| TC-MR-J04 | OWNER CONFIRMED — CONFIGURATION VALUES PENDING | Optional momentum-aware TP avoids premature unexecuted partial exits during strong continuation; algorithm/thresholds/data/fallback UNRESOLVED. Cannot rewrite fills or remove valid protection | PR-03; SRC-D |
| TC-MR-J05 | OWNER APPROVED | Exact actual filled quantity and residual exposure; idempotent TP decisions/fills, no over-close/reversal, fill/fee-once; retain protective resources and coverage until verified completion. Cancel request or optimistic replacement is insufficient | D02/D03; SRC-2/R |
| TC-MR-J06 | OWNER APPROVED | Authorized owned manual full/partial close, stable identity, actual state, concurrent SL/TP coordination and reconciliation. Close-all grammar and residual handling require reviewed semantics; manual path cannot bypass mandatory controls | PR-09/15; SRC-D |

## K. Accounts and exchange observations

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-K01 | OWNER APPROVED | Exchange-independent read-only account snapshot/provider/validator/reconciliation foundation, preserve existing IExchangeAdapter; coherent owned venue/account identity, exchange and receipt times, completeness/sequence | SRC-A |
| TC-MR-K02 | OWNER APPROVED | Observe wallet balance, equity, available balance, used/maintenance margin, unrealized PnL, positions, open orders and actual fill facts. Missing values explicit, never zero; no inferred equity-minus-margin availability equation | SRC-A; SRC-M §11–12; SRC-R |
| TC-MR-K03 | OWNER APPROVED | Validate identity, completeness/pagination/coherence, freshness/chronology, duplicates/contradictions and sequence; API timeout/auth/rate/disconnection/partial responses fail conservatively | SRC-A |
| TC-MR-K04 | OWNER APPROVED | Reconcile coherent disjoint internal commitments without double reservation; retain fills, pending/UNKNOWN and protection. Snapshot/missing response/row cannot grant financial authority or release resources | SRC-A; S3 |
| TC-MR-K05 | OPEN OWNER DECISION | First venue, official mappings, supported product/collateral modes, production freshness/limits/reset and available-balance exclusion semantics, authenticated provenance, credential/transport/persistence activation | SRC-A; O09/O10 |

## L. Execution, expiry and confirmation

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-L01 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Automatic and manual-confirmation modes, independently selectable per source; Market and Limit entries; original automatic approval default is not current permission to execute | SRC-M §9/12 |
| TC-MR-L02 | OWNER APPROVED | D01: configurable minutes, 30-minute default from validated signal receipt, no automatic extension. Edits/retry/manual review/Play do not renew it. Equality, trusted time/races and mandatory-deadline precedence remain open | D01; SRC-D |
| TC-MR-L03 | OWNER APPROVED | D02: cancel confirmed unfilled remainder only, preserve actual partial/late fills, fees, history and protection. Cancellation request/ACK/expiry does not prove final non-use; UNKNOWN retained. Fee-buffer/residual attribution and proof remain open | D02; SRC-D/2 |
| TC-MR-L04 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Order/position state machines, partial fills, cancellation, position updates, closes, verified protective stops, venue disconnection/emergency policy and actual reconciliation | SRC-M §12; D05 |
| TC-MR-L05 | OWNER APPROVED | Idempotency, duplicate prevention, original receipt-first replay, PostgreSQL Outbox/Inbox and reliable background processing. Never blindly retry UNKNOWN submit/cancel or fabricate exactly-once network delivery; resolve original authority first | SRC-M §12; D06/D12 |
| TC-MR-L06 | OPEN OWNER DECISION | Detailed bounded retries/exhaustion, emergency triggers/certification, durable writer/restore/acknowledgement/witness/custodian/RPO/RTO and stale-writer isolation policies; historical numbers unapproved | D03–D06/D12; O06–O10; S01–S04 |

## M. Security, ownership and mode gates

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-M01 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Identity/JWT, secure hashed rotating refresh sessions, RBAC plus current ownership/action authorization, rate limiting, audit, secure configuration, secret redaction and cross-user denial | SRC-M §13; SRC-2 |
| TC-MR-M02 | OWNER APPROVED | Encrypted backend-only exchange credentials, no frontend/log exposure, no withdrawal permission, secure key custody; .NET User Secrets locally; no guessed/hardcoded/committed secrets | SRC-M §13; AGENTS; SRC-R |
| TC-MR-M03 | OWNER APPROVED | Paper-first/default; live execution disabled until separately authorized, verified official capabilities and controlled integration evidence. No real execution, credentials, DB/migrations, installations, source/test changes or build/test runs in this mission | SRC-M §12/18; SRC-R |
| TC-MR-M04 | OWNER APPROVED | Independent user/channel policies and strict owned queries/application logic/relationships. Parser/channel/ranking cannot authorize finance; internal/manual/external requests pass applicable common mandatory gates | SRC-M §6/9; PR-15/16 |
| TC-MR-M05 | OPEN OWNER DECISION | Trusted Application Service versus independently verifiable user/service permissions, revocation linearization/machine grants, encryption custody and audit/recovery independence; shared login/RLS assertions do not prove a human principal | O10; S01–S04; SRC-2 |

## N. User interface and localization

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-N01 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Persian fa-IR / English en-US, RTL/LTR, persistent language choice, localized dates/numbers/currency/percent/errors/notifications/Telegram, no hardcoded user text, CSS logical properties; English code identifiers | SRC-M §4/16 |
| TC-MR-N02 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Professional responsive fintech dashboard, dark/light themes, consistent reusable design, real-time SignalR. Login/register, accounts, sources/settings, risk, positions, orders, history, analytics, notifications, user/admin pages | SRC-M §16 |
| TC-MR-N03 | OWNER APPROVED | Independent market/channel/strategy/risk/leverage/TP/SL/limit settings with clear stop causes and period consumption. Display received/accepted/submitted/filled/open/partial/full counters distinctly, without implying authorization | SRC-R; SRC-M §9 |
| TC-MR-N04 | OWNER APPROVED | Sensitive operations and trading calculations stay backend-only. Financial API values are decimal strings; no JavaScript float trading calculations or client-side exchange operation | SRC-M §16 |

## O. Preserved discovery, licensing and analytics scope beyond A–N

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-O01 | OWNER APPROVED | TradeCore Discover covers Persian/Iranian and international Telegram, crypto/Forex providers, analysts, strategies, authorized indicators and legitimate services; language/region/market/type/performance/risk/style/subscription-cost/evidence filters, favorites/profiles/comparison/user subscriptions | PR-12 |
| TC-MR-O02 | OWNER APPROVED | Preserve research candidates: TradingView Ideas/Editors' Picks, MQL5/MetaTrader, cTrader Copy, Darwinex, Myfxbook, TGStat, Telemetrio, authorized Telegram/licensed providers/official APIs/webhooks. Candidate names approve no integration or current API/licensing availability | PR-13 |
| TC-MR-O03 | OWNER APPROVED | Action-specific source eligibility separates discovery/display/performance access/collection/processing/ingestion/redistribution/automated execution. Registry records identity, markets/content, provenance, method, license/rights, region, reliability/status. Respect owner-supplied TradingView/Telegram restrictions; no restricted scraping/private access bypass/undocumented endpoints. Unsupported/unlicensed actions disabled | PR-13/15 |
| TC-MR-O04 | OWNER APPROVED | Independent analytics/ranking includes net returns/costs, win rate, profit factor, realized R:R, drawdown, expectancy, frequency/sample/duration, consistency/exposure/leverage/streaks, publication/edit/deletion provenance, delay/completeness/reproducibility/confidence | PR-14 |
| TC-MR-O05 | OWNER APPROVED | Separate provider-reported, independently verified actual, TradeCore paper, backtest and insufficient-evidence performance. Prevent selection/survivorship/look-ahead bias, duplicates/retrospective edits and misleading comparisons; no invented trades/executability or popularity-based superiority | PR-14 |
| TC-MR-O06 | OPEN OWNER DECISION | Current source rights/evidence/revocation governance; Discover semantics, analytics metric/cohort/weight/sample/window/risk adjustment, scoring and subscription policies. No research or algorithm executed/selected here; historical performance guarantees no future return | PR-12–PR-15; SRC-D |

## P. Original engineering and messaging requirements retained

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-P01 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Modular monolith, clean dependency direction/SOLID, separate well-defined ports, no V1 microservices or unnecessary infrastructure. C#/.NET 10/ASP.NET Core 10, EF Core 10/Npgsql/PostgreSQL 18, Identity/JWT, SignalR, FluentValidation, Serilog | SRC-M §1–3 |
| TC-MR-P02 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Next.js App Router/React/TypeScript, Tailwind/shadcn, next-intl, TanStack Query server state, Zustand local UI only, React Hook Form/Zod/Lightweight Charts. Pin SDK 10.0.404 with no silent .NET 11 rollforward; verify compatibility only in future authorized scope | SRC-M §1–2/16 |
| TC-MR-P03 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Independent Messaging interfaces/templates/localization/render/dispatch; MessageBuilder has no Telegram types/dependency. Telegram adapter owns escaping/splitting/keyboards; in-app/Telegram and future email, preferences/delivery/retry. Never format notifications in controllers/trading services | SRC-M §5 |
| TC-MR-P04 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Preserve localized reusable SignalReceived, TradeOpened, TradePartiallyFilled, StopLossUpdated, TakeProfitReached, PositionClosed, DailyLossLimitReached, ExchangeDisconnected, ExecutionFailed, TradeRejected, ManualConfirmationRequired templates | SRC-M §5 |
| TC-MR-P05 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | UUID entities, UTC timestamps, owned FKs/unique/idempotency/indexes/concurrency, JSONB appropriate payloads; original Users/Roles/Preferences/Accounts/Risk/Sources/Subscriptions/Messages/Signals/Policies/Executions/Orders/Fills/Positions/Snapshots/Notifications/Templates/Audits/Inbox/Outbox scope preserved. Migrations need separate approval | SRC-M §14 |
| TC-MR-P06 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | /api/v1 module APIs for auth/users/preferences/accounts/risk/sources/signals/policies/orders/positions/notifications/reports/admin; DTOs, FluentValidation, consistent errors, OpenAPI, pagination/filtering, async/CancellationToken; no public domain entities | SRC-M §15 |
| TC-MR-P07 | HISTORICAL REQUIREMENT — IMPLEMENTATION PENDING | Unit/integration/API/risk/localization/messaging/ownership/lifecycle/idempotency verification, build/lint/types where applicable, actual evidence only. Keep recoverable status/roadmap/decisions/handoff and phases 0–10 in dependency order; this mission explicitly runs no builds/tests | SRC-M §17–19; SRC-W/R |
| TC-MR-P08 | OWNER APPROVED | .NET BackgroundService/PostgreSQL jobs and Outbox/Inbox; no Docker/Redis/RabbitMQ or installation without owner authority, no destructive DB operations, disk repair/cleanup/deletion or Git stage/commit in this mission. Sequential shared working tree; preserve incoming work, no self-acceptance | SRC-M; SRC-W/R; AGENTS |

## Q. Financial and durable architecture contracts retained

| Requirement ID | Classification | Requirement / boundary | Trace |
|---|---|---|---|
| TC-MR-Q01 | OWNER APPROVED | Decimal settings/preview with explicit DB precision, never float/double. Preserve later accepted isolated BigInteger exact units/rationals and integral NUMERIC contracts; original decimal wording is not permission to downcast exact economics or impose a universal ten-place limit | AGENTS; SRC-M; SRC-F; SRC-2 DB |
| TC-MR-Q02 | OWNER APPROVED | Preserve 46-column legacy partition: 19 D + 10 E28 + 13 B + 2 R + 2 frozen L, original provenance and exact cost/quantity. Never reconstruct exact fills from rounded averages or overwrite legacy history | SRC-2 DB; SRC-C |
| TC-MR-Q03 | OWNER APPROVED | Exact signed floor, weighted/cumulative economics, actual fills, fee once, nonspendable rational residual and joint cash/residual seals; original exact-reduce-fill-v1 and PDR-S1/PDR-W1 grammars/profile history retained. No universal Forex scale-112 assumption | SRC-F; SRC-2 |
| TC-MR-Q04 | OWNER APPROVED | Four separate resource dimensions Margin/Risk/Logical/ProtectedClose, nonnegative G=Remaining+Consumed+Released per original domain, no mixing currencies/units/shared backing. Caller alone owns atomic commit; failed preparation/replacement preserves original obligations | SRC-F; D03/D09 |
| TC-MR-Q05 | OWNER APPROVED | Original committed identity/full payload/receipt, source-use uniqueness, immutable history, expected versions/heads and stale-writer fencing. No hash-only commitment, missing-receipt abort inference, or flatness from lease expiry/missing row | D06/D12; SRC-F |
| TC-MR-Q06 | PROPOSED DESIGN — NOT APPROVED | Candidate 32+10 tables, SERIALIZABLE/authority-first locks/CAS, controlled routines, composite ownership and security/restore realization. These are review designs, not deployed/approved mechanisms | O10; SRC-2 |
| TC-MR-Q07 | OPEN OWNER DECISION | O06 contradictions, O07/D06 durable attempts and exhaustion, O08/D12 independent freshness/Custodian/former-writer isolation, O09 economics and O10 schema/security/codec/privileges; S01–S04 security decisions remain open | SRC-2 register |
| TC-MR-Q08 | OWNER APPROVED | Protected-dependency accepted scope remains offline TEST-ONLY retention-only: Retain/Hold/Reject/Original Replay, zero protected consumption/release, no generated ConfirmedFlat/Grow/ReplaceEpoch. Inclusive 32 nodes / 64 edges / 128 records / 65,536 evidence bytes / 256 identifier bytes / 100,000 work units are test-only, not production defaults | O01–O05; SRC-F; SRC-2 |
| TC-MR-Q09 | OPEN OWNER DECISION | Historical allocation cause 99,528 > 16,384 bytes remains UNRESOLVED; later passes do not certify deterministic physical capacity. Runtime privilege, deferred browser, independent backup, production capacity/durability and financial PostgreSQL evidence retain their recorded limits | SRC-C/2 |

## Twelve bounded responsibilities

All rows below are **OWNER APPROVED** requirements from SRC-R for separation of responsibility; their proposed realization is not implementation approval. Their deployment may remain a modular monolith.

| Requirement ID | Classification | Responsibility and allowed output | Related inventory |
|---|---|---|---|
| TC-MR-AR01 | OWNER APPROVED | Signal ingestion: authorized bounded source observations, identities and revisions | B03–B05 |
| TC-MR-AR02 | OWNER APPROVED | Parsing/normalization: deterministic facts with missing/invalid provenance, no money authority | C04–C05 |
| TC-MR-AR03 | OWNER APPROVED | Channel management: subscriptions, source restrictions and per-user policies | B01–B02 |
| TC-MR-AR04 | OWNER APPROVED | Market data: trusted instrument/price/cost/conversion revisions and freshness | A02/A04 |
| TC-MR-AR05 | OWNER APPROVED | Indicator calculation: versioned indicator results from trusted data | C02 |
| TC-MR-AR06 | OWNER APPROVED | Strategy evaluation: versioned proposed intents/backtest decisions | C02–C03 |
| TC-MR-AR07 | OWNER APPROVED | Unified signal management: owned revision/duplicate/conflict/deadline coordination | B05–B06 |
| TC-MR-AR08 | OWNER APPROVED | Risk/capital admission: common mandatory individual/aggregate gates for every origin | E–I/M04 |
| TC-MR-AR09 | OWNER APPROVED | Position/order lifecycle: actual fills, pending/UNKNOWN, reduction/protection and state | J/L |
| TC-MR-AR10 | OWNER APPROVED | Exchange integration: verified capabilities and normalized observations, no policy invention | A03/K |
| TC-MR-AR11 | OWNER APPROVED | Financial ledger/reconciliation: immutable exact postings, obligations, receipts and conservation | H09–H10/Q |
| TC-MR-AR12 | OWNER APPROVED | User configuration/analytics: owned versioned settings and honestly classified performance | N/O |

## Evidence classification, separate from product approval

These statuses reproduce incoming documentation claims with their exact scope; this documentation mission ran no implementation checks and grants no new acceptance.

| Evidence ID / mapped requirements | Classification | Recorded scope and limitation |
|---|---|---|
| TC-MR-EV01 / K01–K04 | IMPLEMENTED | SRC-A records immutable account observations, narrow coherent provider port, pure validation/reconciliation and deterministic test mock. No runtime registration, transport, selected venue, credentials, postings or release. Actual trade-fill ingestion and full operational account integration are not established |
| TC-MR-EV02 / K01–K04, H02/H09 | VALIDATED | SRC-A records author-run Debug/Release builds and 87 focused cases within 1,825 unit cases per configuration, zero failed/skipped. Integration built, not run; AF01–AF18 retain their original scope. Not rerun or independently accepted here |
| TC-MR-EV03 / Q04/Q08 | INDEPENDENTLY ACCEPTED | SRC-F records exact Stage 3B.1 O01–O05 retention-only/R1 slice, 73 focused / 1,738 complete / 124 O05 checks per configuration in retained evidence. Broader 3B.0/3B.1, durable finance, production capacity and allocation cause remain open |
| TC-MR-EV04 / N01, P03–P04, H06 | IMPLEMENTED | SRC-C records earlier Identity/localization, corrected Phase 3 risk and Phase 4 independent messaging milestones. This row preserves the checkpoint; it does not certify every UI, parser or live-delivery requirement. Deferred browser verification stays deferred |

## ID mapping and unresolved settings

| Prior requirement / decision | Canonical mapping (TC-MR- prefix implied) |
|---|---|
| PR-01 | B03–B05, H04–H05, J05 |
| PR-02 | H07–H09, I01–I03 |
| PR-03 | J01–J05 |
| PR-04 | A02/A04, H06 |
| PR-05 | C01–C03, AR04–AR06 |
| PR-06 | F01–F09, G |
| PR-07 | A01–A02 |
| PR-08 | A03, D02, M02/M04, K05 |
| PR-09 | J06, L03–L05 |
| PR-10 | Entire inventory and retained source contracts |
| PR-11 latest clarification | H03–H06; older target/range/manual-bypass text superseded only in its stated scope |
| PR-12 | O01/O06 |
| PR-13 | B02–B04, O02–O03/O06 |
| PR-14 | C03, O04–O06 |
| PR-15 | C01/C05, M04, AR07–AR11 |
| PR-16 | B01/B06, D01/D03, E01–E08, I01, M04 |
| D01–D02 | L02–L03, B05, G01–G02, H09 |
| D03–D06 | H06/H09–H10, L05–L06, Q04/Q07–Q09 |
| D07–D09 | D01–D04, H07–H08, I01–I03 |
| D10–D12 | F/G, L05–L06, Q05–Q07 |
| O01–O05 / O06–O10 / S01–S04 | Q08 / Q07 / M05,Q07 respectively; S3 exact allocation is H09, distinct from S03 |
| Original master §1–3 / §4–5 / §6–9 / §10–12 / §13–17 / §18–20 | P01–P02/P08 / N01,P03–P04 / B–D,M04,L01 / A,H,J–L / M,N,P05–P07 / P07–P08 and preserved roadmap; historical first-execution instructions are not current authorization |

Configuration still needing approval is recorded in [the open register's MR supplement](PHASE5_STAGE3B2_OPEN_DECISIONS_REGISTER.md): quota definitions/values/scopes/calendar, all financial-period policies, source-list precedence/conflict resolution, direction precedence, fallback provenance, multi-target ratio basis, Cross N, TP count/percentages, breakeven/trailing/momentum, stage triggers/reallocation, runtime permissions and recovery. No unspecified numeric default is introduced.

## Current checkpoint and next bounded recommendation

This inventory documents the full intended product, not the current executable feature set. Stage 3B.2 designs remain pending owner approval, account foundation pending independent review, broader Phase 5 incomplete. Preserve original work/evidence and all historical statements with their dates/scopes. No code, tests, SQL, configuration, migration, credentials, financial execution, installations, staging or commits are authorized by reconciliation.

Next recommended task is a separately authorized eligible independent review of the existing read-only account foundation, followed by scoped owner dispositions and design review. Only afterward consider a bounded offline implementation slice with exact IDs and preceding dependencies satisfied; do not select an exchange, enable Cross/Hedge/TP execution, or skip to later phases. **STOP after documentation synchronization.**
