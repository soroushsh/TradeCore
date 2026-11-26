# Project status

## Current phase
Phase 2 implemented; browser end-to-end verification is pending. Phase 3 has not started.

## Completed work
- ASP.NET Core Identity registration, password policy and lockout, login, JWT authentication, refresh rotation and logout. Refresh tokens are hashed at rest, rotated with optimistic concurrency, and sent through HttpOnly cookies. Access tokens are checked against the active session and current account status and roles.
- User/Admin roles, authorization policies, self-owned profiles and preferences, and cross-user denial. Preferences include language and time zone.
- English and Persian resource-backed API errors; next-intl dictionaries, RTL/LTR, localized frontend navigation and authentication forms, language switcher, and persisted language preference synchronized to the signed-in account.
- Applied the reviewed, additive Identity migration to the existing local tradecore database. No initial migration was changed. Local JWT settings are in .NET User Secrets; no credentials are committed.

## In progress
Browser authentication verification remains in progress. Computer-use and browser-control runtimes both failed to initialize with a kernel-assets path error. Exact manual steps are in `docs/PHASE2_HTTPS_VERIFICATION.md`.

## Pending work
- Phase 3 and later remain pending. Do not start Phase 3 automatically.
- ESLint 9.39.5 remains accepted, non-blocking end-of-life technical debt; migrate when all three affected Next.js lint plugins support ESLint 10, retaining existing rules.

## Files changed
API authentication/localization and configuration example; Identity persistence models, additive migration and snapshot; frontend localization, session actions, forms and translations; integration and localization tests; project documentation. The latest verification added cookie-attribute assertions and `docs/PHASE2_HTTPS_VERIFICATION.md`.

## Last build result
`dotnet restore` and `dotnet build` passed with zero warnings and errors. `npm install`, lint, `npx tsc --noEmit`, and production build passed. npm reported no vulnerabilities and warned that two dependency install scripts were not approved; the build passed without approving them.

## Last test result
`dotnet test`: two unit and two integration tests passed. The Identity flow test uses isolated in-memory SQLite and covers registration, password rejection, login, invalid credentials, refresh rotation/replay, logout, token expiry, role authorization, ownership, Persian/English messages, and API refresh-cookie security attributes. Frontend translation-key parity test passed previously. Node TLS checks with certificate verification enabled returned HTTPS 200 for the frontend and backend readiness, and 401 for an unauthenticated profile request. An untrusted cross-origin preflight received no allow-origin header. These checks do not establish a real browser login flow.

## Known issues
- Full frontend-to-backend registration, login, cookie/session persistence, refresh, logout, and account-language synchronization have not been exercised in a real browser. A trusted .NET development certificate was configured for the current user, exported with its private key to an access-restricted local user directory, and used by both local services. See the manual verification checklist.
- Local .NET User Secrets are a development configuration mechanism, not encrypted production key storage. Provision production JWT configuration through an appropriate secret store. ESLint 9 remains EOL.
- Exchange credential encryption, risk and trading are later work; the platform is not production-ready.

## Exact next task
Complete and record the manual browser checks in `docs/PHASE2_HTTPS_VERIFICATION.md`; do not start Phase 3 until verification is complete. Review production key management and security before deployment.
