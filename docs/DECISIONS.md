# Decisions

- Pin SDK 10.0.404 with latestPatch roll-forward, which cannot select .NET 11.
- Use the existing local PostgreSQL; never provision, delete, or migrate it automatically.
- Defer empty future module projects until their implementation phases.
- Replaced the un-applied manual migration with an EF-generated baseline and snapshot using a repository-local EF tool. The new, empty tradecore database was created and migrated with explicit user approval.
- Accept ESLint 9 end-of-life as non-blocking technical debt: ESLint 10 conflicts with the declared peer ranges of three bundled Next.js lint plugins. Retain the existing configuration and lockfile; migrate when all three plugins support ESLint 10, then verify that the existing rules and functionality are preserved.
- Use health endpoints for process liveness and database readiness separately.
- Keep existing domain user IDs and attach ASP.NET Core Identity through a one-to-one foreign key. The additive Phase 2 migration leaves the original migration intact.
- Store refresh-token hashes, rotate them with optimistic concurrency, and associate access tokens with an active refresh session. Recheck account status and roles on authenticated requests. Refresh cookies are HttpOnly, Secure and SameSite Strict at the API.
- Keep JWT configuration in secure configuration; local development uses User Secrets. The Next.js server holds session cookies as HttpOnly and synchronizes the signed-in user's language preference through the API. Set `TRADECORE_API_URL` to a trusted HTTPS backend when the default local endpoint is unsuitable.
