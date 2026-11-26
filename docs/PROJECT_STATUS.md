# Project status

## Current phase
Phase 2 real-browser verification is **DEFERRED**, not passed, by explicit user instruction. The Phase 3 tick-rounding fix and backend tests pass. Phase 5 remains stopped at its initial contracts/state-machine skeleton pending review.

## Completed work
- ASP.NET Core Identity registration, password policy and lockout, login, JWT authentication, refresh rotation and logout. Refresh tokens are hashed at rest, rotated with optimistic concurrency, and sent through HttpOnly cookies. Access tokens are checked against the active session and current account status and roles.
- User/Admin roles, authorization policies, self-owned profiles and preferences, and cross-user denial. Preferences include language and time zone.
- English and Persian resource-backed API errors; next-intl dictionaries, RTL/LTR, localized frontend navigation and authentication forms, language switcher, and persisted language preference synchronized to the signed-in account.
- Applied the reviewed, additive Identity migration to the existing local tradecore database. No initial migration was changed. Local JWT settings are in .NET User Secrets; no credentials are committed.
- Phase 3: decimal linear-USDT risk calculations, independent channel risk/leverage policies, user and system limits, account-scoped profiles, optimistic concurrency, localized hypothetical preview APIs and persisted decision audit records were implemented. Adverse tick rounding is now corrected; previews remain hypothetical and are not execution authorization.
- Phase 4: independent bilingual MessageBuilder, typed financial/time formatting and generic actions; durable transactional notification outbox, in-app channel, preferences, status, lease recovery, bounded retry and duplicate prevention. Telegram and email are not implemented.

## In progress
Phase 5 remains stopped after exchange abstraction contracts and order-state-machine scaffolding. No paper adapter or order execution has been enabled. Browser authentication verification is deferred by explicit user instruction; both browser-control runtimes failed to initialize. Manual steps are in `docs/PHASE2_HTTPS_VERIFICATION.md`.

## Pending work
- Wait for review before any Phase 5 work.
- Complete the deferred Phase 2 real-browser authentication checklist tomorrow; it has not passed.
- ESLint 9.39.5 remains accepted, non-blocking end-of-life technical debt; migrate when all three affected Next.js lint plugins support ESLint 10, retaining existing rules.

## Files changed
Phase 3 changed application risk models/calculator; API risk endpoints, validation, serialization and localization; domain and EF risk profiles/policies/decision records; tests, configuration example and documentation. Phase 4 added the messaging project and templates, outbox/channel infrastructure, notification APIs/worker, domain entities, tests and documentation. Phase 5 added exchange abstraction and paper project scaffolds, an order state machine and tests. Frontend dependencies and authentication/HTTPS/CORS/cookie security configuration were not changed.

## Database migrations
Five reviewed additive Phase 3 migrations and the additive Phase 4 MessagingOutbox migration were applied to verified `localhost:5432/tradecore`. PostgreSQL checks confirmed eight total migrations, numeric precision, the user-scoped account foreign key, notification idempotency index and JSONB storage. No tables or user data were deleted.

## Last build result
`dotnet build TradeCore.sln --no-restore` passed with zero warnings and errors. Frontend was not changed in this fix; its prior install, lint, typecheck and production build passed.

## Last test result
Latest `dotnet test TradeCore.sln --no-build --no-restore`: 58 unit and five integration tests passed. The API integration flow resolves the actual messaging builder, processes an in-app notification, verifies escaped JSON and ownership, and checks that each of the nine missing, malformed or invalid system limits produces HTTP 503. Risk regression tests cover both sides, tick and quantity boundaries, fees, multipliers and precision failures: the $100-budget example sizes 3.3 units with $99 loss, instead of the old 8.4 units and $252 adverse loss. Integration tests use isolated SQLite. Earlier TLS and authentication tests do not establish a real browser login flow.

## Known issues
- Full frontend-to-backend registration, login, cookie/session persistence, refresh, logout, and account-language synchronization have not been exercised in a real browser. A trusted .NET development certificate was configured for the current user, exported with its private key to an access-restricted local user directory, and used by both local services. See the manual verification checklist.
- Local .NET User Secrets are a development configuration mechanism, not encrypted production key storage. Provision production JWT configuration through an appropriate secret store. ESLint 9 remains EOL.
- Risk preview returns 503 until an administrator explicitly configures all `Risk:System` limits; no limits were guessed. Phase 5 must revalidate using trusted state and protect against concurrent exposure changes.
- Telegram and email channels are unavailable; no notification is sent to them. In-app clients must render plain-text content as text. External delivery requires an adapter with idempotency or reconciliation of unknown outcomes.
- Exchange credential encryption, risk and trading are later work; the platform is not production-ready.

## Exact next task
Wait for review. Complete the deferred Phase 2 browser checklist. Do not resume Phase 5 without approval.
