# Decisions

- Pin SDK 10.0.404 with latestPatch roll-forward, which cannot select .NET 11.
- Use the existing local PostgreSQL; never provision, delete, or migrate it automatically.
- Defer empty future module projects until their implementation phases.
- Replaced the un-applied manual migration with an EF-generated baseline and snapshot using a repository-local EF tool. The new, empty tradecore database was created and migrated with explicit user approval.
- Accept ESLint 9 end-of-life as non-blocking technical debt: ESLint 10 conflicts with the declared peer ranges of three bundled Next.js lint plugins. Retain the existing configuration and lockfile; migrate when all three plugins support ESLint 10, then verify that the existing rules and functionality are preserved.
- Use health endpoints for process liveness and database readiness separately.
