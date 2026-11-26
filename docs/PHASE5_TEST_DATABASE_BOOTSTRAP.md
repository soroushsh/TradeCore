# Phase 5 dedicated PostgreSQL test bootstrap — review only

**No database change is approved by this document.** Do not apply migrations, provision roles or run financial operations. Phase 5 is incomplete; browser authentication remains deferred. The last verified test-database state was empty, with no public EF history. Recheck before any future work.

**Credential-policy checkpoint:** local API `DefaultConnection` resolves from API User Secrets to the `postgres` superuser. Reusing this credential in application, migrator or runner settings is prohibited. No credentials have been copied, changed or printed. The unified-credential proposal below requires review; existing restricted tool/test credentials and identity checks remain unchanged. The current API setting is a blocking runtime security finding, not an approved runtime identity.

## Current blockers

- `TradeCore.DbMigrator` has its **own** .NET User Secrets ID and reads only `ConnectionStrings:PaperTradingMigrator` from that store. Its dedicated secret and live read-only preflight are now verified. The runner, API secrets, appsettings, environment connection strings and differently named migrator settings are not fallbacks. The older PowerShell scripts use the API project's separate secrets store and are not the dedicated tool; do not use them as a substitute.
- No approved migration-execution client exists yet. `TradeCore.DbMigrator` exposes only read-only `preflight`; the EF generator only generates SQL offline. Server-side SQL can verify database/session/current role, but cannot prove which client configuration key supplied the connection. A future reviewed migration launcher must load only the dedicated secret, reverify identity, protect credentials, require separate explicit approval and stop on any error. Do not run SQL scripts directly as a workaround.
- The proposed NOLOGIN ledger owner and its privileges are not provisioned. Role provisioning requires a distinct controlled non-superuser `CREATEROLE` principal and separate approval. That principal is not the migration client and cannot be replaced by a superuser.
- The ledger schema, administrator identity boundary, per-fill attribution, financial transaction store and real PostgreSQL financial tests remain unverified. Schema approval is not authorization to enable trading.

## Migration audit, chronological order

The first eight migrations are prerequisites for paper tables. Findings below concern `Up`; the older prerequisite `Down` methods contain destructive drops and must never be run on data. The paper migrations' `Down` methods fail closed. All migrations are non-idempotent as individual DDL/seed operations; use verified history and the correct reviewed stage, never replay or reset. The generated scripts wrap each stage in a transaction and contain no `DROP TABLE`, `DROP SCHEMA`, `TRUNCATE` or data deletion. Generated triggers contain `DELETE`/`TRUNCATE` keywords to prohibit operations, not to perform cleanup.

| Migration | Up review and dependency |
|---|---|
| `20261126002458_InitialFoundation` | Creates foundational domain tables and indexes. Empty database is supported. No existing users required. |
| `20261126003804_IdentityAndPreferences` | Adds preference timezone, Identity tables and indexes; seeds the fixed Admin and User **roles**, not users or passwords. Depends on foundation `Users`/preferences and can conflict with pre-existing schema/role IDs. |
| `20261126010906_RiskProfilesAndPolicies` | Adds risk and policy columns with defaults to foundation tables. Empty database is safe; applying to populated data assigns defaults that require separate review. |
| `20261126011030_RiskDecisions` | Creates risk decision records and indexes linked to existing domain/risk tables; no existing user rows required. |
| `20261126011711_RiskProfileConcurrency` | Adds risk-profile version with a default; populated records require separate review. |
| `20261126012057_SignalPolicyConcurrency` | Adds signal-policy version with a default; populated records require separate review. |
| `20261126012548_RiskProfileAccountScope` | Adds nullable account scope, index and composite account foreign key; invalid pre-existing references could fail validation. |
| `20261126013707_MessagingOutbox` | Adds notification columns and creates delivery/preferences tables and indexes; no existing user rows required for empty schema. |
| `20261126093721_PaperLedger` | Requires prior users and risk tables; checks a dedicated owner and rejects pre-existing paper relations before creating seven tables. No user records are required until account data is inserted. |
| `20261126104654_PaperDoubleEntryLedger` | Rejects existing paper activity, adds projection columns, journal/audit tables, checks, indexes and SQL-only triggers/functions. Creates no opening balances; admin audit references Identity users only when an action is later inserted. Trigger behavior is untested. |
| `20261126112351_PaperIntegrityConstraints` | Adds paper enum, position and journal checks. Existing incompatible data would make it fail; prior guard requires an empty paper history. |

The EF-generated migration bodies use unqualified names and have **no embedded database connection strings**. The reviewed test wrappers pin `public, pg_temp`, check schema ownership and deny untrusted CREATE, and check the relevant public history and FKs. This addresses schema resolution only when the wrappers are used; the design-time factory now requires an explicit override and no longer defaults to development. Direct EF updates bypass the wrappers and are **not an approved bootstrap route**. No `Up` migration in this chain drops a table/schema or deletes existing user data; constraints, indexes and defaulted columns can still block or alter interpretation of a populated schema, which the empty-schema precondition excludes.

## Role and permission boundary

| Role | Intended rights | Restrictions |
|---|---|---|
| `tradecore_paper_test_owner` | Existing NOLOGIN database/prerequisite owner; CREATE/USAGE in test `public`, owns prerequisite tables/history. | Never a runtime login. |
| `tradecore_paper_test_migrator` | Existing non-superuser login; may explicitly SET the prerequisite owner for stage 1 and, only after separately approved provisioning, the ledger owner for stage 2. | No superuser, CREATEDB, CREATEROLE, replication or BYPASSRLS; no runtime use. |
| `tradecore_paper_ledger_owner` | Proposed NOLOGIN paper table/function owner. Temporarily needs public USAGE/CREATE, REFERENCES on `Users(Id)`, `AspNetUsers(Id)`, `RiskDecisionRecords(UserId,Id)`, and SELECT/INSERT on public migration history. | Not provisioned. Never held by runner or application; no admin function grant to runtime. |
| `tradecore_paper_test_app` / `tradecore_paper_test_runner` | Existing NOLOGIN runtime role and restricted test login. Runner reads the separate `ConnectionStrings:PaperTradingTest` secret for tests. | No owner/migrator membership, schema CREATE, direct paper writes, privileged ledger calls or admin execution. |
| Controlled provisioning principal | Separate non-superuser CREATEROLE login with reviewed ability to SET prerequisite owner; needed by the proposed role script. | Does not perform migration or runtime work; provisioning remains unapproved. |

`PHASE5_LEDGER_ROLE_PROVISIONING.sql` requires PostgreSQL 16+ and exactly the eight prerequisite history rows first. Safe retries validate an existing compatible ledger role and repeat narrow grants **only before any paper objects exist**. Incompatible roles, memberships, defaults, cross-database dependencies or schema privileges abort rather than being repaired. It grants no runtime/admin function rights. The only proposed PUBLIC change is revoking future-function EXECUTE in this dedicated owner's database-wide defaults; unrelated defaults and existing grants remain untouched. The script has not been executed or PostgreSQL-tested. Defer all grants needed to execute the admin function until a principal-bound service is reviewed. Review temporary membership and CREATE/REFERENCES/history privileges after migration; never revoke or change unrelated grants automatically.

## Exact future order — each state-changing step requires approval

1. Review this document, the three SQL artifacts and the pending ledger blockers. Configure the dedicated migrator secret separately; never print its value. Recheck the SHA/content of reviewed artifacts and the target.
2. Configure the tool's dedicated secret as described below, then run `dotnet run --project src/TradeCore.DbMigrator -- preflight`. It connects only as the migrator and does not assume owner roles. It reports inaccessible migration history as a blocker, never changes permissions, and does not claim a PostgreSQL result until actually run. The separate SQL preflight is unexecuted and needs independent review. A successful preflight is not approval.
3. After explicit approval and a reviewed key-enforcing migration client, apply only `PHASE5_TEST_PREREQUISITES.sql` as the migrator with effective `tradecore_paper_test_owner`. Its transaction requires a truly empty `public` schema and inserts the eight EF history rows. Stop on any error; do not reset, retry blindly or delete partial data.
4. Rerun the read-only preflight. Review `PHASE5_LEDGER_ROLE_PROVISIONING.sql` and separately authorize its use by the controlled non-superuser provisioning principal. Do not proceed if the role, grants or schema ACLs differ from the reviewed plan.
5. Rerun preflight to verify prerequisite history and ledger-owner privileges. Only after separate approval and a reviewed key-enforcing migration client, apply `PHASE5_PAPER_LEDGER_MIGRATION.sql` as the migrator with effective `tradecore_paper_ledger_owner`. The three paper migrations share one transaction and abort on unexpected history/schema or invalid FK resolution.
6. Independently verify history, object ownership, constraints and runtime grants with safe read-only checks. Preserve committed evidence. Do not run positive financial tests until an authenticated, restricted setup/posting harness is separately reviewed and authorized.

Do not use `dotnet ef database update`, run any `Down`, drop/reset databases or schemas, or apply these scripts to `tradecore`. Preserve the corrected RiskCalculator and MessageBuilder; do not start Phase 6.

## Secure local configuration of the dedicated tool

The tool's secrets ID is `tradecore-db-migrator-08e98d12-86f8-402a-bfed-1f48295193fc`. On Windows, its User Secrets file is `%APPDATA%\Microsoft\UserSecrets\tradecore-db-migrator-08e98d12-86f8-402a-bfed-1f48295193fc\secrets.json`. Create the directory and edit that file privately with appropriate OS access controls; add only the key `ConnectionStrings:PaperTradingMigrator` with the existing migrator credentials for host `localhost`, port `5432`, database `tradecore_paper_test` and user `tradecore_paper_test_migrator`. Do not guess the password or place it in terminal history, command arguments, logs, appsettings or the repository. Do not print the secrets file or run a secrets-list command that displays its values. .NET User Secrets are local development storage, not encrypted production secret management.

After configuration, `dotnet run --project src/TradeCore.DbMigrator -- preflight` is read-only and reports database, login/effective role, schema inventory, history where readable, expected migrations, roles, permissions and a conservative readiness result. The server connection defaults to read-only transactions, and the command rejects unsafe identities or privileges. Only `preflight` is accepted; migration commands and automatic role creation are absent. The original diagnostic run verified identity and six individual catalog queries, returned exit 0 for the empty prerequisite stage, and reported the missing ledger owner. It skipped HistoryQuery because no migration-history relation exists. This is not authorization to apply a migration.

The former generic failure occurred at IdentityValidation: the tool wrongly treated the expected implicit `pg_database_owner` membership as an unrelated owner role. It now permits that system-role path only after checking the actual trusted database owner and MEMBER/SET membership. Failures print the exact stage, exception type, SQLSTATE when present and a fixed safe message; raw provider messages, details and connection strings are omitted. PostgreSQL grants and roles were not changed.

## Latest read-only role review

The dedicated migrator connection verified database/login/effective role and read-only public resolution. Current catalog findings:

| Principal | Actual attributes and rights |
|---|---|
| `tradecore_paper_test_owner` | NOLOGIN, INHERIT; no elevated flags. Owns test database, with public ownership through `pg_database_owner`; CONNECT/CREATE/TEMP and schema USAGE/CREATE. No parent roles. |
| `tradecore_paper_test_migrator` | LOGIN, NOINHERIT; no elevated flags. CONNECT and public USAGE; no direct database CREATE/TEMP or public CREATE. Membership in prerequisite owner: ADMIN=false, INHERIT=false, SET=true. |
| `tradecore_paper_test_app` | NOLOGIN, INHERIT; no elevated flags. Public USAGE; no CONNECT/CREATE/TEMP or schema CREATE. No owner/migrator membership. |
| `tradecore_paper_test_runner` | LOGIN, INHERIT; no elevated flags. CONNECT and public USAGE; no database CREATE/TEMP or schema CREATE. Membership in app: ADMIN=false, INHERIT=true, SET=false. |
| `tradecore_paper_ledger_owner` | Missing; SET membership, schema rights, REFERENCES/history rights and safe function defaults are therefore pending. |

Both existing direct memberships were granted by `postgres`; this audit authenticated only as the non-superuser migrator and did not exercise that grantor. Public has no untrusted CREATE. Zero public paper tables, sequences or paper functions exist, and history is absent. Empty catalogs cannot prove installed-object ownership, immutability or denied writes. No connection was made to `tradecore`.

There are **zero** non-superuser LOGIN/CREATEROLE candidates with SET access to the prerequisite owner. A controlled provisioning principal still needs separate selection, review and approval; do not create one automatically or use a superuser to run this script. Its required rights are LOGIN, NOINHERIT, CREATEROLE, no superuser/CREATEDB/replication/BYPASSRLS, test-database CONNECT, and prerequisite-owner membership ADMIN=false/INHERIT=false/SET=true. CREATEROLE is cluster-wide authority, not a database-scoped permission. The credential/execution mechanism for this separate principal has not been approved; the DbMigrator deliberately rejects its identity.

### Exact missing ledger permissions and provisioning plan

After the eight prerequisite migrations have been separately approved and applied, the proposed transaction will:

1. Verify target, session/effective provisioning identity, safe roles/schema, prerequisite owners and exact eight history rows. History is read with explicit SET prerequisite owner, without requiring inherited SELECT. Refuse already installed paper objects or incompatible existing ledger ownership/defaults/membership.
2. Create only the missing NOLOGIN/NOINHERIT ledger owner with all elevated flags disabled. PostgreSQL 16+ `createrole_self_grant='set'` produces two creator-membership records: bootstrap OID 10 grants ADMIN=true/INHERIT=false/SET=false, and the creator grants itself ADMIN=false/INHERIT=false/SET=true. Retry checks allow exactly those shapes rather than requiring ADMIN and SET on the same row. Retain and audit that trusted operational authority until separately reviewed deprovisioning. See [PostgreSQL role attributes](https://www.postgresql.org/docs/18/role-attributes.html) and [client defaults](https://www.postgresql.org/docs/18/runtime-config-client.html).
3. Grant ledger membership to the migrator with ADMIN=false, INHERIT=false, SET=true. Existing migrator/prerequisite and runner/app memberships stay unchanged.
4. As prerequisite owner, grant ledger owner public USAGE/CREATE; only `REFERENCES` on `Users(Id)`, `AspNetUsers(Id)`, `RiskDecisionRecords(UserId,Id)`; and SELECT/INSERT on `public.__EFMigrationsHistory`. No table-wide REFERENCES, GRANT OPTION, prerequisite DML, Identity SELECT or outbox INSERT.
5. As ledger owner, revoke PUBLIC EXECUTE from its future-function default **in this database**, with no `IN SCHEMA` clause: a schema-specific revoke cannot subtract PostgreSQL's global default. Existing functions/unrelated owners are unaffected. No sequence grants: all current paper IDs are GUIDs or non-generated values.
6. Verify resulting grants/isolation before COMMIT. Grant no paper-table rights, projection writes, arbitrary journal insertion or administrative function execution to app/runner/PUBLIC. Ownership of future paper tables and functions will result from the separately approved migration's SET ledger owner, not blanket ownership transfers.

Execution order remains: approve a controlled provisioning principal separately; read-only preflight; separately approved prerequisites through a reviewed key-enforcing launcher; read-only preflight; separately approved role script using the provisioner; read-only grant review; separately approved paper migration through that launcher; read-only ownership/ACL review. Runtime and administrator access require further reviewed application integration and authenticated ASP.NET Core principal binding. A supplied ActorId is not authentication. No execution client or permission grant is added by this review.

### Retry and rollback limits

The credential policy proposal below does not authorize this script or change its non-superuser-only guard. A separate manual DBA alternative would require its own reviewed artifact and explicit approval.

The script is transaction-wrapped; errors require ROLLBACK, never continued execution. Before COMMIT, role creation, membership/object grants and default-ACL changes roll back together. Safe sequential retries are supported only for this pre-paper stage and the same compatible authority; a concurrent creator may cause a duplicate-role error, which must abort and be inspected. After COMMIT there is **no automatic undo**. Roles are cluster-wide; memberships, grantors, default ACLs and dependencies require separate review and approval before any revocation/removal. PostgreSQL's bootstrap ADMIN grant cannot be changed/removed by the non-superuser creator; administrative cleanup requires a separately reviewed security-admin process. Revoking ADMIN can affect grants dependent on that grantor, including migrator membership; never auto-revoke it. See [PostgreSQL GRANT dependencies](https://www.postgresql.org/docs/18/sql-grant.html). Never use DROP OWNED, CASCADE, database/schema reset or evidence deletion. Once paper objects exist this provisioning script deliberately refuses replay. Post-deployment revocations must not silently cascade away dependent foreign keys; retain REFERENCES until their dependencies have been reviewed.

## Unified credentials: findings and implementation plan (not implemented)

### Verified configuration and privilege level

The local Development configuration was inspected without emitting any connection-string or password value. Appsettings contain no database setting; API User Secrets provide `ConnectionStrings:DefaultConnection`, and there is no override for that key in this shell's process environment. This is configuration inspection, not proof of a running API process's environment or command-line overrides. API `Program.cs` currently passes this setting directly to `UseNpgsql` without validating the database login's privilege level.

The configured default login is `postgres`. Through a **separate restricted migrator connection to `tradecore_paper_test` only**, `pg_roles` confirms LOGIN, SUPERUSER, CREATEDB, CREATEROLE, BYPASSRLS and replication are all enabled. `pg_database`/`has_database_privilege` report CONNECT/CREATE/TEMP on both named databases; it owns `tradecore` but does not own `tradecore_paper_test`. Superuser authority overrides ordinary permission boundaries. No connection was opened with that default credential, and no connection to `tradecore` was opened. Development table/schema ACLs were not inspected from another database; the superuser finding is sufficient to reject application use.

The dedicated migrator secret exists in DbMigrator's own store and the restricted runner has its own key. Their credentials are not unified with the default. No password was tested, generated, guessed, copied, changed, logged or placed in a SQL artifact. Do not start the API with the inspected superuser setting; a separately approved runtime-credential cutover and privilege guard are required. This review did not start/stop the API or change its secrets.

### Safe scope for credential consistency

A PostgreSQL login can use the same credential for runtime connections to multiple databases, with database-local object permissions. It cannot simultaneously serve as a strictly restricted runtime/runner and an owner-capable migrator. NOINHERIT and selecting a less privileged role do not remove a login's available SET ROLE paths. A compromised runtime connection could assume any owner role granted to its session identity; choosing another connection-string key or effective role is not a credential boundary.

Reusing the existing superuser password for a differently named non-superuser login would still expose a usable DBA secret to application code; do not do that. Different usernames with the same administrative password also fail this boundary. If no suitable existing non-administrative runtime credential is available, securely configure one through an approved local secret-management process, outside chat and shell history; do not invent a password in this task or reuse the DBA/migrator/runner secret. Selecting that credential remains a blocker.

Proposed architecture, requiring approval before configuration or grants:

| Connection / responsibility | Proposed authenticated identity | Privileges and boundary |
|---|---|---|
| API `ConnectionStrings:DefaultConnection`, database `tradecore` | Proposed non-superuser `tradecore_runtime`; not provisioned or approved | LOGIN/NOINHERIT; no SUPERUSER, CREATEDB, CREATEROLE, replication or BYPASSRLS. CONNECT, public USAGE and explicitly reviewed application operations only. No ownership or SET/member path to owner/migrator/admin roles. Development grants need a separate review; this task changes none. |
| Optional future `ConnectionStrings:PaperTradingRuntime`, database `tradecore_paper_test` | Same proposed runtime login/password as the API runtime | Same runtime responsibility across databases; no migrations, seeding, direct financial-table/projection writes or administrative execution. Not a test runner or a fallback key. No paper runtime access until principal-bound operation functions and ownership enforcement are implemented/reviewed. |
| DbMigrator `ConnectionStrings:PaperTradingMigrator` | Existing `tradecore_paper_test_migrator` | Separate existing credential; explicit SET-only migration-owner memberships. Dedicated User Secrets, exact test target and login checks, read-only preflight only. No API or runner use. |
| Test `ConnectionStrings:PaperTradingTest` | Existing `tradecore_paper_test_runner` | Separate existing credential; inherits only restricted app rights, no owner/migrator membership, CREATE or administrative access. Never receives the shared runtime/default credential. |
| Ledger object ownership | `tradecore_paper_ledger_owner` (missing) | NOLOGIN/NOINHERIT, owns paper tables/functions only; no elevated flags or runtime membership. |
| DBA/bootstrap | Existing DBA credential, manual operations only after separate approval | Never stored as an application runtime/migrator/runner identity. No approval for using it has been granted by this review. |

This partially satisfies the preference by sharing one **runtime** identity across databases while retaining distinct privileged and testing credentials. Literal unification of DefaultConnection, migrator and runner credentials conflicts with the required least-privilege separation and is not implemented. There are no unrestricted grants, automatic owner memberships or connection-key fallbacks.

### Exact SQL change manifest and provisioning alternatives

No SQL changes are executed or newly approved. `PHASE5_LEDGER_ROLE_PROVISIONING.sql` remains unchanged in this credential review and continues to reject superuser execution. Its complete preconditions, compatible-retry behavior, history/ownership checks and postconditions remain mandatory. The proposed ledger change set is exactly:

```sql
-- Review manifest only, not a standalone execution script.
-- Run only inside the separately approved target-guarded provisioning transaction.
CREATE ROLE tradecore_paper_ledger_owner NOLOGIN NOINHERIT NOSUPERUSER
  NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS;
GRANT tradecore_paper_ledger_owner TO tradecore_paper_test_migrator
  WITH ADMIN FALSE, INHERIT FALSE, SET TRUE;
-- As the existing prerequisite owner, in tradecore_paper_test only:
GRANT USAGE, CREATE ON SCHEMA public TO tradecore_paper_ledger_owner;
GRANT REFERENCES ("Id") ON public."Users" TO tradecore_paper_ledger_owner;
GRANT REFERENCES ("Id") ON public."AspNetUsers" TO tradecore_paper_ledger_owner;
GRANT REFERENCES ("UserId", "Id") ON public."RiskDecisionRecords" TO tradecore_paper_ledger_owner;
GRANT SELECT, INSERT ON public."__EFMigrationsHistory" TO tradecore_paper_ledger_owner;
-- As ledger owner; defaults for this owner in this database only:
ALTER DEFAULT PRIVILEGES FOR ROLE tradecore_paper_ledger_owner
  REVOKE EXECUTE ON FUNCTIONS FROM PUBLIC;
```

The real script creates the role only if absent, validates compatible existing state, and requires exactly the eight prerequisite migrations before any persistent change. It grants no sequence rights (none are required), runtime table/function privileges, admin execution, Identity SELECT or outbox INSERT. NOLOGIN ledger ownership results from the separately approved paper migration's effective role, not transfers of existing development objects. Neither runtime nor runner is added to any owner role.

Two provisioning choices need explicit selection before execution:

1. **Existing non-superuser proposal:** approve a controlled CREATEROLE LOGIN with SET prerequisite-owner authority. None currently exists. Creating/configuring such a login and its secret is a separate approved DBA action, not part of DbMigrator. Its creator ADMIN/self-SET grantor dependencies and rollback limits above apply. This does not justify sharing its credential with runtime or tests.
2. **Preferred one-time bootstrap alternative for review:** explicitly authorize a manual DBA session to create only the NOLOGIN ledger owner and the manifest's narrow migration grants in the test database, avoiding another permanent CREATEROLE login/password. Before use, prepare a **separate** DBA-only script that pins the verified expected DBA session identity, target database, public schema and ownership; retains all existing preconditions/postconditions; and refuses unexpected existing owner memberships. The current non-superuser script must not be weakened, bypassed or executed with `postgres`. Superuser-created roles do not need a non-superuser creator ADMIN/self-SET grant. This alternative is proposed, not an executable/approved artifact, and never places DBA credentials in DbMigrator or the API.

The proposed runtime login, permissions on existing API tables and authenticated administrative interface require their own reviewed SQL/configuration change set before implementation. No blanket application grants or password-bearing ALTER ROLE statements are proposed here. Administrative ActorId parameters remain audit values, not authenticated principals; administrative execution stays ungranted.

### Exact next execution order and approval gates

1. Review this credential trade-off and approve a non-superuser runtime identity/secure credential source and continued separate migrator/runner credentials. Do not copy the present DefaultConnection into another key. Keep application execution stopped against the unsafe setting. Runtime configuration/permission remediation is a separate approved change, including an API privilege guard before application work, not a modification of development data in this task.
2. Select the provisioning-authority option. If choosing manual DBA bootstrap, first prepare/review its separate target-guarded script and credential handling; do not run the existing non-superuser script under the DBA identity. No new login/password is needed for that manual alternative. No option is silently selected or authorized.
3. Re-run the existing read-only DbMigrator preflight from its own `ConnectionStrings:PaperTradingMigrator`. A reviewed migration execution client enforcing that key and target is still missing; implement/review it separately before applying anything. The tool must continue rejecting superuser, unexpected session/effective role and fallback settings.
4. After separate explicit migration approval, apply the eight prerequisites only to the verified empty test database under the existing migrator/effective prerequisite owner. Stop and inspect on any error; never reset. Re-run read-only preflight and review exact history/ownership.
5. After separate explicit provisioning approval, run only the selected reviewed provisioning artifact under its approved authority, verify role membership/defaults/schema/REFERENCES/history grants and preserve evidence. No runtime/admin grants. Re-run read-only preflight.
6. Only after a further paper-schema approval, apply the three paper migrations using the restricted migrator with effective ledger owner. Reverify role/database identity and artifact contents immediately before the operation. No migrations have execution approval now.
7. Verify installed object owners, function ACLs, runtime/runner denial and schema invariants. Separately review the principal-bound setup/posting harness, then run committed-state PostgreSQL financial/concurrency/rollback tests with independently verified restricted connections. No execution or Phase 6 until all Phase 5 acceptance criteria pass and the relevant work is approved.

Role, grant and default-ACL changes can roll back inside their uncommitted transaction. Once committed they require separately reviewed dependency-aware compensating changes; do not automatically remove roles, revoke privileges with cascading effects, reset schemas or delete evidence. A credential cutover also has an operational rollback: stop application use and restore only a previously approved **safe** runtime configuration, never the rejected superuser setting. No credential or development ownership/grant changes are authorized by this plan.

### Actual validation for this credential review

- Backend solution build: passed, zero warnings/errors.
- Unit tests: 117 passed; selected offline configuration/SQL-generation tests: 13 passed. These are not PostgreSQL financial tests.
- Read-only DbMigrator preflight: passed for the safe empty prerequisite stage; final ledger readiness=false, ledger owner missing, history absent. Exact migration/runner memberships remain as recorded above; zero eligible non-superuser provisioning logins.
- Additional real PostgreSQL catalog SELECT: verified default-login flags and both database privilege sets through the restricted migrator connection to the test database, after session/role/path/read-only checks. It did not authenticate as the default login or connect to development.
- History SELECT skipped because its relation is absent. Provisioning, migration execution, installed-ledger privilege-denial/trigger tests and financial/concurrency/rollback integration tests were not run: schema, trusted setup/posting and execution approvals are missing. No scripts, GRANT/REVOKE, financial operations or database changes were executed.
