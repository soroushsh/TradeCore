# TradeCore master development specification — source archive

Archived 2026-11-29 (Asia/Dubai). Source: "C:\Users\Tarahan\.codex\attachments\b4fe0baf-2c33-44cf-b5be-1b29e281b8a4\Pasted text.txt". Source SHA-256: B4CFBB010039580438D7058DEADA00BDF583206C8CA7D0EA12F3D7545629AD21.

Exact available original specification, preserved without rewriting. Subsequent approved requirements and isolated exact-arithmetic amendments are recorded in PRODUCT_REQUIREMENTS_ADDENDUM.md, DECISIONS.md and TRADECORE_HANDOVER_CODEX_02.md. Historical initial values do not override later explicit approvals. This archive creates no implementation or trading authorization.

<!-- BEGIN EXACT ORIGINAL ATTACHMENT -->

# TradeCore — Master Development Specification

Act as a Senior Software Architect, Senior .NET Developer and Senior Full-Stack Engineer.

Build a professional, modular, secure, multi-user cryptocurrency Futures Trading Platform named **TradeCore**.

This is a long-term commercial software project. Prioritize correctness, security, maintainability, extensibility and reliable trade execution.

Do not build everything in one attempt. Follow the development phases strictly.

---

# 1. FINAL TECHNOLOGY STACK

## Backend
- C#
- .NET 10
- ASP.NET Core 10 Web API
- Entity Framework Core 10
- PostgreSQL 18
- Npgsql
- ASP.NET Core Identity
- JWT Authentication
- SignalR
- FluentValidation
- Serilog

## Frontend
- Next.js App Router
- React
- TypeScript
- Tailwind CSS
- shadcn/ui
- next-intl
- TanStack Query
- Zustand (UI state only)
- React Hook Form
- Zod
- Lightweight Charts

## Background Processing
- .NET BackgroundService
- PostgreSQL-backed Outbox/Inbox
- PostgreSQL job persistence where needed

## Important Infrastructure Decision

Docker is NOT wanted at this stage.

Do not:
- Install Docker.
- Create Docker Compose configurations.
- Require Redis.
- Require RabbitMQ.
- Introduce infrastructure that requires containers.

Use the existing locally installed PostgreSQL 18 service.

Keep future infrastructure extensible, but do not implement unnecessary infrastructure now.

---

# 2. DEVELOPMENT ENVIRONMENT

The current Windows development environment has:

- .NET SDK 10.0.404
- .NET SDK 11.0.100
- Node.js 26.13.1
- npm 11.20.0
- Git 2.56.1
- PostgreSQL 18.7
- PostgreSQL running on localhost:5432

Create a root global.json to pin the SDK to .NET 10.0.404.

Use an appropriate rollForward policy that does not silently switch the project to .NET 11.

Verify that the installed Node.js version is supported by the selected stable Next.js version.

Do not install or update software without explicit user approval.

PostgreSQL connection requirements:

- Host: localhost
- Port: 5432
- Database: tradecore
- Credentials must come from secure local configuration.
- Never guess PostgreSQL passwords.
- Never modify or reinstall the existing PostgreSQL server.
- Never delete existing databases.

Use .NET User Secrets for local development where appropriate.

Add configuration examples without real passwords.

---

# 3. PROJECT STRUCTURE

Create the solution automatically.

The user has opened an empty project directory. Do not ask them to manually create Visual Studio projects.

Suggested structure:

TradeCore/
│
├── TradeCore.sln
├── global.json
├── AGENTS.md
│
├── docs/
│   ├── PROJECT_STATUS.md
│   ├── ARCHITECTURE.md
│   ├── DECISIONS.md
│   └── ROADMAP.md
│
├── src/
│   ├── TradeCore.Api/
│   ├── TradeCore.Domain/
│   ├── TradeCore.Application/
│   ├── TradeCore.Infrastructure/
│   ├── TradeCore.Worker/
│   ├── TradeCore.Contracts/
│   ├── TradeCore.Messaging/
│   ├── TradeCore.Localization/
│   ├── TradeCore.Telegram/
│   ├── TradeCore.Exchange.Abstractions/
│   ├── TradeCore.Exchange.LBank/
│   └── TradeCore.Exchange.Ourbit/
│
├── frontend/
│   └── tradecore-web/
│
└── tests/
    ├── TradeCore.UnitTests/
    └── TradeCore.IntegrationTests/

Use a modular monolith architecture.

Keep modules independent through well-defined interfaces.

Avoid unnecessary projects and abstractions.

Do not introduce microservices in V1.

Use clean dependency direction and SOLID principles.

---

# 4. MULTILINGUAL ARCHITECTURE

The entire application must support:

- Persian (fa-IR)
- English (en-US)

Backend:
- .NET localization.
- Resource files.
- Localized validation messages.
- Localized API errors.

Frontend:
- next-intl.
- Translation dictionaries.
- Persian RTL.
- English LTR.
- Language switching.
- Persistent user language preference.

Requirements:

- No hardcoded user-facing text.
- Correct localized dates and numbers.
- Correct currency and percentage formatting.
- RTL-compatible layouts using CSS logical properties.
- Localized notifications.
- Localized Telegram messages.
- Easy addition of future languages.

All source code identifiers, class names, methods and namespaces must use English.

---

# 5. MODULAR MESSAGEBUILDER

This is a critical architectural requirement.

Create a dedicated and independent Messaging module.

MessageBuilder must NOT depend on Telegram.

Core components:

- IMessageBuilder
- IMessageTemplateRenderer
- INotificationDispatcher
- INotificationChannel
- IMessageLocalizationService
- MessageTemplate
- MessageContext
- MessageResult
- MessageFormatter
- MessageAction
- MessageTemplateCatalog

Responsibilities:

1. Template selection.
2. Placeholder replacement.
3. Localization.
4. Formatting financial values.
5. Rendering notification content.
6. Dispatching notifications to channels.

Supported notification channels:

- Telegram
- In-app notifications
- Email in the future

Telegram-specific formatting, HTML escaping, message splitting and inline keyboard rendering must live inside the Telegram notification adapter.

Do not expose Telegram-specific types in the core Messaging module.

Create reusable localized templates:

- SignalReceived
- TradeOpened
- TradePartiallyFilled
- StopLossUpdated
- TakeProfitReached
- PositionClosed
- DailyLossLimitReached
- ExchangeDisconnected
- ExecutionFailed
- TradeRejected
- ManualConfirmationRequired

Support:

- Persian and English.
- Dynamic placeholders.
- Safe HTML escaping.
- Long-message splitting.
- Reusable templates.
- Notification preferences.
- Notification delivery status.
- Retry handling.
- In-app and Telegram delivery.

Never format notification messages directly inside controllers or trading services.

Keep incoming SignalParser completely separate from outgoing MessageBuilder.

---

# 6. MULTI-USER TRADING SYSTEM

The platform must support multiple independent users.

Each user can have:

- Multiple exchange accounts.
- Multiple signal sources.
- Multiple risk profiles.
- Different execution policies.
- Different leverage settings.
- Different trading preferences.
- Independent positions and orders.
- Independent performance reports.

No user must ever access another user's accounts, signals, orders, positions or private information.

Enforce ownership checks at the application and database query levels.

---

# 7. SIGNAL SOURCE MANAGEMENT

Support BOTH:

1. Telegram signal sources.
2. External API and Webhook signal sources.

Telegram integration:

- Telegram Bot API.
- Authorized MTProto user sessions.
- Channel subscriptions.
- Message ingestion.
- Edited messages.
- Signal updates.
- Signal cancellation.
- Duplicate detection.

Only access Telegram channels and accounts that the user is authorized to access.

Do not bypass Telegram access controls.

Webhook/API integration:

- Authenticated webhook endpoints.
- API-based signal ingestion.
- Request validation.
- Signature verification where applicable.
- Idempotency.
- Rate limiting.

Create a dedicated Signal Management module.

---

# 8. SIGNAL PARSER

Create an extensible SignalParser independent of MessageBuilder.

Extract and normalize:

- Symbol.
- Exchange.
- LONG / SHORT.
- Entry type.
- Entry price.
- Entry range.
- Stop loss.
- Take-profit targets.
- Risk percentage.
- Leverage.
- Margin mode.
- Additional channel instructions.

Support multiple message formats.

Preserve the original message separately from the normalized signal.

Use deterministic parsing first.

Unknown or ambiguous values must be flagged rather than guessed.

AI-based parsing may be added in the future, but AI output must pass deterministic validation before execution.

AI must never access exchange credentials or directly place orders.

---

# 9. USER AND CHANNEL TRADING POLICIES

This is a critical feature.

Every user must independently configure trading policies for each signal source.

Risk and leverage selection must be independent.

## Risk Policy

- USER_SETTINGS
- CHANNEL_SETTINGS

## Leverage Policy

- USER_SETTINGS
- CHANNEL_SETTINGS

## Execution Approval

- AUTOMATIC
- MANUAL_CONFIRMATION

Default configuration:

- Risk policy: USER_SETTINGS
- Leverage policy: USER_SETTINGS
- Execution approval: AUTOMATIC

Users can change these settings separately for every signal source.

Example:

A user can use:
- Their own risk with channel leverage.
- Channel risk with their own leverage.
- Their own risk and leverage.
- Channel risk and leverage.

Manual confirmation can be enabled independently.

## Missing Channel Values

Provide configurable fallback behavior:

- Use the user's configured value.
- Reject the signal.

## Channel Values Exceeding User Limits

Provide configurable behavior:

- REJECT
- CAP_TO_USER_MAXIMUM

Default to REJECT.

Never silently change requested trading parameters.

Every execution must store:

- Original channel risk.
- Original channel leverage.
- User-configured risk.
- User-configured leverage.
- Selected policies.
- Final applied risk.
- Final applied leverage.
- Rejection or adjustment reason.

User-level and system-level hard safety limits must always apply.

Channel instructions must never override those limits.

---

# 10. RISK MANAGEMENT ENGINE

Build an independent Risk Engine.

Support:

- Percentage-based risk.
- Fixed USDT risk.
- Custom risk per trade.
- Custom leverage.
- Maximum leverage.
- Maximum daily loss.
- Maximum open positions.
- Maximum total open risk.
- Margin mode.
- Fee estimation.
- Slippage estimation.
- Minimum quantity.
- Quantity step.
- Price tick.
- Contract multiplier.
- Stop-loss validation.
- Position sizing.

Financial calculations must use decimal in C#.

Never use float or double for financial calculations.

Use PostgreSQL NUMERIC with explicit precision and scale.

Risk calculations must consider:

- Entry price.
- Stop-loss distance.
- Contract specifications.
- Contract multiplier.
- Fees.
- Estimated slippage.
- Quantity rounding.
- Available balance.
- Margin requirements.

Important:

Leverage changes the required margin, not the monetary risk budget by itself.

Never silently increase user risk.

Create a dedicated risk preview API before enabling trade execution.

Add comprehensive unit tests for financial calculations.

---

# 11. EXCHANGE ARCHITECTURE

Create a common abstraction layer.

Project:

TradeCore.Exchange.Abstractions

Define interfaces for:

- GetBalance
- GetMarketPrice
- GetContractSpecifications
- SetLeverage
- SetMarginMode
- PlaceOrder
- GetOrder
- CancelOrder
- GetPositions
- PlaceStopLoss
- PlaceTakeProfit
- ClosePosition

Create independent adapters:

- TradeCore.Exchange.LBank
- TradeCore.Exchange.Ourbit

Support:

- Futures.
- LONG and SHORT.
- Market orders.
- Limit orders.
- Multiple accounts per user.
- API Key and Secret authentication.
- Official sub-account functionality where supported.

Never invent API endpoints or authentication methods.

Use official exchange documentation.

Create a capability matrix for each exchange.

If a capability cannot be verified, mark it unavailable.

Do not enable live trading until the required API operations have been tested.

---

# 12. EXECUTION ENGINE

Create an independent trade execution module.

Support:

- Automatic signal execution.
- Manual confirmation.
- Market and Limit entries.
- Multiple users.
- Partial fills.
- Multiple take-profit targets.
- Stop-loss management.
- Position updates.
- Order cancellation.
- Position closing.
- Exchange reconciliation.
- Retry handling.
- Emergency kill switch.

Implement:

- Order state machine.
- Position state machine.
- Idempotency keys.
- Duplicate execution prevention.
- PostgreSQL Outbox/Inbox.
- Reliable background processing.

Important safety rules:

- Never retry an UNKNOWN order without reconciliation.
- Never blindly duplicate an exchange request.
- Verify actual filled quantity.
- Verify protective stop-loss orders after execution.
- Handle exchange disconnections.
- Apply an emergency policy if protective orders fail.

Paper Trading must be the default mode.

Live Trading must be disabled by default.

Do not activate real orders during initial development.

---

# 13. SECURITY

Implement:

- ASP.NET Core Identity.
- JWT authentication.
- Secure refresh tokens.
- Role-based authorization.
- User data isolation.
- API rate limiting.
- Audit logging.
- Secure API credential storage.
- Secret redaction.
- Secure configuration.

Exchange API credentials must:

- Be encrypted at rest.
- Never appear in logs.
- Never be returned to frontend clients.
- Never have withdrawal permissions.
- Be decrypted only inside authorized backend execution services.

Use a secure key-management strategy.

Never hardcode credentials or passwords.

Add tests for cross-user access and authorization failures.

---

# 14. DATABASE DESIGN

Use PostgreSQL 18 and EF Core 10.

Use UUID identifiers.

Use UTC timestamps.

Use NUMERIC for financial fields.

Use JSONB only where flexible external payloads are appropriate.

Initial entities should include:

- Users
- Roles
- UserPreferences
- ExchangeAccounts
- RiskProfiles
- SignalSources
- SignalSubscriptions
- SignalMessages
- Signals
- SignalExecutionPolicies
- TradeExecutions
- Orders
- Fills
- Positions
- RiskSnapshots
- Notifications
- MessageTemplates
- AuditLogs
- InboxMessages
- OutboxMessages

Use:

- Foreign keys.
- Unique constraints.
- Appropriate indexes.
- Optimistic concurrency where needed.
- Idempotency constraints.
- Database migrations.

Never perform destructive database operations without explicit user approval.

---

# 15. API ARCHITECTURE

Use versioned API routes:

/api/v1/

Organize APIs by module:

- Authentication
- Users
- Preferences
- Exchange Accounts
- Risk Profiles
- Signal Sources
- Signals
- Execution Policies
- Orders
- Positions
- Notifications
- Reports
- Administration

Use:

- DTOs.
- FluentValidation.
- Consistent error responses.
- OpenAPI documentation.
- Pagination.
- Filtering.
- CancellationToken.
- Async/await.

Never expose internal domain entities directly through public APIs.

---

# 16. NEXT.JS FRONTEND

Use Next.js App Router and TypeScript.

Create a modular frontend architecture.

Main pages:

- Login / Register
- Dashboard
- Exchange Accounts
- Signal Sources
- Signal Settings
- Risk Management
- Active Positions
- Orders
- Trade History
- Performance Analytics
- Notifications
- User Settings
- Admin Dashboard

Design requirements:

- Professional fintech interface.
- Responsive layouts.
- Dark and light themes.
- Persian RTL.
- English LTR.
- Reusable components.
- Consistent design system.
- SignalR real-time updates.

Use TanStack Query for server state.

Use Zustand only for local UI state.

Do not perform financial calculations or exchange operations in the browser.

Treat financial API values as decimal strings and avoid JavaScript floating-point calculations for trading logic.

Keep all sensitive operations on the backend.

---

# 17. TESTING AND QUALITY

Create:

- Unit tests.
- Integration tests.
- API tests.
- Risk Engine tests.
- Localization tests.
- Messaging tests.
- User isolation tests.
- Execution lifecycle tests.
- Idempotency tests.

Run:

dotnet restore
dotnet build
dotnet test

For frontend:

npm install
npm run build

Run lint and type checking where configured.

Fix errors before moving to the next milestone.

Do not claim a test passed unless it was actually executed.

---

# 18. DEVELOPMENT PHASES

Implement the project in this exact order.

## Phase 0 — Environment
Verify installed tools and PostgreSQL connectivity.

Do not install anything without approval.

## Phase 1 — Foundation
- Create solution.
- Create backend projects.
- Create Next.js skeleton.
- Create global.json.
- Configure PostgreSQL.
- Configure EF Core.
- Create initial entities.
- Create initial migration.
- Configure health checks.
- Create AGENTS.md.
- Create project documentation.
- Create initial tests.

## Phase 2 — Identity and Localization
- Authentication.
- Authorization.
- User management.
- User preferences.
- Persian and English.
- RTL and LTR.

## Phase 3 — Risk Engine
- Custom risk profiles.
- User and channel risk policies.
- Leverage policies.
- Risk calculations.
- Risk preview API.
- Unit tests.

## Phase 4 — Messaging
- Modular MessageBuilder.
- Localization.
- Template renderer.
- Notification dispatcher.
- In-app notifications.
- Telegram notification provider interfaces.

## Phase 5 — Exchange Abstractions and Paper Trading
- Exchange interfaces.
- Contract specifications.
- Paper exchange.
- Order lifecycle.
- Position lifecycle.

## Phase 6 — Signal Management
- Telegram ingestion.
- Webhooks.
- Signal parser.
- Signal validation.
- Duplicate detection.
- Signal subscriptions.
- Channel policies.

## Phase 7 — Execution Engine
- Automatic execution.
- Manual confirmation.
- Order management.
- Partial fills.
- Reconciliation.
- Protective orders.
- Emergency handling.

## Phase 8 — Telegram and Frontend
- Telegram bot.
- Telegram notifications.
- Next.js dashboard.
- SignalR.
- User settings.

## Phase 9 — Live Exchange Integrations
- Verify official LBank Futures APIs.
- Verify official Ourbit Futures APIs.
- Implement verified operations.
- Run controlled integration tests.
- Enable live trading only after explicit approval.

## Phase 10 — Production Readiness
- Security review.
- Performance testing.
- Failure recovery.
- Monitoring.
- Backup strategy.
- Production configuration.

---

# 19. TOKEN EFFICIENCY AND SESSION RECOVERY

This project will be developed across multiple Codex sessions.

Token and usage efficiency are important.

Create and continuously maintain:

- AGENTS.md
- docs/PROJECT_STATUS.md
- docs/ROADMAP.md
- docs/DECISIONS.md
- docs/ARCHITECTURE.md

PROJECT_STATUS.md must always contain:

1. Current phase.
2. Completed work.
3. In-progress work.
4. Pending work.
5. Files changed.
6. Last build result.
7. Last test result.
8. Known issues.
9. Exact next task.

At the end of each milestone:

- Save all work to disk.
- Update PROJECT_STATUS.md.
- Update ROADMAP.md.
- Record important decisions.
- Run relevant tests.
- Leave the repository in a recoverable state.

If a usage limit or session interruption occurs:

- Do not restart completed work.
- Do not recreate existing projects.
- Do not regenerate completed files.
- Preserve all progress in the repository.
- Stop at a safe checkpoint whenever possible.

When a new session begins, read the status and continue from the exact last incomplete task.

Keep all chat responses concise.

Never print entire source files unless explicitly requested.

Do not create unnecessary documentation.

Do not spend tokens explaining code that is already documented.

---

# 20. FIRST EXECUTION INSTRUCTION

START NOW.

Perform Phase 0 and Phase 1 ONLY.

First inspect the existing empty repository.

Then:

1. Verify .NET 10 SDK.
2. Verify Node.js compatibility.
3. Verify Git.
4. Verify PostgreSQL connectivity.
5. Create global.json pinned to .NET 10.0.404.
6. Create TradeCore.sln.
7. Create the backend solution structure.
8. Create the Next.js frontend skeleton.
9. Configure PostgreSQL and EF Core.
10. Create initial entities and migration.
11. Create health checks.
12. Create initial tests.
13. Create AGENTS.md.
14. Create all required status and architecture documents.

IMPORTANT:

- No Docker.
- No Redis.
- No RabbitMQ.
- No live trading.
- No real exchange orders.
- No unnecessary dashboard implementation.
- No destructive database commands.
- No software installation without approval.
- If PostgreSQL credentials are unavailable, ask for them instead of guessing.
- Do not start Phase 2 automatically.

At completion, report only:

1. Created components.
2. Architecture decisions.
3. Build result.
4. Test result.
5. Missing dependencies or blockers.
6. Exact next task.

Project name: TradeCore.

Begin implementation now.

<!-- END EXACT ORIGINAL ATTACHMENT -->
