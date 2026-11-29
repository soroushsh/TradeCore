# MEE_PROJECT_HANDOVER — TradeCore Context Recovery, Technical Audit and Handover

**Date:** 2026-11-29, Asia/Dubai. **Active repository:** E:\Development\TradeCore. **Role:** Developer 1, discovery/recovery reviewer. This is a static audit and historical reconstruction, not implementation or independent acceptance of the financial provider.

Evidence labels used throughout:

- **VERIFIED FACT (VF):** observed current source, local Git object or read-only OS metadata. Source existence does not prove runtime correctness.
- **HISTORICAL USER REQUIREMENT (HUR):** explicit instruction in the supplied conversation or recovered TradeCore master attachment.
- **DOCUMENTED DECISION (DD):** a recorded design choice, historical execution result or review verdict, not rerun here.
- **INFERRED INFORMATION (INF):** qualified interpretation.
- **UNVERIFIED INFORMATION (UV):** requires additional evidence or execution.
- **UNKNOWN INFORMATION (UNK):** evidence unavailable; never filled with an assumption.

References use repository-relative paths and inspected line numbers or named sections. Historical reports prove what was recorded, not fresh execution by this audit. Only this report may be created; source, tests, configuration and existing documentation remain protected.

## 1. Executive Summary

**VF:** this repository implements **TradeCore**, a C#/.NET 10/Next.js modular monolith, not an implemented MEE/FastAPI/Telethon system. The recovered original TradeCore master explicitly selects .NET and prohibits Docker, Redis and RabbitMQ at this stage. The new request's MEE/FastAPI seven-phase roadmap conflicts with the evidenced TradeCore Phase 0–10 roadmap. That is an unresolved specification/product-identity discrepancy, not permission to replatform.

**Current phase:** Phase 5, Exchange Abstractions and Paper Trading, **PARTIALLY COMPLETE / BLOCKED**. Isolated exact arithmetic, capacity contracts, a limited exact reduce-only settlement planner, provider mappings, matcher and action validation exist. Complete Stage 3A.2.1 independent provider acceptance remains pending. Stage 3B is a documentation-only proposal. Production durable reservations, exact financial posting, transactional paper store and execution integration are absent. There are no implemented LBank/Ourbit adapters or Telegram bot.

Latest reports record **226 unique passing read-only PostgreSQL cases** and **1,228 passing unit cases per Debug/Release configuration**. These are retained results, not freshly executed here; SELECT transport/materialization does not prove committed financial persistence, rollback or durability. Five installed-ledger checks remain unavailable. No completion percentage is defensible without an accepted weighted scope.

**Critical blockers:** historical unsafe API runtime credentials; incomplete atomic financial persistence/durable recovery; provider acceptance; exact schema mismatch; permission/bootstrap approvals; protected-close/resource policies; deferred browser authentication; active HDD reliability and independent backup assurance. **Live trading is not ready and must remain disabled.**

Evidence: `docs/PROJECT_STATUS.md:3,128,474–501`; `docs/DEVELOPER_HANDOFF.md:3`; `ExactFinancialDbContext.cs:9–30`; `PaperTransaction.cs:35–45`; `docs/PHASE5_STAGE3B_ARCHITECTURE_DRAFT.md:3`.

## 2. Product Vision

**HUR:** professional commercial multi-user automated cryptocurrency futures platform, initially linear USDT contracts. Users independently own exchange accounts, sources/subscriptions, risk profiles/policies, orders, positions and performance reports. Risk and leverage can independently use user or channel settings. Paper is the intended default execution mode; live orders require later explicit approval and verified APIs.

Target flow: trusted signals → deterministic parser with ambiguity rejection → owned subscriptions/policies → risk/manual-or-automatic approval → idempotent execution → verified fills/protections → auditable accounting/reconciliation → localized web/Telegram interaction. MessageBuilder is independent of incoming SignalParser and Telegram transport. Intended paper-default behavior does not imply a usable paper adapter is currently enabled.

## 3. Original Product Requirements

### Recovered original TradeCore specification

The accessible attachment `b4fe0baf-2c33-44cf-b5be-1b29e281b8a4/Pasted text.txt`, titled **TradeCore — Master Development Specification**, was inspected. Its sections 1–20 specify:

1. .NET10/ASP.NET Core/Identity/JWT/EF Core/PostgreSQL18; planned SignalR, FluentValidation, Serilog.
2. Next.js App Router, TypeScript, Tailwind, next-intl; planned shadcn/ui, TanStack Query, Zustand for UI state only, React Hook Form, Zod, Lightweight Charts.
3. Modular monolith, clean dependencies, BackgroundService and PostgreSQL outbox/inbox; no V1 microservices or container requirement.
4. Persian/English throughout, RTL/LTR, language/timezone preference, English code identifiers, localized errors/notifications.
5. Independent reusable MessageBuilder/templates/typed formatting/actions/channels; in-app and future Telegram delivery.
6. Authorized Telegram Bot API/MTProto ingestion and authenticated/signature-validated API/webhooks. Never bypass access controls.
7. Separate deterministic parser retaining raw messages and normalized symbols, directions, ranges, stops, targets, risk/leverage/margin. Ambiguity is flagged, not guessed. Optional AI cannot possess credentials or execute trades.
8. Independent USER_SETTINGS/CHANNEL_SETTINGS risk and leverage, AUTOMATIC/MANUAL_CONFIRMATION; missing fallback/reject; excess REJECT default or explicit cap. Persist original/final values/reasons.
9. Fixed/percentage/custom risk, hard user/system limits, fees/slippage/multiplier/tick/step, conservative sizing and margin; preview before execution. Leverage changes margin, not monetary risk budget.
10. Separate LBank/Ourbit adapters using verified official APIs; never invent endpoints.
11. Order/position lifecycle, partial fills, verified protection, reconciliation and emergency handling. Never blindly retry an UNKNOWN external order.
12. Encrypted exchange credentials, no withdrawals/frontend disclosure, secure key management, UUID/UTC/NUMERIC, composite ownership, indexes/CAS/idempotency.
13. Responsive professional fintech UI, light/dark, no authoritative browser financial calculations; financial API values as strings.
14. Strict sequential phases, explicit authorization, recoverable status/handoffs, accurate test reporting; no unapproved installs/destructive operations.

### MEE comparison specification

The newly supplied request describes FastAPI, Redis, RabbitMQ, Docker and Phase0–6 ending User Interfaces then Hardening. **UNK:** contents/date/revisions of `MEE_Technical_Specification_FA.docx`, not found in the inspected repository. No historical rename or replatform decision was established. Confirm authoritative product/spec precedence before changing the implementation. No such change is made here.

## 4. Recovered User Requirements and Preferences

| Requirement | Evidence / outcome |
|---|---|
| Financial correctness over speed; no silent risk increases | HUR, repeated risk/persistence instructions; execution guarantee still incomplete |
| No guessed/printed/committed secrets; User Secrets | HUR; secure loading exists, historical runtime identity unsafe |
| No Docker/Redis/RabbitMQ or unnecessary installs/upgrades | HUR; no such implementation found |
| Preserve corrected RiskCalculator and completed MessageBuilder | HUR; unchanged by this audit |
| Reducing/protective exits can create DeficitLiability; block new exposure; explicit audited settlement | Approved HUR; offline slice models it, durable enforcement absent |
| ONE-WAY V1; one net account/symbol position; no accidental reversal | Approved HUR; pure validators/draft indexes |
| Server deterministic frames, explicit max age, versioned fees/slippage/specs | Approved HUR; trusted production host missing |
| Tiny prices/quantities, independent tick/step, min quantity/notional | HUR; precision primitives/tests, legacy storage blocker |
| Exact aggregates/residuals instead of decimal-only arithmetic | Later staged HUR/DD; isolated BigInteger/Rational, not global model replacement |
| Daily/monthly/yearly loss halts, Cross Margin, two/three-stage unified risk, automatic SL/TP defaults/revisions | HUR; future backlog |
| Global Stop/Play, symbol normalization, exchange-rounded price risk revalidation | HUR/DD; future policies |
| Permission freeze; separate approval for roles/grants/migrations | HUR; still binding |
| Two developers sequentially share one repo; independent review; no self-acceptance | HUR; full provider review outstanding |
| Concise updates, review artifacts, no automatic commits/pushes/later stages | HUR; no implementation authorization from this report |
| Preserve all recovery evidence; no database resets/destructive cleanup | HUR; existing work untouched |
| Return active development to E: despite acknowledged risk | Latest HUR; C: frozen, legacy repository protected |

Original decimal/explicit-precision instructions were intentionally extended by later exact-arithmetic approvals for isolated financial arithmetic. They do not authorize changing protected preview math or deploying a schema. Specific unrecorded UI mockups/colors or user preferences remain UNKNOWN.

## 5. Project History

Foundation, Identity, risk and messaging preceded a prolonged Phase5 financial-safety effort. Attempts to connect matching exposed missing reducing/protective validation and incomplete transaction boundaries. Draft ledger migrations, role separation and dedicated read-only test infrastructure followed. The permission freeze prevented financial schema acceptance. Precision review then demonstrated that numeric(28,10)/CLR decimal could not conserve all aggregate/partial-settlement values.

The user approved isolated exact arithmetic, capacity certificates/remediations, a provider, and exact settlement contracts in separate steps. Independent reviews found integer SQL division rounding, bypassed rational canonical validation, unmetered arrays/codecs, early text decoding, NULL accounting and ownership/lifecycle defects. Native testing later found canonical character(16) metadata wrongly rejected. Corrections and retained tests exist, but final full provider acceptance remains pending.

Recurring HDD bad-block/CRC failures interrupted work. Source/evidence recovered to C:. Original local Git commit2f332a6 was unavailable; e4a52f8 transparently reconstructed verified source over32f2fb4 rather than fabricating original identity. The user later approved development on a new E: destination, preserving legacy/C: checkpoints. See `docs/REPOSITORY_RECOVERY.md`, `docs/REPOSITORY_RECOVERY_INVENTORY.json`, handoff:3–30.

## 6. Development Timeline

| Date / evidence | Checkpoint |
|---|---|
| Nov26 e9c0ebe | Initial TradeCore structure |
| Nov26 0989840 | Message “up1”; finer intent not established from message alone |
| Nov26 999fd15 | Identity/localization; browser acceptance later deferred |
| Nov26 1188bc4 | Risk Engine/Messaging checkpoint |
| Nov26/27 reports | Paper transactions/ledger, roles/harness, precision review |
| Nov27 6038a2a | Financial precision/settlement safeguards |
| Nov27 9fb2c2b | Isolated exact arithmetic checkpoint |
| Nov27 aabd55a | Exact EF/Npgsql provider checkpoint |
| Nov27 32f2fb4 | Bounded text/NULL accounting |
| Nov27 reports | Atomic Begin/lifecycle, retained197 focused cases;26 new concurrency cases/223 combined |
| Nov28 recovery | SSD reconstruction, settlement replay/fixtures and scoped acceptance |
| Nov28 e4a52f8 | Transparent reconstructed checkpoint; accepted offline settlement, not original commit restoration |
| Nov28 reports | Supplemental tests, provider acceptance prep, typmod correction,226 unique native passes |
| Nov28 draft | Stage3B proposed architecture only |
| Nov29 handoff/conversation | Active repo migrated to E:\Development; controlled cleanup deleted nothing |
| Nov29 current audit |8 modified tracked/12 untracked observed before report; no implementation |

Dates are commit/document dates, not a complete recovered conversation chronology.

## 7. Historical Decisions and Their Rationale

Primary record: `docs/DECISIONS.md`; latest specific user approval/addendum outranks stale “current” historical blocks.

- Modular monolith/local PostgreSQL/independent parser and messaging: maintainability without premature distributed infrastructure.
- Identity/JWT/session/ownership/localization; browser verification explicitly DEFERRED, never implicitly passed by elapsed time.
- Risk preview hypothetical; missing mandatory system limits fail closed; execution must revalidate trusted state.
- Entry risk separate from reducing/protective validation; close never reverses/increases exposure.
- One atomic financial transaction includes orders/fills/positions/fees/margin/ledger/projections/idempotency/outbox/reservations. A valid plan or coordinator alone is not execution authority.
- Immutable double-entry history, seals/reconciliation and audited admin funding/settlement; no silent money creation.
- Owner NOLOGIN; migrator/runtime/runner separation. Same-password preference cannot override least privilege or expose DBA secrets.
- Decimal-only aggregates/universal ten-place storage rejected as insufficient. Exact integral components/rationals/residuals and capacity reservations adopted in staged isolated scopes.
- Money quantum10^-112 derives from four admitted scale28 factors, not a universal arbitrary precision theorem. Division may remain rational.
- Profiles immutable/versioned; deterministic canonical hashes establish integrity, not authentication or durable authority.
- Logical modeled resources differ from measured allocation/RSS and physical availability. Failed growth cannot spend existing protected close reservation.
- Dispose is intentionally non-draining: shared authority released once, each context clears its matching ambient; paid work may finish. Caller owns task/reader/context lifetime.
- Exact provider opt-in/read-only; SaveChanges disabled; no inference of production write approval.
- ESLint9 retained temporarily, preserve rules/lock; no force/legacy-peer-deps/unrelated major upgrade. Support/EOL description is historical, not freshly researched here.
- Missing Git identity acknowledged; source recovery is not original history. Ignored evidence needs independent backup in addition to source pushes.

Rejected approaches: permissive missing risk defaults; arbitrary journal line input; independent financial commits; schema-string tests as installed PG evidence; superuser runtime; truncating an already-rounded quotient; approximate fallback; resetting consumed reservations; summing overlapping test runs; self-acceptance from passing happy paths.

## 8. Current Technical Architecture

11 solution projects: eight source, two xUnit suites and one harness.

| Module | Implemented responsibility |
|---|---|
| TradeCore.Api | Minimal API/Identity/JWT, risk/notification routes, hosted notification worker; Program.cs:15–72 |
| TradeCore.Domain | Foundation owned entities, notifications and draft decimal paper ledger |
| TradeCore.Application | Risk/actions/legacy plan guard; isolated exact arithmetic/capacity/settlement |
| TradeCore.Infrastructure | EF/Identity context, precision guard, notifications, draft SQL, isolated provider |
| TradeCore.Messaging | Resource-backed templates/formatting/actions/channel abstractions |
| TradeCore.Exchange.Abstractions | Exchange account/order/position/result interfaces, no adapter |
| TradeCore.Exchange.Paper | Pure matcher, instrument precision, order transitions |
| TradeCore.DbMigrator | Separate-secret read-only preflight only |
| TradeCore.UnitTests | Arithmetic/risk/action/provider/messaging/config/model tests |
| TradeCore.IntegrationTests | SQLite/API and separately guarded read-only PG tests; pending ledger cases |
| TradeCore.CapacityHarness | Isolated-process benchmark/recovery harness |

API→Infrastructure/Paper; Infrastructure→Domain/Application/Messaging; Application→Domain; Paper→Abstractions/Infrastructure. Paper's infrastructure dependency is pragmatic existing coupling, not a wholly independent adapter. Worker is inside API, not separate deployment.

Actual functional paths: browser→Next server action→HTTPS API→Identity/profile/risk/notifications→EF. Risk preview persists a hypothetical decision. Notification producer requires caller transaction; worker leases jobs; in-app channel atomically commits notification and completion. Matcher/exact settlement/capacity are disconnected from execution.

## 9. Architecture Diagrams

Solid paths implemented; dashed paths future/disconnected. No idealized pipeline is represented as working.

```mermaid
flowchart LR
 Browser --> Next[Next.js localized auth shell]
 Next -->|server HTTPS| API[ASP.NET API]
 API --> Identity[Identity and session validation]
 API --> Risk[Hypothetical preview]
 API --> Notify[In-app outbox and worker]
 Identity --> EF[Main EF context]
 Risk --> EF
 Notify --> EF
 EF --> PG[(Configured PostgreSQL)]
 Matcher[Pure matcher] -.-> Store[MISSING financial store]
 Exact[Isolated exact arithmetic/provider/settlement] -.-> Store
 Store -.-> PG
```

```mermaid
flowchart LR
 Source[MISSING Telegram/webhook] -.-> Raw[Raw-message entity]
 Raw -.-> Parser[MISSING parser]
 Parser -.-> Signal[Signal entity]
 Signal -.-> Subs[Subscription entity]
 Subs -.-> Risk[Preview primitive]
 Risk -.-> Intent[MISSING trusted execution]
 Intent -.-> Adapter[MISSING enabled adapter]
 Adapter -.-> Orders[Draft orders/positions]
 Orders -.-> Recon[Draft reconciliation]
 Recon -.-> Notify[Implemented messaging subsystem]
```

```mermaid
stateDiagram-v2
 [*] --> Pending
 Pending --> New
 Pending --> Rejected
 New --> PartiallyFilled
 New --> Filled
 New --> Cancelled
 New --> Expired
 PartiallyFilled --> PartiallyFilled
 PartiallyFilled --> Filled
 PartiallyFilled --> Cancelled
 PartiallyFilled --> Expired
```

Order rules: `PaperOrderStateMachine.cs:7–11`, no persistent driver. PositionActionValidator computes Open→remaining Open/Closed and protective shrink/cancel intentions.

```mermaid
flowchart TB
 API --> Registration[Messaging registration]
 Registration --> Builder[IMessageBuilder singleton]
 Builder --> Renderer[Template renderer]
 Builder --> Localization[Resource localizer]
 Renderer --> Formatter[Typed formatter]
 API --> Dispatcher[Scoped dispatcher]
 Dispatcher --> Deliveries[(NotificationDeliveries)]
 Worker[BackgroundService] --> Processor[Lease CAS processor]
 Processor --> InApp[In-app channel]
 InApp --> Notifications[(Notifications)]
```

```mermaid
erDiagram
 Users ||--|| AspNetUsers : identity
 Users ||--|| UserPreferences : owns
 AspNetUsers ||--o{ RefreshTokens : sessions
 Users ||--o{ ExchangeAccounts : owns
 Users ||--o{ RiskProfiles : owns
 Users ||--o{ SignalSources : owns
 SignalSources ||--o{ SignalMessages : referenced
 SignalSources ||--o{ SignalSubscriptions : referenced
 SignalMessages ||--o{ Signals : referenced
 Users ||--o{ PaperAccounts : draft
 PaperAccounts ||--o{ PaperOrders : draft
 PaperAccounts ||--o{ PaperPositions : draft
 PaperOrders ||--o{ PaperFills : draft
 PaperPositions ||--o{ PaperFills : draft
 PaperPositions ||--o{ PaperProtections : draft
 PaperAccounts ||--o{ PaperJournals : draft
 PaperJournals ||--o{ PaperJournalLines : draft
 PaperJournals ||--o| PaperFundingAudits : draft
```

Paper relationships are declared models, not installed schema proof. Composite UserId/AccountId/Id keys enforce intended ownership; graph omits columns for readability.

```mermaid
sequenceDiagram
 participant B as Browser
 participant N as Next server action
 participant A as API
 participant D as Identity/EF
 B->>N: Login form
 N->>A: Credentials over HTTPS
 A->>D: Validate password/status/lockout
 A->>D: Save hashed refresh token
 A-->>N: JWT and Secure HttpOnly refresh cookie
 N-->>B: Separate Secure HttpOnly frontend cookies
 B->>N: Protected server action
 N->>A: Bearer token
 A->>D: Verify backing session and current roles
 Note over N,A: Refresh rotates old token with optimistic concurrency
```

The browser flow exists in source; real-browser verification is deferred.

## 10. Repository Structure

```text
TradeCore.sln / global.json / AGENTS.md / dotnet-tools.json
src/TradeCore.Api/{Program,IdentityEndpoints,RiskEndpoints,NotificationEndpoints,NotificationWorker,...}
src/TradeCore.Domain/{Entities,PaperLedger,NotificationDelivery,RiskDecisionRecord}
src/TradeCore.Application/{Risk,Paper,Precision,FinancialArithmetic/{Capacity,Settlement}}
src/TradeCore.Infrastructure/{Persistence/{Migrations,ExactNumerics},Messaging}
src/TradeCore.Messaging/{MessageModels,MessageBuilder,Templates*.resx}
src/TradeCore.Exchange.Abstractions/ExchangeContracts.cs
src/TradeCore.Exchange.Paper/{PaperMarketSimulator,PaperOrderStateMachine,PaperInstrumentPrecision,...}
src/TradeCore.DbMigrator/{Program,Preflight,LedgerRoleReview,PreflightDiagnostics}
frontend/tradecore-web/{src/app,src/i18n,messages,tests,package*.json,...}
tests/{TradeCore.UnitTests,TradeCore.IntegrationTests,TradeCore.CapacityHarness,Shared}
scripts/{Generate-PaperMigrationScripts,Invoke-PaperTestPreflight}.ps1
docs/{PROJECT_STATUS,ROADMAP,DECISIONS,DEVELOPER_HANDOFF,PHASE5_*,REPOSITORY_RECOVERY*}
```

No root README/spec DOCX, Python/Alembic, Docker/deployment manifests or separate live/Telegram projects found in project inventory. Frontend README is scaffold documentation. `.vs` now exists as ignored IDE state and was not in the earlier cleanup checkpoint. Generated/cache contents excluded from deep inspection; no deletion.

Potential legacy/experimental boundaries: foundation versus paper-specific trading entities; legacy decimal PaperTransactionPlan versus exact ExactSettlementPlan; frozen PaperBalanceEntries; SQL-only seals; exact probe context; synthetic test profiles. None is authorized for deletion. Dependency/architecture review is needed before deprecation.

## 11. Technology Stack

| Component | Observed version/evidence | Qualification |
|---|---|---|
| SDK | global.json10.0.404/latestPatch/no prerelease; net10.0 | Installed SDK directory present; no new build |
| ASP.NET Identity/EF/JWT/test hosting/SQLite | References10.0.15 | Manifest, not fresh restore/binary execution |
| OpenAPI | ASP.NET10.0.0, Microsoft.OpenApi2.7.5 | Development endpoint |
| Npgsql EF/ADO |10.0.4 | Retained native executing version agrees |
| PostgreSQL |18.7 historically | No fresh connection |
| FluentValidation |12.2.0 | Risk-profile input |
| Next / eslint-config-next |16.4.6 | Lock and declaration |
| React/React DOM |19.3.0 | Lock; node_modules absent |
| next-intl |4.16.2 | Lock |
| TypeScript |5.9.3 | Lock, declaration^5 |
| ESLint |9.39.5 | Retained compatibility debt |
| import / jsx-a11y / react ESLint plugins |2.32.0 /6.10.2 /7.37.5 | Three historical peer blockers |
| Tailwind/build package |4.3.3 declared | Not executed |
| xUnit/runner/TestSDK/coverlet |2.9.3 /3.1.4 /17.14.1 /6.0.4 | Collector availability is not coverage result |
| Jobs | BackgroundService/EF/PostgreSQL | No Redis/RabbitMQ/Docker |

No implemented SignalR hubs, Serilog wiring, FastAPI/Telethon or full planned frontend-state/chart/form libraries were found.

Configuration **names only**, no values inspected/disclosed:

- `ConnectionStrings:DefaultConnection` (standard API `ConnectionStrings__DefaultConnection` alias): main database; historical runtime-security finding, never test fallback.
- `ConnectionStrings:PaperTradingTest`: exclusive restricted test key from API-associated User Secrets.
- `ConnectionStrings:PaperTradingMigrator`: exclusive DbMigrator secret; no default/appsettings fallback.
- `ConnectionStrings:PaperTradingRuntime`: proposed future key, not enabled.
- `Jwt:SigningKey`, `Jwt:Issuer`, `Jwt:Audience`: mandatory secure API config; standard API environment aliases use `__`.
- `Risk:System:` MaxRiskPercent, MaxRiskUsdt, MaxLeverage, MaxDailyLoss, MaxOpenRisk, MaxPositions, MaxExposure, MinAvailableMargin, MaxPositionNotional: administrator-provided limits, missing/invalid fails closed.
- `Messaging:WorkerEnabled`: hosted worker toggle, registration defaults true.
- `TRADECORE_API_URL`: Next server HTTPS target; `NODE_EXTRA_CA_CERTS`: trusted local cert.
- `ASPNETCORE_ENVIRONMENT`: host environment; Development exposes OpenAPI.
- `TRADECORE_MIGRATION_CONNECTION`: explicit design-time/script override, not migration approval/runtime fallback.
- APPDATA/LOCALAPPDATA: framework secret/local certificate locations; never print contents.

Current DbMigrator/test configuration factories load User Secrets only, not environment fallback merely because a similarly named environment key is possible in standard API configuration. Evidence: Program:23–36; RiskEndpoints:102–106; DbMigrator/Preflight:8–36; PaperTestConnection:9–40; frontend actions:6.

## 12. Phase-by-Phase Development Status

“Complete” is limited to the original scoped phase and historical evidence, not production certification. The actual roadmap differs from the new MEE comparison.

| Actual phase/stage | Status | Implemented/evidence; remaining gate |
|---|---|---|
| Phase0 Environment | COMPLETE historical | Tools/SDK pin/PostgreSQL checks; recheck before future execution |
| Phase1 Foundation | COMPLETE historical | Solution/domain/EF/scaffold/health; lint debt retained |
| Phase2 Identity/Localization | PARTIALLY COMPLETE | Code/API tests; browser verification DEFERRED/runtime identity unsafe |
| Phase3 Risk | COMPLETE preview scope | Policies/limits/ownership/audited preview/tick fix; no execution admission |
| Phase4 Messaging | COMPLETE in-app scope | Builder/DI/outbox/preferences/status; Telegram future |
| Phase5 Exchange/Paper | PARTIALLY COMPLETE / BLOCKED | Primitives/drafts exist; no accepted persistent adapter/store |
| Precision/arithmetic architecture reviews | COMPLETE as proposals/reviews |46-column audit/proofs; not installed storage |
| Stage1 exact arithmetic | COMPLETE isolated implementation | Types/primitives/codecs; no execution |
| Stage2 prototype | PARTIALLY COMPLETE, superseded | Audit requested changes |
| Stage2.1 remediation | COMPLETE; historical scoped independent APPROVE | Logical/offline safety; physical/durable production guarantees unverified |
| Stage3A initial | PARTIALLY COMPLETE, superseded | Initial provider audit P1/P2 |
| Stage3A.1 | PARTIALLY COMPLETE, superseded | Division/rational corrections; arrays/codecs gaps found |
| Stage3A.2 | PARTIALLY COMPLETE, superseded | Arrays/codecs corrected; predecode/NULL gaps found |
| Stage3A.2.1 complete provider | IN PROGRESS acceptance | Corrected code/native/offline tests; independent final verdict pending |
| 3A.2.1 F1/F2/P3 follow-up | COMPLETE scoped technical ACCEPT | Atomic Begin, actual array dispatch, AsyncLocal cleanup; not entire provider |
| Reserve/Dispose/prepaid tests | COMPLETE historical focused validation |26 new/223 combined Debug; no production durability proof |
| Exact settlement contract | COMPLETE isolated scoped historical ACCEPT | ONE-WAY linear-USDT reduce-only; no protections/pooled margin/persistent replay |
| Settlement P2/P3 remediation | COMPLETE scoped historical ACCEPT | Historical-profile replay/fixture identity; later30 tests not independently audited by that review |
| Provider typmod follow-up | Implemented; acceptance UNVERIFIED |109 offline/18 native new cases; uncommitted correction |
| Stage3B durable reservations | NOT STARTED implementation | Proposed architecture only; dependencies/policies/approval |
| Arithmetic-program Stage4 | NOT STARTED | Future posting/persistence; distinct from completed original Phase4 |
| Phase6 Signals | NOT STARTED | Entities/policy CRUD do not implement ingestion/parser |
| Phase7 Execution | NOT STARTED | Contracts only |
| Phase8 Telegram/Frontend | NOT STARTED product phase | Phase2 auth shell exists; dashboard/bot absent |
| Phase9 Live adapters | NOT STARTED | Official discovery/implementation/explicit live approval needed |
| Phase10 Production | NOT STARTED | Security/operations/release/restore acceptance missing |

No evidence supports a completed MEE “Phase5 User Interfaces” or readiness for the next phase.
## 13. Feature Implementation Matrix

Classifications refer to working functionality, not file existence.

| Capability | Classification | Evidence/missing link |
|---|---|---|
|Multi-user API data |PARTIALLY IMPLEMENTED |Self/risk/notification owner filters; trading absent |
|Organization tenants |NOT IMPLEMENTED |UserId isolation, no organization model |
|Exchange accounts |PLACEHOLDER |Domain/Entities.cs:7, no API/encryption service |
|LBank/Ourbit/live |NOT IMPLEMENTED |No adapters/projects |
|Persistent paper adapter |NOT IMPLEMENTED |No IExchangeAdapter implementation |
|Market/Limit/LONG/SHORT |SIMULATED |PaperMarketSimulator:15–41 |
|Order state machine |FULLY IMPLEMENTED pure rules |PaperOrderStateMachine:7–11, no persistent driver |
|Position partial/full close/reversal prevention |PARTIALLY IMPLEMENTED |Validator/isolated settlement |
|SL/TP/multiple TP/OCO |SIMULATED validation |PositionActions:63–105, no production execution |
|Cancel order |PARTIALLY IMPLEMENTED |Transition/operation contracts |
|Range/staged entries |NOT IMPLEMENTED |Backlog |
|Fixed/percentage/custom risk sizing |FULLY IMPLEMENTED hypothetical preview |RiskCalculator:8–126, not execution authority |
|Leverage/margin mode |PARTIALLY IMPLEMENTED |Preview/enums, no exchange changes |
|Cross Margin |NOT IMPLEMENTED product |Flag is not pooled margin |
|Daily loss/open risk/position caps |PARTIALLY IMPLEMENTED |Hypothetical AccountState, no actual serialized user-wide loss state |
|Monthly/yearly limits |NOT IMPLEMENTED |Future policy |
|Minimum notional/tick/step |PARTIALLY IMPLEMENTED |PaperInstrumentPrecision, disconnected admission |
|Idempotency/duplicate prevention |PARTIALLY IMPLEMENTED |Constraints/notification/offline receipts |
|Distributed locking/fencing |NOT IMPLEMENTED |In-process authority/CAS contracts |
|Ledger/reconciliation |PARTIALLY IMPLEMENTED draft |SQL/models unapplied, no committed acceptance |
|Kill switch/emergency |NOT IMPLEMENTED |Draft policy only |
|Signal updates/automatic SLTP |NOT IMPLEMENTED |No signal workflow |
|Execution state machine |PLACEHOLDER |TradeExecution.Status string |
|Unrealized PNL service |NOT IMPLEMENTED |Contract field, no mark worker |
|Durable fees/balances/margin |NOT IMPLEMENTED production |Plan/guard is not persistence |
|UNKNOWN order reconciliation |NOT IMPLEMENTED |Requirement only |

## 14. Trading Engine Architecture

`IExchangeAdapter` (`src/TradeCore.Exchange.Abstractions/ExchangeContracts.cs:29–43`) defines balance/market/specifications/leverage/margin/place/get/cancel/positions/SL/TP/close. No concrete implementation found.

`PaperMarketSimulator.TryMatch` receives explicit price/liquidity; validates kind/limits/ticks/steps; applies slippage then buys round up/sells down; respects limit price; fill=min(remaining,liquidity) rounded down to step. It does not authenticate frames/enforce age/own aggregate liquidity or idempotency. Trusted future host must serialize frame consumption with fills. Never expose caller input as authoritative client market data.

`IPositionActionValidator` checks owner/version/open state, closing side, actual fill quantity, protection triggers/caps/duplicates and OCO-equivalent shrink/cancel. Legacy quantity validation retains ten-place storage envelope (`PositionActions.cs:31–33`). Coordinator receipt/CAS/replay (`PositionActionCoordinator.cs:23–37`) has only synchronized test store, no financial atomic implementation.

`IPaperTransactionStore.ExecuteAsync` (`PaperTransaction.cs:35–45`) requires one transaction but has no production implementation. Decimal guard checks arithmetic/attribution/projections; its old grammar cannot replace exact residual/capacity write-set or authorize fills.

`ExactSettlementPlanner.Plan` checks authenticated ownership, matching identities, retained provenance, profile/certificate/domain/counters, direction/tick/step and versions. It derives reducing fill, released segregated margin, fee, rational weighted PNL, cash/residual lines, transitions, capacity intent, receipt/outbox intent. It rejects active protections (`ExactSettlementContracts.cs:22–34`; planner:84 onward). Validator re-derives whole write-set. Replay retains historical profile/request grammar/fingerprint and separates replay-verification from close resources. ISettlementReplaySource is a trust contract, not durable authentication.

Future transaction: receipt lookup→locked trusted state→risk/action validation→exact plan/resources→orders/fills/positions/protections→balanced cash/residual history→margin/deficit projections→reservation receipt/head→outbox→**one commit**. Lost acknowledgement replays original result. No autonomous reservation commit may escape.

## 15. Risk Engine Implementation

Source: `src/TradeCore.Application/Risk/RiskCalculator.cs:8–126`, RiskModels.cs; API RiskEndpoints:15–45,102–125.

Let entry E, stop S, slippage s, multiplier k, entry/exit fee fe/fx, tick t, step h, leverage L:

- LONG Ea=ceil(E*(1+s)/t)*t; Sa=floor(S*(1-s)/t)*t.
- SHORT Ea=floor(E*(1-s)/t)*t; Sa=ceil(S*(1+s)/t)*t.
- Budget B=fixed USDT, Balance*risk/100, or Equity*risk/100.
- Unit loss u=k*(abs(Ea-Sa)+Ea*fe+Sa*fx).
- q=floor(B/u/h)*h. Recompute loss=q*u, subtract one step if decimal division reached an upward boundary; reject any remaining loss>B.
- N=q*k*Ea; margin M=N/L.
- M+N*fe+max(userReserve,systemReserve)<=AvailableMargin.

Leverage changes margin, not B. Slippage included once in prices; fees once each (44–71). Multiply/Add compare BigInteger decimal coefficients to reject silent loss while returning decimals (84–110). Quantity/margin division remains decimal; do not claim all application finance uses arbitrary precision.

Reject invalid/missing policy/enums/system limits/contracts, nonpositive inputs/multiplier/tick/step/minimum, wrong-side/off-tick stop, unsupported margin, exceeded user/system risk/leverage/daily/open-risk/position/exposure/notional caps, insufficient balance/margin, overflow/divisor, minimum quantity. Independent channel/user fallback/capping and original/applied values audited. Manual approval policy is data, not a confirmation engine.

Historical $100/$252 adverse tick defect corrected. `RiskCalculatorTests.cs:12–23` reproduces budget bound; fees/multiplier25 onward; tick/step36/47/68. Not rerun. Preview AccountState/ContractSpec are hypothetical; API executionAllowed=false. Minimum notional separate paper helper, not connected mandatory admission. Monthly/yearly actual loss, liquidation/pooled CrossMargin/trusted execution admission absent. Preserve corrected calculator.

## 16. Signal Ingestion Architecture

No Telegram client, authorized MTProto/Telethon service, webhook ingress, parser/profile, distributor or edited-message workflow found. No supported executable signal format or successful parsing example can be claimed.

Foundation `Domain/Entities.cs:31–36`: source/subscription/raw OriginalContent/external ID, normalized Signal symbol/direction/message link, policy. Unique user/source/external-ID is duplicate row identity, not edit/version/parser lifecycle. Risk APIs edit owned source policies but do not create sources.

Future inputs: LONG/SHORT, trusted symbol/product/exchange, market/limit/range, stop/multiple targets/risk/leverage/margin/instructions; preserve raw/version edits/cancel; reject ambiguity; authenticate/sign webhooks; idempotent owned distribution. AI optional and never financial authority. Keep parser independent from outgoing messaging.

## 17. Exchange Integrations

|Surface |LBank |Ourbit |
|---|---|---|
|Concrete adapter/project |NOT IMPLEMENTED |NOT IMPLEMENTED |
|Public/private endpoints |None verified/implemented |None verified/implemented |
|Signing/auth/credential service |Missing |Missing |
|Account/balance/contracts/data |Interface only |Interface only |
|Order/cancel/status/positions |Interface only |Interface only |
|SL/TP/leverage/margin |Interface only |Interface only |
|WebSocket/REST reconciliation |Missing |Missing |
|Rate/retry/UNKNOWN handling |Requirement only |Requirement only |
|Subaccount/testnet/sandbox |UNKNOWN |UNKNOWN |
|Live ready |NO |NO |

No exchange request or external documentation research. Future approved discovery must cite current official APIs/capabilities/signing/withdrawal restrictions/protection/reconciliation. Never invent URLs. No enabled adapter/trading route exists; absence is not a tested future kill switch.

## 18. Database Architecture

`TradeCoreDbContext.cs:7–42`: Identity/domain users/roles/preferences/accounts/risk/decisions/signals/policies/executions/orders/fills/positions/snapshots/notifications/templates/audit/inbox/outbox/paper models. AspNetUsers links Users; domain Roles and AspNetRoles separate. Composite owned keys/FKs plus API filters; no implemented RLS policy/global per-user query filter found.

### All46 declared decimal columns

|Table |Individual columns |Count/type |
|---|---|---|
|Fills |Price, Quantity |2 numeric(28,10) |
|Orders |Price nullable, Quantity |2 numeric(28,10) |
|PaperAccounts |Available, Balance, DeficitLiability, OrderReserved, PositionMargin, ReservedMargin |6 numeric(28,10) |
|PaperBalanceEntries |BalanceChange, MarginChange |2 numeric(28,10), frozen |
|PaperFills |Fee, Price, Quantity, RealizedPnl |4 numeric(28,10) |
|PaperFundingAudits |Amount |1 numeric(28,10) |
|PaperJournalLines |Amount |1 numeric(28,10) |
|PaperOrders |FilledQuantity, Quantity, ReservedMargin |3 numeric(28,10) |
|PaperPositions |AverageEntryPrice, Leverage, Multiplier, PriceTick, Quantity, QuantityStep, RealizedPnl, ReservedMargin |8 numeric(28,10) |
|PaperProtections |Quantity, TriggerPrice |2 numeric(28,10) |
|Positions |EntryPrice, Quantity |2 numeric(28,10) |
|RiskProfiles |FixedRiskUsdt, Leverage, MaxDailyLoss, MaxExposure, MaxLeverage, MaxOpenRisk, MaxPositionNotional, MaxRiskPercent, MaxRiskUsdt, MinAvailableMargin |10 numeric(28,10) |
|RiskProfiles |RiskPercent |1 numeric(9,4) |
|RiskSnapshots |AppliedLeverage, AppliedRisk |2 numeric(28,10) |
|TOTAL |Main declared EF/snapshot, not installed catalog |46 |

Precision audit:7–32; ConfigureConventions; `FinancialPrecisionGuard.cs:15–29`. Guard validates tracked writes, not all raw SQL/read/aggregate paths. Calculation/storage/display/tick/step separate. Example3.5e-7*1e-6=3.5e-13 exceeds scale10. Revised proposal:19decimal inputs/settings,10exact scale28 price/quantity,13wide money,2rational averages,2frozen legacy. Native BigInteger integral NUMERIC components, not typmod-coerced fractions; independent canonical n/d. Provider ceiling65,536bits with pinned lower limits. Neither BigInteger nor NUMERIC physically unbounded; main schema not replaced.

### Migration history

1.20261126002458_InitialFoundation
2.20261126003804_IdentityAndPreferences
3.20261126010906_RiskProfilesAndPolicies
4.20261126011030_RiskDecisions
5.20261126011711_RiskProfileConcurrency
6.20261126012057_SignalPolicyConcurrency
7.20261126012548_RiskProfileAccountScope
8.20261126013707_MessagingOutbox
9.20261126093721_PaperLedger
10.20261126104654_PaperDoubleEntryLedger
11.20261126112351_PaperIntegrityConstraints

DD:first8 historically applied to development;3paper unapplied. Earlier draft DDL only rolled back, not installation. Latest test catalog zero paper/public numeric relations/no EF history; no fresh DB query. Prerequisite/paper wrappers pin public/exact target/roles/history and deny untrusted schema CREATE before DDL. Role script review-only, compatible pre-paper retry checks. Prerequisite Down destructive; paper Down fails closed. Additive defaults/constraints still risky on existing data. Reconcile exact schema before deployment; never execute old scripts automatically (`BOOTSTRAP.md:14–55`). Identity migration seeds Admin/User roles, no user/password.

### Draft ledger/roles

`PaperLedgerSql.cs:13–123`: SQL-only seals; immutable UPDATE/DELETE/TRUNCATE; legacy posting freeze; guarded projections; same-transaction lines; deferred balancing/finalization. Only Funding/DeficitSettlement journal kinds currently allowed (`TradeCoreDbContext:147`), no complete trading postings. Admin function accepts actor UUID/checks Admin row; execution ungranted pending principal binding, because UUID is not authentication.

Reconciliation:127–161 detects projection/sequence/seal/reservation/position/fill/fee/PNL/journal discrepancies; no silent repair. Uninstalled/unverified on committed finance; exact residual integration absent.

Last documented roles: existing NOLOGIN tradecore_paper_test_owner; separate restricted tradecore_paper_test_migrator with controlled owner SET; missing NOLOGIN tradecore_paper_ledger_owner; restricted NOLOGIN tradecore_paper_test_app and login tradecore_paper_test_runner; proposed runtime cutover; missing/approval-dependent provisioning authority. Runtime/runner must never own/SET ledger/migrator/admin.

Future approved order: exact schema/principal review→migrator preflight→8empty-db prerequisites→narrow owner provisioning→reviewed ledger migration→history/ACL checks→approved authenticated financial setup/tests. Each mutation separate approval. `DbMigrator/Program.cs:3–10` accepts preflight only; no execution path.
## 19. API Documentation

Registered minimal APIs, source-verified, not exercised here. Decimals serialize as strings, enums as names, errors localized. Protected APIs validate JWT/user/lockout/backing refresh session/current roles and derive owner from principal.

|Method/path |Request→response/purpose |Authorization/source/retained tests |
|---|---|---|
|GET /health/live |Host health |Anonymous, Program:67, HealthCheckTests |
|GET /health/ready |Database health |Anonymous, Program:68, DatabaseHealthCheck |
|GET /openapi/v1.json |OpenAPI document |Development only, Program:64 |
|POST /api/v1/auth/register |Credentials(email,password)→204/generic400 |Anonymous/auth rate policy, IdentityEndpoints:23–27,52–65; IdentityFlowTests |
|POST /api/v1/auth/login |Credentials→accessToken/expiresAtUtc + cookie |Same limiter, IdentityEndpoints:67–77 |
|POST /api/v1/auth/refresh |Refresh cookie→rotated token/access |Cookie validation/limiter, IdentityEndpoints:79–89 |
|POST /api/v1/auth/logout |Refresh cookie→revoke/clear204 |Cookie revocation/limiter, IdentityEndpoints:91–98 |
|GET /api/v1/users/me |Profile/language/timeZone |AuthenticatedUser/self, IdentityEndpoints:100–105 |
|PUT /api/v1/users/me/preferences |language/timeZone→204/400 |Same, IdentityEndpoints:112–116 |
|GET /api/v1/users/{id:guid} |id/email/isActive or404 |Self only, IdentityEndpoints:106–110 |
|GET /api/v1/admin/status |204 |Admin policy, IdentityEndpoints:32 |
|GET /api/v1/risk/profiles |Owned DTO list |AuthenticatedUser/owner, RiskEndpoints:38,54 |
|GET /api/v1/risk/profiles/{id:guid} |DTO/404 |Same, RiskEndpoints:39,55–56 |
|POST /api/v1/risk/profiles |RiskProfileInput→201DTO |Owned optional account, RiskEndpoints:57–64 |
|PUT /api/v1/risk/profiles/{id:guid} |Input+version→DTO/409 |Owner/CAS, RiskEndpoints:66–73 |
|GET /api/v1/risk/sources/{id:guid}/policy |Policy/version |Owned source, RiskEndpoints:84–88 |
|PUT /api/v1/risk/sources/{id:guid}/policy |PolicyUpdate→policy/version/409 |Owner/CAS, RiskEndpoints:90–100 |
|POST /api/v1/risk/preview |RiskPreviewInput→hypothetical decision/explanations |Owned profile/source/account, missing system503; RiskEndpoints:108–125 |
|GET /api/v1/notifications/ |offset/limit→owned notifications/actions |AuthenticatedUser, NotificationEndpoints:15–26 |
|GET /api/v1/notifications/delivery-status |offset/limit→status/attempts/error |Owner, NotificationEndpoints:28–31 |
|GET /api/v1/notifications/preferences/in-app |enabled/version |Owner, NotificationEndpoints:33–36 |
|PUT /api/v1/notifications/preferences/in-app |enabled/version→updated/409 |Owner/CAS, NotificationEndpoints:38–46 |

Schemas: Credentials optional email/password validated in handler; PreferencesRequest language/timeZone. RiskProfileInput(name,mode,risk,leverage,required user limits,optional version/account). UserRiskLimits:9limits in section11. RiskPreviewInput(profile/source/account,direction,channel/custom risk/leverage,entry/stop/fee/slippage/margin,hypothetical ContractSpec/AccountState). PolicyUpdate(policy,version): independent risk/leverage sources, fallback/excess/approval. Preview hypothetical=true/executionAllowed=false; original/applied values/reasons/adjustments persisted. Notifications include content/locale/direction/actions/time; preference CAS.

IdentityFlowTests exercises auth/roles/localization/ownership/risk routes; calculator tests cover math; NotificationDeliveryTests covers delivery/preferences/isolation. No endpoint coverage percentage established. No exchange credentials, signal CRUD/ingestion, order/position execution, history/report/analytics/admin-management/bot routes registered.

## 20. Web Dashboard Status

Only App Router `/` exists (`frontend/tradecore-web/src/app/page.tsx:6–28`): localized home heading/navigation, register/login/logout, language switcher, basic auth/session/service errors/notices. Real auth/profile APIs through server actions, not mock trading data. Cookie presence chooses shell(page:9), not authoritative session; API enforces security. Stale-shell UX unverified.

|Surface |Status |
|---|---|
|Home/auth |Forms/actions implemented; browser DEFERRED |
|Language |next-intl/HttpOnly preference/profile sync/faRTL/enLTR; dictionary test |
|Dashboard/accounts/risk/sources/subscriptions/signals |No product pages |
|Orders/positions/executions/history/reports/analytics |No pages/data/charts |
|Notifications/admin/user-management |Backend subset only; no product UI |
|WebSocket/SignalR |Absent |
|Loading/empty/mobile/accessibility |No complete product-state/visual acceptance suite |

`actions.ts:6–72`: Next server gateway; frontend Secure/HttpOnly/Strict session/refresh cookies; no JS tokens; refresh when access cookie absent; logout waits API revocation. No cross-origin browser API fetch/permissive CORS required. Certificate/session/refresh/logout actual browser handling still deferred.

Design: Tailwind borders/spacing/max-width, light white/#171717, OS dark#0a0a0a/#ededed, Arial/Helvetica body. Geist CSS variables referenced without proven font loading (`globals.css:3–25`). No mature component system/theme toggle/charts/verified responsive RTL navigation. Original professional fintech intent remains mostly future; specific lost visual requests UNKNOWN.

## 21. Telegram Bot Status

**NOT IMPLEMENTED:** no bot/client/commands/menus/keyboards/account linking/sessions/subscriptions/trading/position/history/admin workflow/outbound channel. No last completed Telegram feature substantiated.

Catalog has Welcome, SignalReceived, TradeOpened, TradeRejected, TradePartiallyFilled, StopLossUpdated, TakeProfitReached, PositionClosed, DailyLossLimitReached, ExchangeDisconnected, ExecutionFailed, ManualConfirmationRequired (`MessageBuilder.cs:6–18`). Event-named templates do not prove event execution. Telegram escaping/splitting/keyboards belong in future adapter, not core builder.

## 22. Detailed Phase 5 Status

### Arithmetic/capacity

Stage1 standard-library BigInteger/Rational: scale28price/quantity, scale112money; canonical strings/JSON; signed floor/ceiling, tick/step, notional/fee, cumulative prefix, fixed-anchor weighted allocation/rebase, residual decomposition. Zero/default Rational0/1. No decimal/float fallback in isolated core. Naked primitives are not an execution budget; bounded paths/pinned admitted domain required.

10^-112 derives from four admitted scale28factors, not arbitrary products or finite division-by3. Rational economics, signed book-floor, exact counterparty residual and telescoping cumulative deltas conserve value within admitted domain. Integral final settlement/counter/resource conditions restrict admission.

Stage2.1 bounds work/bytes/evidence/GCD/operations/Unicode; immutable profiles/receipts/checkpoints, atomic resolution/receipt-first CAS prevent duplicate consumption in deterministic provider. Raw-constructor factor bypass, receipt-state TOCTOU, benchmark descriptions remediated with scoped historical APPROVE. Production authenticated root/head/anti-rollback/account-wide physical reservation absent.

### Provider/lifecycle

- BigInteger SQL uses pg_catalog.div and signed truncation, explicit zero divisor.
- Immutable canonical rational construction protects projections; n/d separate.
- Shared pinned arena prepays native/codec/array/parameter work; unsafe inherited codecs fail closed.
- Text wire length precedes application payload allocation/UTF8 decode; NULL paths share4-byte cost. Pinned array mapping has no additional embedded-literal API.
- Atomic Begin authority gate encloses check/opening charge/publication; contenders spend zero (`ExactProviderOperation.cs:27–46`).
- Dispose globally releases once; every inherited ExecutionContext can clear its matching stale AsyncLocal; equality protects successor; repeated dispose cannot release successor(:77–90).
- Reserve/Dispose serialized under authority gate; no refunds. Already-paid work can finish; later reservation rejects. Caller joins workers/owns reader/context lifetime; no implicit thread safety.
- Bounded native character(n)/character varying(n) typmod acceptance preserves wire-byte/padding guards (`ExactProviderEncoding.cs:45–88`); correction/tests uncommitted.

Scoped technical ACCEPT recorded in P3 lifecycle report:5, not entire provider. Retained197=57Begin/NULL+17lifecycle+123existing. Retained223 adds26concurrency cases. Latest native217core+9older=226unique; optional citext absent/unqualified, actual unknown-OID unverified, no persisted writes. Latest author cannot self-approve, **complete Stage3A.2.1 pending**.

### Stage3B proposal

Draft separates financial margin, risk exposure, logical capacity, retry budgets and protected-close resources. Owned identities/non-expiring close capacity/profile history/transaction participation/receipts/recovery/reconciliation/schema/milestones proposed, NOT approved implementation.

Historical lock orders conflict: frame→account→policy→order→position versus shared-authority→account→pool→position→reservation→order→protection. Draft:94–117 recommends Serializable/ordered aggregate locks/CAS; candidate unapproved. Never mix protocols across writers/admin flows.

D01–D12 unresolved: entry expiry; partial-fill cancel; protected capacity; out-of-domain prices/fees; emergency exit; retry exhaustion; CrossMargin; HedgeMode; stages; loss periods; Stop/Play; recovery high-water. Approved deficit/ONE-WAY/trusted-frame decisions do not settle these operational policies.

**Phase5 incomplete, Phase6 not ready.** Latest UI is Phase2 shell, no Phase5 dashboard. Latest technical milestone native provider revalidation, followed by architecture documentation and migration/cleanup. Next gate independent provider acceptance, then separately approved Stage3B.

## 23. Git and Working Tree Status

VF: main, HEAD **e4a52f8c3658d695412f7fb11c3c91764a51df6e**. Local origin/main/HEAD same, not fresh remote verification. One local branch/no tags/9visible commits. HEAD parent32f2fb435423c223dd699829d650ee4410a6582e. Original2f332a696b150c572ddd5aa395b6dea13dec031b unavailable as local object; never call reconstruction that original commit.

Read-only git fsck --full --no-reflogs succeeds; only known dangling blob4831fdde43b31b2e5c1634e51c771c3fff5f4230. Not corruption or disk-health guarantee. No staged diff.

Modified tracked8 before report:

```text
docs/DECISIONS.md
docs/DEVELOPER_HANDOFF.md
docs/PROJECT_STATUS.md
docs/ROADMAP.md
src/TradeCore.Api/Properties/launchSettings.json
src/TradeCore.Api/TradeCore.Api.csproj.user
src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs
tests/Shared/ExactTextObservationReader.cs
```

Untracked12 before report:

```text
docs/PHASE5_STAGE3A21_FINAL_NATIVE_REVALIDATION.md
docs/PHASE5_STAGE3A21_FINAL_PROVIDER_ACCEPTANCE_PLAN.md
docs/PHASE5_STAGE3A21_POSTGRESQL_VALIDATION.md
docs/PHASE5_STAGE3A21_TYPMOD_REMEDIATION.md
docs/PHASE5_STAGE3B_ARCHITECTURE_DRAFT.md
tests/TradeCore.IntegrationTests/ExactProviderAcceptanceSupport.cs
tests/TradeCore.IntegrationTests/ExactProviderAdditionalAcceptanceTests.cs
tests/TradeCore.IntegrationTests/ExactProviderNativeTextAcceptanceTests.cs
tests/TradeCore.IntegrationTests/ExactProviderReaderLifecycleAcceptanceTests.cs
tests/TradeCore.IntegrationTests/ExactProviderTypmodPostgresTests.cs
tests/TradeCore.UnitTests/ExactProviderAllowlistAcceptanceTests.cs
tests/TradeCore.UnitTests/ExactProviderTypmodTests.cs
```

Only MEE_PROJECT_HANDOVER.md added here (13untracked). Two API launch/IDE paths beyond prior6/12checkpoint have UNKNOWN origin/timing/validation; preserved, structural names inspected without values. Source diff shows typmod grammar/test-only reader gates. LF/CRLF Git warnings reflect configuration, no normalization or storage error inference.

## 24. Test Results

**Fresh tests/builds/restore/benchmarks/frontend/browser/PostgreSQL: NONE.** Generated artifacts would violate one-new-file boundary and unresolved active-HDD safety; node_modules absent. No pass inferred from filenames.

Fresh commands: Get-Content/rg/XML/JSON/SHA256; Git rev-parse/status/diff/log/branch/tag/cat-file/fsck with GIT_OPTIONAL_LOCKS=0; Windows recent storage-event/free-space queries. No network/DB. Initial lockfile parser required -AsHashtable; corrected read succeeded. Large report save commands hit Windows command-length limit before execution; report saved in smaller sections. These are tooling limitations, not test failures/storage CRC.

|Retained checkpoint, NOT rerun |Passed |Failed |Qualification |
|---|---:|---:|---|
|Stage1 units |281 |0 |105new |
|Stage1 permitted integration |24 |0 |5skip/9PGexcluded/no connections |
|Final Stage2.1 units |469 |0 |Scoped independent APPROVE |
|Stage2.1 benchmarks |14 |0 |24isolated measurements |
|Original Begin control |50 |7expected |0skip |
|Original Dispose control |6 |11expected |0skip |
|Corrected focused Debug |197 |0 |C:compiled evidence |
|Concurrency combined Debug |223 |0 |26new, overlapping runs |
|Settlement supplemental |30 |0 |Not independently reviewed by original scoped audit |
|Settlement suite |229 |0 |Pure/offline |
|Earlier full Debug/Release |1111each |0 |Not2222unique |
|Typmod new offline |109 |0 |0skip |
|Latest full Debug/Release |1228each |0 |0skip; provider530overlaps |
|Native core |217 |0 |From257catalog |
|Older read-only controls |9 |0 |Distinct from core |
|Distinct actual PG |226 |0 |5ledger excluded; optionalcitext not run/unqualified |

Core classes30+78+21+13+26+10+21+18=217; five TRXs246rows due to overlap, not246unique (`FINAL_NATIVE_REVALIDATION.md:41–68`). Earlier199core identities retained.

Nine older PG cases excluded historically when access unauthorized; Stage3A.1 later hardened startup read-only and ran them. Five explicit skips at `PostgresPaperLedgerPrivilegeTests.cs:14,30,57,85,97`: runtime/owner separation, direct history/admin restrictions, journal/projection denial, admin denial, installed immutable/deferred triggers. Absent approved schema/permissions, not mocked success.

API WebApplicationFactory tests use SQLite (`IdentityFlowTests.cs:25 onward`); notification tests local relational setup. Model/SQL-string tests offline, not installed constraints. Frontend one Node dictionary test; historical install/lint/TypeScript/build success not refreshed. No coverage percentage/browser E2E/production performance proof.

Benchmarks preserve14tests/24isolated processes/rawCSV. Managed cold timing starts in Main, not OS creation;9sequential same-process observations not statistically independent; process working-set high-water not peak managed heap. Retained512-bit realistic median allocation~7.66MB differs from conservative logical model; no physical resource guarantee. Not reproduced here.
## 25. Security Audit

Discovery-level production blockers, not a substitute for independent provider acceptance. “Historical” findings have not been rechecked using secrets or a database connection.

|ID/severity |Evidence/impact |Required action/dependency/acceptance |
|---|---|---|
|SEC01 CRITICAL |PROJECT_STATUS:483–485 and BOOTSTRAP:102–123 record DefaultConnection naming superuser. Program:23–24 accepts configured identity without privilege guard. Compromise defeats all ownership. Current value UV. |Do not start API with historical setting. Separately approve restricted runtime cutover; startup proves no superuser/owner/SET paths. Blocks runtime/trading. |
|SEC02 CRITICAL |PaperTransaction:42–45 has no production store; ExactFinancialDbContext:27–30 disables writes. No atomic financial engine. |One caller-owned financial+capacity transaction; real committed fault/concurrency/recovery tests. Blocks paper/live. |
|SEC03 HIGH |ReservationJournal contract, only deterministic test provider; SettlementReplay:21–23 trust interface. Checksums cannot authenticate recovered heads. |Persistent authenticated origin/head/receipt, fencing/anti-rollback/profile history; independent cross-process restart/CAS proof. |
|SEC04 HIGH |Final native report:132 and uncommitted typmod fix; full provider pending. |Independent reviewer current snapshot/dependency/evidence; no unresolved scopedP1/P2. |
|SEC05 HIGH |Precision audit:7–32, old decimal mappings/journal templates vs exact plans. Small values/residuals cannot all persist. |Approved exact field/posting/schema design; generated SQL/model reconciliation; no coercion; committed boundary tests. |
|SEC06 HIGH |PaperLedgerSql:164–177 actorUUID+Admin lookup not authenticated principal proof; intentionally ungranted. |Principal-bound admin service, narrow DB boundary, spoofing/ownership tests before EXECUTE grant. |
|SEC07 HIGH |No execution/kill switch; planner rejects active protections. |Trusted risk/market/protective orchestration, OCO/UNKNOWN order/emergency policy; fail-safe tests before activation. |
|SEC08 HIGH |Owner filters/compositeFK but no RLS; future raw privileged financial routines need user identity binding. |Principal-derived owner, narrow operation entry points, cross-user rejection on every persistent path. |
|SEC09 HIGH |Handoff:3–30, known active-HDD badblocks/CRC. Hash/Git success cannot prevent failure. |Independent source+evidence backup/restore validation; safe storage budget. Blocks confidence in sustained development/release. |
|SEC10 MEDIUM |HTTPS checklist:3, real browser deferred. |After runtime identity safe, authorized trustedTLS/register/login/protected/refresh/logout/401 browser tests. |
|SEC11 MEDIUM |Program lacks explicit HSTS/HTTPS redirect/central exception-handler; deployment ingress unknown. |Document enforcedHTTPS/proxy/trustedhosts/headers/redaction/error policy and deployment verification. |
|SEC12 MEDIUM |Refresh rejects revoked token, no implemented family-wide compromise/MFA/session-admin workflow. |Threat-model and approve reuse/session/MFA policy; concurrency/revocation tests. No exploit asserted. |
|SEC13 MEDIUM |AuthIP limiter exists, no general authenticated quota/webhook policy/metrics/explicit API antiforgery integration. |Review actual BFF origins/Next server-action CSRF boundary/proxy handling, targeted limits/audit. SameSite/BFF mitigate; exploit not established. |
|SEC14 LOW |page.tsx:9 cookie-presence shell; MessageBuilder Number:24 display0–10digits. |Expired-session UX and future instrument-aware exact display; never make display rounding financial authority. Preserve Phase4 until approved. |
|SEC15 LOW |ESLint9/threeplugin compatibility debt. |Approved compatible upgrade, retained rules/build checks; no forced install. |
|SEC16 INFORMATIONAL |Anonymous health/developmentOpenAPI, added launch-profile changes, stale status blocks. |Deployment/profile review and later authorized status reconciliation, preserve historical records. |

Positive source properties: Identity password hashing/minlength12/lockout5attempts15minutes; random32-byte refresh secret, SHA256hash at rest; Secure/HttpOnly/Strict cookies; JWT issuer/audience/signature/HMAC256/lifetime/zero-skew; active session/current roles; owned APIs/CAS versions; no-storeAPI; generic localized auth errors; bounded exact parsing/canonicalUnicode; dedicated strict readonly runner; migration execution unavailable. Not proven: deployment TLS/global redaction/keyrotation/current privileges/real load/full failure paths.

## 26. Production Readiness

**NOT READY for production/live, nor an accepted persistent paper engine.** Foundations/arithmetic/SELECT evidence are insufficient.

Release gates: restricted runtime identity, accepted provider/exact schema/postings, atomic financial+reservation provider, committed PGtests, trusted market facts, user-wide safety/emergency policies, durable protective/external-order reconciliation, browser acceptance, exchange encryption/keycustody, signed webhooks/account linking, real UI/bot, monitored deployment, backup/restore/recovery/load/security acceptance. No Docker/Redis/RabbitMQ without revised explicit approval.

## 27. Requirement Traceability Matrix

T=original recovered TradeCore, M=new MEE comparison, A=later explicit addition. Test references retained/static, not fresh. Full requirement history in sections3–7.

|ID |Requirement/change |Implementation/evidence/test |Completion/missing/deviation |Priority |
|---|---|---|---|---|
|T01 |Modular monolith/workers |Projects/NotificationWorker, retained outbox tests |PARTIAL product, worker hosted inAPI |High |
|T02 |.NET10/EF/Postgres |global.json/csproj/context/native reports |Foundation complete, deploymentUV |High |
|M01 |FastAPI/Telethon |Absent, original.NET |Spec conflict, no rewrite approved |Review |
|M02 |Docker/Redis/RabbitMQ |Absent, explicitly prohibited |Intentional constraint, not dependency to install |Review |
|T03 |Independent multi-user trading |APIowner/compositeFK/retained isolation |PARTIAL, persistent trading absent |Critical |
|T04 |USDTlinear LONG/SHORT |Risk/matcher/exactsettlement tests |PARTIAL, adapter/store absent |Critical |
|T05 |Independent channel risk/leverage |RiskPolicy/API/Resolve tests |Preview complete, execution application absent |High |
|T06 |Fixed/percent/custom/system caps |RiskCalculator/$100regressions |Preview complete, trusted admission absent |Critical |
|T07 |Fees/slippage/multiplier/margin |Math/matcher/exact products tests |PARTIAL, durable integration absent |Critical |
|T08 |LBank/Ourbit |Interface only |NOT IMPLEMENTED, official discovery required |Future high |
|T09 |Paper default/live gates |Execution absent |PARTIAL, paper product unavailable |Critical |
|T10 |BotAPI/authorizedMTProto |Entities only |NOT IMPLEMENTED, Phases6/8 |Future |
|T11 |Authenticated webhooks/API |IdentityAPI only |Ingestion/signatures absent |Future high |
|T12 |Parser/raw/ranges/updates |Entities only |No functional parser tests/workflow |Future |
|T13 |Manual/automatic approval |Policy data/tests |Confirmation engine absent |Future high |
|T14 |Market/limit/partial/cancel |Pure matcher/state/tests |SIMULATED, persistence absent |Critical |
|T15 |SL/TP/multiple/OCO |PositionActionTests/teststore |PARTIAL, atomic production absent |Critical |
|T16 |Idempotency/reconciliation/UNKNOWN |Constraints/offlineCAS/replay/draftSQL |PARTIAL, durable/exchange recovery absent |Critical |
|T17 |Auth/roles/preferences |Identity/source/APItests |Browser deferred/runtime blocked |High |
|T18 |Encrypted exchange secrets/no withdrawals |EncryptedCredentials byte[]placeholder |Service/keymanagement unimplemented |Critical live |
|T19 |Persian/English/RTL |resx/next-intl/API/dictionarytests |PARTIAL across final product |Medium |
|T20 |Independent MessageBuilder |Messaging/DI/in-app tests |Scoped COMPLETE, Telegramdeferred |Medium |
|T21 |Webdashboard/bot |Authshell, nobot |NOT IMPLEMENTED product surfaces |Future |
|T22 |Exact money |Main decimal guard/later exact core |Intentional approved evolution, persistence missing |Critical |
|A01 |Tinyprices/tick/step/minnotional |PaperInstrumentPrecision/units/tests |Legacy46columns not adapted |Critical |
|A02 |Deficit exits/audited settlement |Exactplan/draftadmin |Durable authenticated flow missing |Critical |
|A03 |ONE-WAY |Validator/draftindexes |Concurrent persistent enforcement untested |High |
|A04 |Trusted deterministic frames/schedules/age |Draftpolicy/matcherinput |Production authority missing |Critical |
|A05 |Daily/monthly/yearly loss halt |Daily hypothetical only |User-wide policy not implemented |High |
|A06 |CrossMargin/two-three stages |Enum/backlog |Sharedmargin/risk execution absent |Future high |
|A07 |Automatic SLTPdefaults/updates |Backlog |Revision/idempotentOCO workflow absent |Future high |
|A08 |GlobalStop/Play |Draft |No implemented control, reducing exits preserved by future policy |High |
|A09 |Symbol normalization/exchange rounding |Draft |Trustedmapping/effectiveprice audit absent |Future high |
|A10 |Durable resources/recovery |IReservationJournal/offline tests |ProductionNOTIMPLEMENTED, Stage3Bpending |Critical |
|A11 |Permissionfreeze/safety |Strict fixtures/preflight |Binding; bootstrap not approved |Critical |
|T23 |Audit/monitoring/backup/release |Models/decisionrecords/genericwarnings |PARTIAL, operational acceptance absent |High |

## 28. Known Bugs

- Historical superuser runtime finding remains blocking until approved proof of safe cutover; current secret not inspected.
- Missing store/durable authority/exact ledger/principal binding are incomplete implementations, not fixed by this audit.
- Corrected historical risk defect: favorable tick rounding underestimated adverse loss. Preserve code/regression; no new risk defect demonstrated here.
- Corrected historical provider defects: division/rational/arraycodec/resource/text/NULL/Begin/lifecycle/typmod. Source corrections visible, no fresh algorithmic acceptance here.
- Corrected settlement replay used historical provenance/profile and separate budget; fixture fill identities fixed. Offline acceptance does not imply durable replay.
- UX limitation: cookie-presence home shell may remain signed-in visually after server expiration/revocation; protected API rejects, browser handling unverified.
- No new executable counterexample attempted. Do not present this static report as a fresh safety acceptance verdict.

## 29. Technical Debt

|Debt/source |Impact/resolution/dependency |
|---|---|
|Main decimalEF vs isolated exactprovider |Approved migration/integration needed; preserve compatibility/evidence |
|Legacy plan vs exact write-set |Define one transaction participant grammar before production store |
|Frozen PaperBalanceEntries |No writes; review dependencies before retirement, no deletion |
|Message display10digits |Presentation only; later exact/instrument display, no incidental Phase4change |
|ESLint9/plugins |Compatible approved migration, preserve lock/rules |
|Multiple historical current/latest blocks |Later authorized reconciliation; do not erase history |
|“Tomorrow” browser debt |No automatic date means passed; reapprove safe browser task |
|Two added API launch/IDE changes |Owner review/validation; don't overwrite |
|EF/driver-specific services |Pin versions and full boundary regression before upgrade |
|Synthetic capacity profiles |Physical/account-wide/provider-composite calibration missing |
|Offline/SELECT vs actual transactions |Committed failure/crash/concurrency acceptance required |
|C:artifact paths/old scripts |Separate backup; don't autorun scripts hardcoding old paths |
|Entity scaffolding/status strings |Review workflows/schema constraints at actual implementation |

## 30. Pending User Requirements

Mandatory backlog, not implementation authorization:

- Persistent deterministic paper accounts/orders/partialfills/SLTP/OCO/margin/fees/PNL/cancel/close; mandatory trusted risk and isolation/idempotency.
- Exact stored values/rational residual audit; admitted valid reducing close cannot fail solely due representation.
- Retained close resources, authenticated durable recovery/head/profile history, bounded verification/reconciliation across retries/concurrent workers/crashes.
- Restricted runtime and strict role separation; authenticated audited admin funding/deficit settlement.
- Browser auth checklist with trusted HTTPS/secure cookies/no permissive CORS workaround.
- Server-controlled frames, explicit age and fee/slippage/spec versions; invalid frame rejects Market, Limit waits; risk failure blocks remainder until explicit revalidation/cancel.
- Period loss limits, CrossMargin/stages, automatic SLTP defaults/updates, Stop/Play, canonical symbols/rounded-price revalidation.
- Signal ingestion/parser/subscription/edits, manual/automatic execution, real frontend/bot, verified live adapters and release operations.

New recommendations here are not invented historical approvals.

## 31. Outstanding Development Tasks

|Package |Dependencies |Measurable acceptance |
|---|---|---|
|Independent full provider audit |Stable current checkpoint/independent reviewer |Original counterexamples/budgets/lifecycle/native paths verified, scoped verdict with no unresolvedP1/P2 |
|Stage3B policy/design |Provider acceptance/D01–D12 |One approved lock/recovery/transaction contract, no autonomous commit |
|Owned offline participant contracts |Explicit implementation scope |Owner/purpose/version/receipt-first/CAS invariants, negative/replay/recovery tests |
|Exact ledger/schema design |Accepted exact/provider/reservation boundaries |46field compatibility, balancedcash/residual/seals, canonical cast guards, migration review |
|Runtime identity cutover |Separate permission/credential approval |No superuser/ownerSET paths, fail-closed startup, no secret output |
|Dedicated bootstrap |Approved revised schema/roles/migration |Exacttarget/history/owners/ACLs, development untouched |
|Persistent financial/reservation provider |Authorizedwritefixture |One financial+capacity commit, duplicate/recovery/fault/concurrency guarantees |
|Trusted paper orchestration |Store/market/risk/protection gates |Every fill validated, no reversal/duplicate/cross-user, atomicOCO |
|Reconciliation |Installed exacthistory/projections |Rebuild balances/margin/fees/PNL/deficits/residuals, detect missing/tampered state, no repair |
|Complete Phase5 acceptance |All above |Committed multi-user E2E/concurrent/crash evidence, independent review |
|Later product phases |Phase5 accepted/explicit approvals |Actual signal/execution/UI/bot/live/release deliverables |

## 32. Current Blockers

Priority0: no paper/live activation without accepted atomic/durable finance; historical superuser runtime must not be used.

Priority1: independent provider acceptance; unresolved financial/resource/lock policy; exact schema/posting/provider authority. Permission freeze prevents positive financial DBtests/bootstrap without new approval.

Priority2: independent backup/storage, deferred browser, trustedmarket/user-wide limits/emergencyhandling, stale status and added local profile modifications.

Observed C: free roughly5.96GiB, E:815.5GiB during audit; volatile, not a sizing proof. Preserve documented5GiB C:floor and explicit workload allowance. Recent matching Windows storage events since migration showed none at inspection, but prior badblocks remain. Stop on new CRC/I/O/badblock/disconnection; no disk repair authorized.

## 33. Unverified and Unrecoverable Information

- Missing MEE PersianDOCX, dates/revisions/replatform/rename decision. No trusted relationship established.
- Lost account conversations not included in supplied context; all older attachment contents/assistant answers not automatically recoverable. No invented UI preferences/endpoints.
- Exact original2f332a6commit/history; e4a52f8different reconstruction. History beyond9available commits not established.
- Remote freshness/push state; local origin refs not network proof.
- Current DBschema/roles/permissions/secret value; historical read-only evidence only.
- Exact persisted entity writes, ledger/transaction/CAS durability, cross-process authenticated replay/high-water.
- Physical resources/productionload/universal close proof/out-of-domain policy/sharedpool calibration.
- Browser/deploymentTLS/CSRF/origin behavior/mobile/a11y/Telegram/live APIs/release/restore.
- Origin/timing of2additional API launch/profile changes.
- Full final provider independent acceptance; latest docs explicitly pending.

### Inspection coverage

All247tracked/untracked project paths at audit start inventoried and SHA256-read, excluding ignored generated content. Examined solution/project references, packages/lock, entry/endpoints, frontend app/i18n/dictionary tests, domain/mappings, risk/matcher/actions/transaction, exact arithmetic/capacity/settlement/provider and test infrastructure. Every Phase5 Markdown report was indexed/status/headings/evidence surveyed; latest provider/settlement/recovery/schema/bootstrap/handoff received targeted deeper reading. Historical proofs/all test bodies/benchmark rows were NOT independently re-proved line by line. This handover does not replace focused safety audits.

No protected legacy repository or F: access. Frozen C:recovery sources not changed/deeply rescanned; their artifact paths are historical, not new hash proof. Generated caches/bin/obj/dependencies/large logs/PDBs excluded from deep inspection. No secrets/personal user records included. Gaps explicit, not silently counted complete.
## 34. Exact Continuation Point

1. Current project: TradeCore.NET/Next foundation/risk/messaging and isolated exact-financial safety work; not implemented MEE FastAPI dashboard/bot.
2. Current phase: Phase5, provider Stage3A.2.1 acceptance gate.
3. Most recent completed technical milestone: documented mandatory native typmod/provider revalidation,226unique read-only passes; earlier scoped accepted exact settlement/lifecycle/concurrency. Later operational tasks: Stage3B draft, verified relocation, no-deletion cleanup.
4. Most recent unfinished task: independent full-provider acceptance; Stage3B proposed, not implemented or authorized.
5. Latest user request before audit: controlled cleanup, completed with zero deletions/reclaimedbytes. Current request: handover only.
6. Remaining requirements: persistent paper engine and later signal/execution/dashboard/bot/live/release flows plus user-wide safety additions.
7. Phase5 complete? NO.
8. Ready for Phase6? NO; no implicit approval.
9. First safety issues: runtime identity, durable conservation/recovery, provider acceptance/exact schema, policies, storage/backup.
10. Preserve: corrected RiskCalculator, Phase4 boundaries, existing migrations/data/roles/secrets, accepted exact contracts except approved fixes, all uncommitted work and evidence.
11. Next logical task: genuinely independent final provider audit against verified current source, no writes; clarify MEE/TradeCore spec identity during review.
12. Before implementation: provider accepted, explicit Stage3B/policy scope, reviewed transaction/lock/recovery, storage/test budget. DBmutations require separate approvals.
13. Product readiness: complete Phase5 then sequentially approve Phases6–10 and deferred browser/security/operations.
14. Renewed confirmations: product/spec identity, D01–D12, runtime/provisioning authority, exact schema/bootstrap, positive-test setup, liveAPI discovery/activation, backup/storage.
15. Unrecoverable history/properties: section33; never invent absent conversations/DOCX/Gitidentity/unrun production tests.

## 35. Remaining Development Roadmap

Dependency sequence, recommendation NOT authorization:

```text
Safe checkpoint + independent source/evidence backup
 -> independent complete provider acceptance
 -> Stage3B policy/lock/transaction/recovery approval
 -> offline owned reservation/transaction-participant contracts
 -> exact posting/residual/schema design and migration review
 -> separately approved runtime identity/test roles/bootstrap
 -> persistent reservation + atomic financial provider
 -> committed PostgreSQL failure/concurrency/crash/reconciliation acceptance
 -> trusted risk/frame/protection/paper orchestration
 -> independent complete Phase5 end-to-end acceptance
 -> approved Phase6signals -> Phase7execution -> Phase8UI/Telegram
 -> approved Phase9live integration -> Phase10release
```

Required future PostgreSQL acceptance: committed opening/partial/full closes; fault after each order/fill/fee/margin/journal/residual/projection/receipt/outbox/capacity stage; inspect persisted all-or-none state; independent concurrent connections/processes; duplicate keys/exact replay/conflicting payload; duplicate fills/fees; cross-user denial; ledger/seal/sequence/balance/margin/PNL/deficit/residual reconciliation; precision extremes; crash before commit/after commit-before-ack; head rollback attempts; old-profile replay; fencing. Dedicated verified DB only, committed evidence retained, no destructive cleanup.

Each stage's exit condition is independently evidenced contract/financial invariants with exact test counts, reviewed blockers and explicit authorization to proceed. A passing test selection alone is not next-stage approval. Both developers remain sequential; no parallel modifications/new working copies implicitly authorized.

## 36. Prioritized Recommended Next Steps

1. Review this report and resolve product/spec precedence; do not rewrite from an unavailable DOCX.
2. Preserve current8modified/12untracked and historical C:evidence. Separately review2extra launch/profile changes. Approve a verified checkpoint/backup within space budget.
3. Assign independent provider review of actual current typmod code/tests/framework boundaries and retained evidence. Account for optionalcitext/unknownOID limitations; no self-approval.
4. Resolve Stage3B D01–D12 and one lock/transaction/recovery contract. Only then explicitly authorize first offline implementation slice.
5. Plan safe runtime cutover/exact ledger/bootstrap under permission freeze; don't start unsafe API or run old scripts.
6. With separate approvals, implement persistent reservation/controlledposting/atomicstore and real committed fault/recovery/concurrency tests.
7. Integrate trusted risk/market/protections only after guarantees pass; complete paper and deferred browser acceptance.
8. Later phases/live activation require explicit approvals. No implementation, commits, permissions, migrations or trading authorized by this report.

# MASTER CONTEXT FOR NEW CHATGPT

You are Technical Lead/Architect for **TradeCore** at E:\Development\TradeCore, main, HEAD e4a52f8c3658d695412f7fb11c3c91764a51df6e. User requested this under “MEE Trading Engine”, but recovered original specifies TradeCore.NET and Phase0–10. MEE PersianDOCX/FastAPI roadmap unavailable/conflicting. Clarify before renaming/replatforming. Do not restart/recreate completed work.

**Vision:** secure commercial multi-user linear-USDT futures; owned accounts/sources/subscriptions/risk/policies/orders/positions; authorized BotAPI/MTProto and signed webhooks; deterministic parser independent from MessageBuilder; user/channel risk/leverage and manual/automatic approval; paper default, explicit later live gates; Persian/English RTL/LTR; professional responsive fintech web/bot; auditable exact finance/reconciliation/encryptedcredentials.

**Stack:** SDK10.0.404/net10, ASP.NETIdentity/JWT/EF10.0.15, Npgsql10.0.4/PostgreSQL18.7 historically; Next16.4.6/React19.3.0/TS5.9.3/next-intl4.16.2/Tailwind4.3.3/ESLint9.39.5. Modular monolith/BackgroundService/Postgresoutbox. No Docker/Redis/RabbitMQ/software installs/unrelated upgrades without approval. Planned SignalR/Serilog/charts/form/state libraries are not implemented merely because listed.

**Workflow:** read AGENTS/status/roadmap/decisions/handoff; newest specific addenda outrank stale historical “current” blocks. Two developers sequentially share repo; role assigned by user; no author self-acceptance. Preserve modifications/untracked/evidence. Stop at review gates, no auto-commit/push/later phases. Never print/guess secrets/passwords, ask passwords in chat or bypass secure configuration. Dedicated User Secrets keys and no unsafe fallback.

**Completed scope:** foundation/health/EF; Identity/JWT/refresh/role/self/preference/localization; risk hypothetical preview with corrected conservative adverse tick rounding; independent localized MessageBuilder/DI/in-app outbox/leases/preferences/status. Phases0/1 historically complete. Phase2 code implemented, browser explicitly DEFERRED. Phase3 preview complete, Phase4 in-app complete, Telegram future.

**Current Phase5:** exchange contracts/pure matcher/order rules/action validator/legacy decimal plan guard/draftunapplied ledger; strict runner/read-onlyDbMigrator; isolated exact arithmetic/capacity/provider/settlement. NO production IExchangeAdapter/IPaperTransactionStore/durable reservation/replay provider/acceptedfinancialledger/executionorchestrator. Entity names are scaffolds, not signal/trading implementation.

**Math:** BigInteger price/quantity scale28,money112; Rational normalized positive denominator,zero0/1; invariant canonical strings/strictUTF8. Separate calculation/storage/display/tick/step. Quantum112 from4admitted scale28factors, not universal finite division. Rational weighted allocation/prefix/signedfloor with explicit residual/counterparty conserves admitted economics. Profiles/certificates/counters/evidence pinned/versioned; modeled cost not physical availability. Hash not authentication. Growth/profile change cannot drain existing close capacity.

**Acceptance:** Stage2.1 historical scoped offline APPROVE. ONE-WAY linear-USDT reduce-only settlement scoped historical ACCEPT inclreplay/fixture fixes; excludes activeprotections/pooledCrossMargin/persistentauthority/execution. AtomicBegin/arrayNULL/AsyncLocallifecycle technicalfollow-up accepted;26concurrency cases bring focused223. Dispose non-draining: prepaidwork may finish, nextreservation rejects, caller owns joining/reader/context lifetime. Do not add implicit cancellation/draining.

**Full provider still pending:** uncommitted native typmod grammar fix/tests. Retained Debug/Release units1228/0/0each; provider530overlap; native217+older9=226unique. Optionalcitext absent/unqualified, unknownOID delivery unverified,5ledgerexcluded. Historical tests, none rerun here. SELECT/materialization not durable entity/financialwrite proof. Exact SaveChanges/nonquery disabled. No Stage3B/Stage4 implementation from passing native results.

**Approved financial policy:** ONE-WAY V1; reducing/protective exits may exceed funds creating DeficitLiability; block new exposure until explicitly audited settlement; no silent funds. Trusted server deterministic frames/versionedfees/slippage/specs; explicitlyconfigured maxage; missingframe rejectsMarket/Limitwaits; risk revalidation failure blocks remainder until explicit action. No liveprices/endpoints invented.

**Unresolved:** Stage3B D01–D12 entryexpiry, partialcancel, protectedresources, out-of-domain prices/fees, emergencyexit, retryexhaustion, CrossMargin,HedgeMode,stages,periodloss,MasterStop/Play,recovery highwater. Margin/risk/logicalcapacity/retries/protectedresources distinct. Reservation writes participate in same financial transaction, no autonomous commit. Conflicting historical lockorders need one approval; draft Serializable/sharedauthorities→accounts→pools→positions→reservations→orders→protections NOTapproved.

**Security/DB:** historical DefaultConnection=postgres/superuser; don't start API with it. No current secret read here. Restricted runtime cutover/guard needs separate approval; owner/migrator/runtime/runner separate even under same-password preference. TestDBtradecore_paper_test,runnertradecore_paper_test_runner,keyPaperTradingTest;migratortradecore_paper_test_migrator,keyPaperTradingMigrator. Strict exacttarget/role/public/readonly/noelevatedattribute guards. Ledgerownertradecore_paper_ledger_owner lastdocumentedmissing. Permissionfreeze: no grants/roles/migrations. Threepaper migrations/unexecutedscripts remain decimal drafts; reconcile exactstorage first. ActorUUID not authenticated admin; functionEXECUTEungranted. Twolegacy postingcolumns frozen/retained. No destructiveDB operations.

**Storage/history:** activeE on formerlyfailingHDD by explicitriskacknowledgement; legacyE:\Projects\TradeCore andFprotected. C:\Projects\TradeCore frozen; priorityrecovery/C:concurrency evidence preserved. Original2f332a6not restored; e4a52f8transparentdifferent commit over32f2fb4. Never fabricate history/substituteorigin. Known danglingblob/Gitfsckpass not future diskhealth. Need independent backup/restore and>=5GiB C:floor/workloadbudget. No autoshutdown.

**Current before report:**8modifiedtracked(4docs,2APIprofiles,ExactProviderEncoding,sharedreader),12untracked providerreport/test/draft paths section23; this report only new file. No builds/tests/database/network/source changes here. Extra2profile changes beyond6/12checkpoint require separate review. Do not overwrite user work.

**Next:** review specdiscrepancy; independent fullprovider verdict; explicit Stage3B policy/design/implementation approval; offlineownedparticipantcontracts; exactposting/schema/securityreview; separatelyapprovedbootstrap and realPG persistenttransaction/failure/crashtests; trustedpaperintegration/Phase5acceptance. Then approvePhase6signals,7execution,8UI/bot,9live,10release. Losslimits/CrossMargin/stages/SLTPupdates/StopPlay/symbolnormalization/roundedprices remain backlog. No scope expansion.

Never invent missing conversations/DOCX/officialAPIs/currentsecrets/productiondurability/acceptance/unrunpasses/currentremote state or workingdashboard/bot. StateUNKNOWN/UNVERIFIED. Preserve RiskCalculator/Phase4 and wait for explicit next approval.

## Evidence Register and Inspection Map

Primary documents: AGENTS.md; docs/PROJECT_STATUS.md; ROADMAP.md; DECISIONS.md; ARCHITECTURE.md; DEVELOPER_HANDOFF.md; PHASE2_HTTPS_VERIFICATION.md; REPOSITORY_RECOVERY.md and inventory. Source anchors: API Program/IdentityEndpoints/RiskEndpoints/NotificationEndpoints; Application Risk/PositionActions/PaperTransaction/FinancialArithmetic; Infrastructure main context/precisionguard/PaperLedgerSql/ExactNumerics; Exchange contracts/matcher; Messaging; DbMigrator; test fixtures and listed suites.

The following Phase5 Markdown reports were inventoried and surveyed. Their historical status is not a new acceptance result; use newest addenda and the preceding detailed sections:
- `docs/PHASE5_ARITHMETIC_INDEPENDENT_VERIFICATION.md`
- `docs/PHASE5_EXACT_SETTLEMENT_CONTRACT.md`
- `docs/PHASE5_EXACT_SETTLEMENT_REPLAY_REMEDIATION.md`
- `docs/PHASE5_FINANCIAL_PRECISION_AUDIT.md`
- `docs/PHASE5_PAPER_LEDGER_SCHEMA_REVIEW.md`
- `docs/PHASE5_STAGE1_EXACT_ARITHMETIC.md`
- `docs/PHASE5_STAGE2_CAPACITY_SAFETY.md`
- `docs/PHASE5_STAGE21_CAPACITY_REMEDIATION.md`
- `docs/PHASE5_STAGE21_FINAL_INDEPENDENT_AUDIT.md`
- `docs/PHASE5_STAGE21_FINAL_REMEDIATION.md`
- `docs/PHASE5_STAGE21_INDEPENDENT_AUDIT.md`
- `docs/PHASE5_STAGE3A_EXACT_PROVIDER.md`
- `docs/PHASE5_STAGE3A_INDEPENDENT_AUDIT.md`
- `docs/PHASE5_STAGE3A1_INDEPENDENT_AUDIT.md`
- `docs/PHASE5_STAGE3A1_PROVIDER_REMEDIATION.md`
- `docs/PHASE5_STAGE3A2_INDEPENDENT_AUDIT.md`
- `docs/PHASE5_STAGE3A2_PROVIDER_REMEDIATION.md`
- `docs/PHASE5_STAGE3A21_CONCURRENCY_VALIDATION.md`
- `docs/PHASE5_STAGE3A21_FINAL_NATIVE_REVALIDATION.md`
- `docs/PHASE5_STAGE3A21_FINAL_PROVIDER_ACCEPTANCE_PLAN.md`
- `docs/PHASE5_STAGE3A21_FOLLOWUP_REMEDIATION.md`
- `docs/PHASE5_STAGE3A21_P3_LIFECYCLE_REMEDIATION.md`
- `docs/PHASE5_STAGE3A21_POSTGRESQL_VALIDATION.md`
- `docs/PHASE5_STAGE3A21_PROVIDER_REMEDIATION.md`
- `docs/PHASE5_STAGE3A21_TYPMOD_REMEDIATION.md`
- `docs/PHASE5_STAGE3B_ARCHITECTURE_DRAFT.md`
- `docs/PHASE5_TEST_DATABASE_BOOTSTRAP.md`
- `docs/PHASE5_TRANSACTION_ARCHITECTURE.md`

### Provider implementation details and final report verification

The exact context replaces EF mapping/query/model-cache services and wraps readers through an interceptor (`ExactFinancialDbContext.cs:15–24`). Model cache includes context type, pinned profile hash, array count policy and format(:33–40). Value converters store integral BigInteger NUMERIC components for semantic scale28/112; immutable canonical n/d constructor enforces whole rational pairs (`ExactFinancialMappings.cs:14–85`). Native parameters must carry BigInteger, not decimal/text fallback; array/range shapes explicitly guarded or rejected; untyped/scalar/non-query paths disabled (`ExactProviderCommandInterceptor.cs:15–95`). Framework-owned receipt allocation remains distinct from application prepayment and is not physically prevented by a logical meter. Current acceptance covers transport/query/materialization/change-tracking metadata, not durable updates or SaveChanges. Nullable price mapping preserves SQL null semantics; canonical NULL literal accounting is a separate four-byte output obligation. No production writer was installed.

Final static verification: all36numbered sections and MASTER CONTEXT present; all247pre-existing tracked/untracked project files retain their initial SHA256 values; only this report was added; HEAD/branch unchanged;8modifiedtracked/13untracked including this report;11solution projects and26project/linked-source references resolve inside active repository. Recent storage-event check again found no new matching errors since migration. No source/test/config/existing documentation changes, tests/builds/database/remote calls, commits or deletion. Historical acceptance remains as qualified above. Stop for manual review; this handover grants no next-stage authority.