# Project status

## Current phase
Phase 1 completed. Phase 2 has not started and requires user approval to begin.

## Completed work
- Created and reviewed initial persistence entities for the requested foundation tables. Tenant-owned relationships use composite user-scoped foreign keys where modeled; financial decimals have explicit precision. The entities are schema foundations, not complete trading, Identity, encryption, or authorization implementations.
- Installed the repository-local EF 10.0.15 tool. Replaced the unvalidated manual migration, which was never applied to the newly created database, with one EF-generated initial migration and snapshot. EF reports no pending model changes.
- Authenticated using the existing User Secrets `ConnectionStrings:DefaultConnection`, created `tradecore` with explicit user approval, confirmed `public` had no tables, reviewed the forward SQL, and applied the initial migration. The target has 20 application tables and one EF history table, with one recorded migration. A rolled-back database check rejected a cross-user subscription foreign key.
- Aligned the API configuration and example with the existing User Secrets key.

## In progress
No Phase 1 work in progress. ESLint 9 end-of-life is accepted as non-blocking technical debt.

## Pending work
- ESLint 9.39.5 is EOL and retained temporarily as non-blocking technical debt. Next.js and `eslint-config-next` are both 16.4.6; the lockfile and installed tree have `eslint-plugin-import` 2.32.0, `eslint-plugin-jsx-a11y` 6.10.2, and `eslint-plugin-react` 7.37.5. All three currently published latest releases exclude ESLint 10 in their peer ranges. Migrate after all three plugins support ESLint 10 and verify existing lint rules and functionality. No dependency changes were made.
- Phase 2 and later remain pending. Future phases must flesh out the provisional entities, Identity, ownership checks in application queries, credential encryption, risk policies, and execution behavior before use.

## Files changed
Domain entities, EF context and design-time factory, EF tool manifest, generated migration and snapshot, API connection key and example, persistence model test, and project documentation. The old un-applied manual migration was removed.

## Last build result
Backend restore and build passed with zero warnings and errors in the previous Phase 1 work. On the latest frontend assessment, `npm install`, `npx tsc --noEmit`, and `npm run build` passed; the dependency lockfile was preserved.

## Last test result
Backend tests previously passed: two unit tests and one health-check test. On the latest assessment, `npm run lint` passed and `npm ls` reported a valid ESLint dependency tree; `npm install` reported zero vulnerabilities. A separate PostgreSQL transaction test previously verified cross-user foreign-key rejection and rolled back its data. The generated migration was applied and its history verified.

## Known issues
ESLint 9 remains unsupported and is accepted as non-blocking technical debt. The foundation is not a deployable multi-user trading service; Identity, application-level authorization, secret encryption, and trading are not implemented. The migration design-time factory reads `TRADECORE_MIGRATION_CONNECTION` if supplied and otherwise uses a password-free design-only connection string.

## Exact next task
Await user approval before starting Phase 2. Revisit ESLint 10 when all three plugins declare compatibility; preserve and verify the existing rules.
