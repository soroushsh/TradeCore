# Stage 3A.2.1 restricted PostgreSQL validation — stopped at required failure

## Current addendum — final native revalidation passed, 2026-11-28

The original stopped run below remains immutable failure evidence. Following separately approved remediation and fresh read-only validation, unchanged original padding now **1/0/0**, new native typmod **18/0/0**, full core **217/0/0**, older read-only controls **9/0/0**, identity **1/0/0**. All 199 prior core names and runtime IDs retained; 226 unique current passing cases. Actual metadata character(16), 16 characters/19 bytes, matches unchanged assertions. Original P2 rejection resolves in native execution; no new P0/P1/P2 demonstrated in scope.

Fresh exact restricted runner/security preflight passed PostgreSQL 18.7, public/public,pg_temp, UTF8/read-only and no prohibited attributes/grants/ownership/memberships. Executing EF 10.0.15/Npgsql EF+ADO 10.0.4. All current sources and Release pairs matched the offline checkpoint; no code/test/config changes, solution build or unit rerun. Catalog qualification finds zero citext extension/type, optional test NOT RUN/unqualified. Native unknown-OID still unverified; five ledger tests excluded. No public paper/numeric tables/history installed, so catalog passes do not prove persistence or ledger constraints.

See **PHASE5_STAGE3A21_FINAL_NATIVE_REVALIDATION.md** and **bin/FinalNativeRevalidation-20261128T191256Z-943e5b28** for fresh TRXs/identities/SQL/resource/security/native/citext/source/symbol/storage/closure evidence. Original failed directory's 80 artifact hashes verified unchanged. Next requires manual approval for independent final provider review. Stage 3A.2.1 acceptance PENDING, Phase 5 incomplete; no database/security/credential/dependency changes, later-stage or trading authorization.


## Addendum — offline typmod remediation, 2026-11-28; NO fresh PostgreSQL execution

The original failure and results below are immutable historical evidence. Under subsequent remediation-only approval, ExactProviderEncoding.cs now recognizes narrowly bounded canonical character(n)/character varying(n), retaining the existing bare allowlist and scope/metadata/UTF8/wire-byte/atomic reservation boundaries. No original native test was changed. Installed Npgsql formatting verified offline; no server connection was opened.

Two synthetic original-metadata controls failed before the fix and pass afterwards. Fresh unit evidence: new 109/0/0; provider 530/0/0; complete Debug/Release each 1,228/0/0 (all prior 1,119 identities retained), clean solution builds. Eighteen native typmod SELECT cases compiled/discovered only; current integration catalog 257/core 217/new acceptance 75. These offline results **do not change the original 198-pass/1-fail native verdict** or prove native fix acceptance. Prior 80 PG artifacts/hashes remain unchanged; no fresh skips, old-nine or citext result.

See PHASE5_STAGE3A21_TYPMOD_REMEDIATION.md for implementation/source/test details, grammar bounds, new evidence root bin/TypmodRemediation-20261128T185115Z-bcc7dfa4, exact revised future commands/exclusions and storage findings. Next requires separately approved restricted security/native revalidation followed by independent review. Five installed-ledger cases stay excluded, optional citext and unknown-OID remain unqualified. Complete Stage 3A.2.1 PENDING / Phase 5 incomplete; no database/permission/configuration/credential changes, later-stage or trading authorization.


2026-11-28, Asia/Dubai. **Complete provider acceptance BLOCKED: one P2 compatibility finding. No self-acceptance of Stage 3A.2.1 or Phase 5.** All application/test code, configuration, permissions and credentials remain unchanged. Stop for manual remediation authorization and subsequent independent review.

## Checkpoint and evidence integrity

Permanent repository `C:\Projects\TradeCore`, branch main, HEAD **e4a52f8c3658d695412f7fb11c3c91764a51df6e**. Incoming five tracked modifications/six untracked paths exactly matched the recorded checkpoint. All **241** source/document/configuration file SHA-256 values matched `bin/ProviderOffline-20261128T175936Z-e8a5fbaa/source-after.csv`. All **11 Release DLL/PDB pairs** matched the offline symbol/assembly hashes before execution. The prior offline run verified PE CodeView linkage and physical PDB source hashes; its evidence is preserved, not rerun or presented as new validation.

No builds of the solution, offline tests, GitHub authentication attempts, credential listing or repair were performed. Historical offline results remain 1,119 passing units per Debug/Release suite, provider 421, new offline eight, clean final builds. Remote authentication limitation remains historical; this assignment did not retry it. Developers remain sequential on C:. No other build/test process was observed at entry.

New evidence root: **`bin/ProviderReadOnly-20261128T183358Z-e215a82a`**. Preserve original TRXs, all logs, safe SQL/metadata, per-case identities, resource output, diagnostic helper sources/binaries, source manifests, assembly identities, final summary and SHA-256 evidence manifest. No deletion of recovery or validation evidence; C: remained above 5 GiB.

## Actual security and identity preflight

The exact existing method `PaperTestIdentityTests.DedicatedRunnerPassesReadOnlyIdentityVerification` passed before any provider selection. An additional independent read-only metadata query, using the same compiled **PaperTestConnection** guard and approved configuration path, then passed all checks in an explicit read-only transaction.

| Property | Actual verified value |
|---|---|
| Config path | Existing User Secrets `ConnectionStrings:PaperTradingTest`, consumed only inside the guard |
| Host / port | localhost / 5432 (guard rejects anything else before opening) |
| Database | tradecore_paper_test |
| Session / effective identity | tradecore_paper_test_runner / tradecore_paper_test_runner |
| PostgreSQL | **18.7**, server_version_num **180007** |
| Server / client encoding | UTF8 / UTF8 |
| Default transaction read-only / explicit transaction read-only | on / on |
| Schema / pinned search path | public / public,pg_temp |
| CONNECT | true |
| Superuser, CREATEDB, CREATEROLE, REPLICATION, BYPASSRLS | all false |
| Database CREATE, TEMP, non-system-schema CREATE | all false |
| Unauthorized table/function/schema ownership | false |
| Privileged owner/migrator/administrative membership | false |
| Destructive evidence DELETE/TRUNCATE privileges | false |
| Migration table TRIGGER/REFERENCES privileges | false |

The existing guard also enforces unpooled/nonmultiplexed, non-enlisted connections, sanitized errors and no arbitrary startup options. The diagnostic checks additionally reject dangerous built-in role memberships. No role/grant/configuration was modified. Credential contents were never displayed, manually inspected or exported.

Standalone PowerShell hosting initially could not load/initialize the application configuration dependencies; these diagnostic attempts stopped before opening their connection. This was an evidence-tool hosting problem, not a failed runner identity test or database permission change. Retained sanitized diagnostics show missing-assembly/configuration-host failures, not secrets. A small evidence-only console probe was compiled using installed SDK/reference assemblies and run with the **existing integration runtimeconfig/deps**; it invokes the existing guard by reflection. This resolved hosting and verified the full metadata preflight. No production/test file or dependency changed. All its SQL is saved as `security-preflight.sql`; it consists solely of reviewed pg_catalog/current-setting/privilege SELECTs. Its read-only transaction was rolled back/disposed, not used for financial operations.

Actual loaded binary metadata: **EF Core 10.0.15.0**, **Npgsql EF 10.0.4.0**, **Npgsql ADO.NET 10.0.4.0**, with hashes in `provider-versions.jsonl`. Existing installed SDK 10.0.404 was used for the diagnostic only; no restore/install or solution recompilation.

## Fresh executed results

Counts come from actual per-result TRX rows. Exclusions are selection omissions relative to the discovered 239-case integration catalog, not skipped tests.

| Selection | Passed | Failed | Skipped | Excluded |
|---|---:|---:|---:|---:|
| Mandatory runner identity | 1 | 0 | 0 | 238 |
| Existing core | **142** | **0** | **0** | 97 |
| New core | **56** | **1** | **0** | 182 |
| Combined unique core | **198** | **1** | **0** | 40 |

Combined core is 199 unique cases, with no repeated names/IDs across the two selections. Including the separately executed identity gives 200 unique executed cases (199 passed, one failed); it is not an additional core provider case. Do not add overlapping historical/offline results or future controls.

| Core class | Passed | Failed |
|---|---:|---:|
| ExactNumericPostgresTests | 30 | 0 |
| ExactProviderRemediationPostgresTests | 78 | 0 |
| ExactProviderArrayCodecPostgresTests | 21 | 0 |
| ExactProviderTextNullPostgresTests | 13 | 0 |
| ExactProviderNativeTextAcceptanceTests | 25 | **1** |
| ExactProviderReaderLifecycleAcceptanceTests | **10** | 0 |
| ExactProviderAdditionalAcceptanceTests | **21** | 0 |

All 142 historical existing-core names **and runtime test IDs** are preserved in the fresh existing-core TRX. The prior 25 CLI display truncation/Unicode discrepancies are now superseded by actual runtime identity matching for that executed selection, with zero missing identities. Full catalogs are in `*-identities.csv`.

The runner script stopped after the failed 57-case selection. **Nine-control selection NOT RUN**; its identity case already passed separately, eight remaining control cases unexecuted. **Optional citext qualification/catalog gate and test NOT RUN** because the prerequisite core gate failed. Availability is unknown/unqualified here, not absent or passed. **All five installed-ledger tests excluded and unexecuted**; no fresh skip result is claimed. No unrestricted integration suite was invoked.

## PG-F1 — new P2: valid bounded text types rejected by display-name equality

Failing test: `TradeCore.IntegrationTests.ExactProviderNativeTextAcceptanceTests.FixedCharacterPaddingIsServerSemanticsNotProviderTruncation`.

Source: `tests/TradeCore.IntegrationTests/ExactProviderNativeTextAcceptanceTests.cs:97-104`. Actual exception: `NotSupportedException: Exact text reads require a plain UTF-8 text field.` Rejection at **`src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs:48-49`**, reached through `ExactProviderDataReader.GetString:73`. Full stack/ID retained in `new-57.trx` and `failures.json`.

The production reader compares Npgsql **display names** against exact bare strings (`character`, `character varying`, etc.). A native type's length modifier changes its display name. This rejects an ordinary bounded member of the intended text family before wire-length lookup/decoding.

Minimal original test expression, parameter v = synthetic `éیک`:

```sql
SELECT @v::pg_catalog.bpchar(16)
```

A narrowly scoped diagnostic reproduced the native metadata after the failure; it did not rerun tests or advance later gates. Same approved guard, fixed read-only SELECT, no writable objects:

```sql
SELECT 'éیک'::pg_catalog.bpchar(16),
       'éیک'::pg_catalog.bpchar,
       'éیک'::pg_catalog.varchar(16)
```

| Expression | Actual Npgsql type name | CLR | Wire bytes | Native character count |
|---|---|---|---:|---:|
| bpchar(16) | **character(16)** | System.String | **19** | **16**, including 13 padding spaces |
| unbounded bpchar | character | System.String | 6 | 3 |
| varchar(16) | **character varying(16)** | System.String | 6 | 3 |

The failing fixture's `value.PadRight(16)` agrees exactly with the observed server padding. This is **not an incorrect padding oracle, invalid SQL, missing permission, encoding mismatch or numeric precision loss**. It is a fail-closed provider compatibility/capability gap in typmod-qualified text recognition. There is no demonstrated P0/P1, silent rounding, unsafe payload decode or financial execution. The same current name guard would reject the observed varchar(16) name; that conclusion is source analysis plus actual metadata, not an additional executed test. No unsupported native type should be accepted as a workaround.

**Smallest safe remediation proposal (requires new approval):** identify the already-allowed native base type without relying on a typmod-bearing display name, or narrowly validate the known PostgreSQL character/varchar length-modifier grammar. Do not use unrestricted StartsWith, remove the type guard, hard-code length 16 or expand to unrelated types. Preserve scope-before-metadata and FixedCost-before-type handling, atomic codec prepayment, UTF8 checks, wire-length bounds, exact decoding and immutable resource accounting. Add bounded/unbounded character/varchar cases with UTF8, padding, empty/NULL, quota boundaries and rejection of malformed/unsupported suffixes. Keep the current failing test and assertions. If the intended contract deliberately excludes typmods, that capability restriction and test-contract conflict require explicit review; do not silently weaken the test to declare complete native text support.

This P2 **blocks complete Stage 3A.2.1 acceptance** until an approved remediation/design decision, revalidation and independent review. No code fix was performed.

## Verified native, numeric, lifecycle and resource scope

- Existing 142 cases pass against actual PostgreSQL: arbitrary signed integers beyond CLR decimal, scale-28/112 unit semantics, canonical rational pairs, `pg_catalog.div` truncation, exact parameterized native NUMERIC, bounded arrays/codecs, text and ordinary/embedded scalar NULL accounting. Passing tests retain their actual SQL and synthetic value/type evidence; they are not table persistence tests.
- New negative-zero sync/async materialization, generated array NULL paths, nullable numeric projection and mixed scalar/array quota boundaries all passed (21 additional cases). Canonical application `-0` rejection remains distinct from server value normalization.
- Native unbounded varchar/bpchar/name value/NULL/UTF8 and exact/short/spare byte boundaries passed. Unsupported jsonb/uuid/bytea string reads rejected before payload, as expected. Bounded bpchar(16) did not qualify; bounded varchar remains a demonstrated metadata concern, not a passed path.
- Top-level unknown literal resolved to text and passed its explicit assertion. **Actual unknown-OID delivery is NOT verified.** Optional citext is unqualified/unexecuted; no extension was installed or queried after the failed gate.
- All ten actual-driver lifecycle cases passed: independent connection/context/reader ownership and budgets, shared arena contention, forced Reserve/Dispose ordering, prepaid primitive completion after non-draining disposal, second-reservation rejection, parent cleanup, successor authority, profile mismatch and pre-cancelled getter recovery. These are deterministic process-local compositions, not cross-process/durable reservations or active-network cancellation guarantees.
- Complete logical resource records are asserted; per-case SQL/output is retained in `*-sql-resource-output.txt` and TRXs. Zero-cost rejected reservations, single payload winner and retained successor accounting are logical budget facts, not measured physical memory or end-to-end production capacity guarantees.

## Side-effect safety, closure and remaining work

All executed statements are reviewed fixed/parameterized SELECTs and catalog/current-setting/type/privilege expressions, plus read-only transaction control. No DDL/DML, SaveChanges, migration, schema initialization, temporary table, sequence mutation, admin/financial function, permission/role change, extension installation, persistent setting or development-database connection. The separate native typmod diagnostic reads only synthetic constants through the existing guard. No credentials exported, no postgres/migrator/owner identity used.

All connections/readers are owned by using/await using/finally scopes. Diagnostic transactions were disposed/rolled back; diagnostics dispose the guard-created connection/configuration. Test processes have exited and no task build/test/diagnostic subprocess remains. Pooling is disabled by the guard. No repair, cleanup, commit/push, E:/F:, execution/trading or shutdown.

Next: obtain explicit narrowly scoped P2 remediation approval; preserve this failure; build/offline regression and fresh security/core validation after an approved fix; only then run nine older controls and qualify optional citext as separately authorized. Request independent review after all required gates pass. Runtime API identity security, deferred browser verification, provider-inclusive capacity, authenticated durable reservations/receipts, financial ledger/store/rollback/reconciliation and independent evidence backup remain unresolved project gates. No Stage 3B/4/6 or Phase 5 completion.

## Exact Git working-tree inventory after documentation

Modified tracked (5): `docs/DECISIONS.md`, `docs/DEVELOPER_HANDOFF.md`, `docs/PROJECT_STATUS.md`, `docs/ROADMAP.md`, `tests/Shared/ExactTextObservationReader.cs` (pre-existing preparation changes preserved).

Untracked (7): `docs/PHASE5_STAGE3A21_FINAL_PROVIDER_ACCEPTANCE_PLAN.md`, **`docs/PHASE5_STAGE3A21_POSTGRESQL_VALIDATION.md`**, `tests/TradeCore.IntegrationTests/ExactProviderAcceptanceSupport.cs`, `tests/TradeCore.IntegrationTests/ExactProviderAdditionalAcceptanceTests.cs`, `tests/TradeCore.IntegrationTests/ExactProviderNativeTextAcceptanceTests.cs`, `tests/TradeCore.IntegrationTests/ExactProviderReaderLifecycleAcceptanceTests.cs`, `tests/TradeCore.UnitTests/ExactProviderAllowlistAcceptanceTests.cs`.

This assignment changes only the six documentation paths (new report plus five updates). All production/test/configuration source is byte-for-byte unchanged from the verified offline checkpoint; evidence helpers are confined to ignored bin output. Final manifests record exact hashes, complete inventory and storage headroom. Stop for manual approval.
