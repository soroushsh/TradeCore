# Stage 3A.2.1 — final native PostgreSQL typmod revalidation

2026-11-28. **All mandatory native validation gates passed. Independent final provider review PENDING.** This execution report does not grant Stage 3A.2.1 acceptance, production durability or Phase 5 completion.

## Repository, source and executable identity

Verified permanent repository **C:\Projects\TradeCore**, branch **main**, HEAD **e4a52f8c3658d695412f7fb11c3c91764a51df6e**. Incoming inventory exactly six modified tracked / ten untracked paths, preserved. No other team agent or build/test process was active. No GitHub authentication, commits, pushes or Git mutation.

All **245 source/document/configuration SHA-256 hashes** matched `bin/TypmodRemediation-20261128T185115Z-bcc7dfa4/source-after.csv` before execution and again before documentation. All **103** retained remediation artifacts verified. Current **11 Release DLL/PDB pairs** match the prior manifest, binding these test runs to the corrected source. Prior verification established CodeView GUID/stamp/age and source checksums (22 Debug/Release pairs; 380 physical document checks, six virtual generated documents explicitly not file-verified). This task reused that cryptographic linkage, not a new build or claim of fresh offline test execution. Release linkage metadata is retained as `verified-release-pdb-source.json`; binaries were not duplicated.

The original failed native evidence remains unchanged: `bin/ProviderReadOnly-20261128T183358Z-e215a82a`, **80 artifact hashes** reverified. Its historical 198/1/0 core result is preserved. Previous complete Debug/Release unit results **1,228/0/0 each**, provider units 530 and new offline 109 are retained evidence, not fresh runs here. No solution build/restore or unit rerun was needed.

New evidence root:

**C:\Projects\TradeCore\bin\FinalNativeRevalidation-20261128T191256Z-943e5b28**

## Fresh security and version preflight

The existing exact runner identity test passed first. A separate reviewed catalog/current-setting/privilege SELECT then ran through the compiled **PaperTestConnection** guard in an explicit read-only transaction. Both use only approved User Secrets `ConnectionStrings:PaperTradingTest`; no credential listing, manual inspection, export or alternate key. Guard source: `tests/TradeCore.IntegrationTests/PaperTestConnection.cs:18-119`.

| Property | Actual fresh result |
|---|---|
| Host / port | localhost / 5432, enforced before connection |
| Database | **tradecore_paper_test** |
| Session / effective user | **tradecore_paper_test_runner / tradecore_paper_test_runner** |
| Schema / search path | public / public,pg_temp |
| Startup default / explicit transaction read-only | on / on |
| Server / client encoding | UTF8 / UTF8 |
| PostgreSQL | **18.7**, server_version_num 180007 |
| CONNECT | true |
| Superuser, CREATEDB, CREATEROLE, REPLICATION, BYPASSRLS | all false |
| Database CREATE, TEMP, non-system schema CREATE | all false |
| Unauthorized object ownership / privileged membership | false / false |
| Evidence DELETE/TRUNCATE / migration TRIGGER/REFERENCES | false / false |
| Actual Npgsql connection assembly | **10.0.4.0** |
| Executing Release EF Core dependency | **10.0.15.0** |
| Executing Release Npgsql EF dependency | **10.0.4.0** |

`security-preflight.json/.sql`, `provider-versions.json` and executable hashes record these results. The independent check also excludes dangerous built-in server-file/program/write/maintenance memberships. Connections are unpooled, nonmultiplexed and unenlisted; arbitrary startup options are rejected. No superuser/migrator/owner identity, development database, permission repair or persistent configuration change was used.

## Execution selections and unique coverage

Fresh **Release discovery: 257 cases**, matching the reviewed inventory. Every invocation used `--no-build --no-restore`, exact reviewed class/method filters and stop-on-failure gates. All results below are actual TRX rows, not inferred from compilation. Excluded counts are relative to that catalog, not fresh skips.

| Selection | Passed | Failed | Skipped | Excluded |
|---|---:|---:|---:|---:|
| Restricted-runner identity | **1** | 0 | 0 | 256 |
| Gate A — original padding regression | **1** | 0 | 0 | 256 |
| Gate B — new native typmod | **18** | 0 | 0 | 239 |
| Gate C — complete core, one combined selection | **217** | 0 | 0 | 40 |
| Gate D — older read-only controls | **9** | 0 | 0 | 248 |
| Gate E — optional citext test | **NOT RUN**, no installed type/extension | — | — | — |

**226 unique test names AND runtime IDs executed, all passing.** Gate A/B occur again in C; identity occurs again in D. The five TRXs contain 246 execution rows, which must not be reported as 246 unique cases. All **199 previous core names and runtime IDs** are present in the fresh core result, including the originally failing method, now passing. `identity-preservation.json`, `test-identities.csv` and `core-identities.csv` retain the exact identities.

| Core class | Actual passed |
|---|---:|
| ExactNumericPostgresTests | 30 |
| ExactProviderRemediationPostgresTests | 78 |
| ExactProviderArrayCodecPostgresTests | 21 |
| ExactProviderTextNullPostgresTests | 13 |
| ExactProviderNativeTextAcceptanceTests | 26 |
| ExactProviderReaderLifecycleAcceptanceTests | 10 |
| ExactProviderAdditionalAcceptanceTests | 21 |
| ExactProviderTypmodPostgresTests | 18 |
| **Unique core total** | **217** |

The old 142 and prior new 57 identities were not modified. Current new acceptance subset is 75 (57 + 18), all included in the combined run; no separate old/new execution is falsely claimed.

## Gate A — original P2 native counterexample

Unchanged test: `ExactProviderNativeTextAcceptanceTests.cs:97-105`, **FixedCharacterPaddingIsServerSemanticsNotProviderTruncation**. Fixed parameterized query `SELECT @v::pg_catalog.bpchar(16)`, v = synthetic `éیک`. Original fixture and complete logical-resource assertion passed without modification.

A fresh guarded read-only diagnostic independently captured:

| Native expression | Actual metadata | CLR type | Wire bytes | Actual characters |
|---|---|---|---:|---:|
| bpchar(16) | **character(16)** | System.String | **19** | **16**: three letters + 13 spaces |
| bare bpchar | character | System.String | 6 | 3 |
| varchar(16) | **character varying(16)** | System.String | 6 | 3 |

`typmod-reproduction.sql/.json` and `results/original-padding.trx` preserve current evidence, distinct from the old failure. Production `ExactProviderEncoding.cs:44-87` now admits the valid metadata while retaining explicit scope, prepaid metadata, wire-length check, atomic complete codec reservation, stream acquisition and strict UTF8 decoding. It does not derive byte length or allocate from n. The original whole-record assertion charges +2 operations, +133,312 modeled allocation/work and +19 input bytes in this synthetic profile. These are logical costs, not measured physical heap bounds.

The historical P2 compatibility counterexample is **resolved in actual native execution**. Independent review of the implementation and acceptance scope is still required; this is not an independent audit verdict.

## Gate B and C — verified properties and boundaries

The new class `ExactProviderTypmodPostgresTests.cs` passed all 18 cases:

- Eight actual character(16)/character varying(16) values: ASCII, multibyte plus supplementary scalar, empty and NULL for each family. Fixed-character padding counts Unicode scalars, not CLR UTF-16 code units. NULL avoids text payload decoding and consumes no text-read charge.
- Six exact/one-byte-short/one-byte-spare remaining input cases. Short quota rejects before stream access or payload read; full ResourceRequirements records match metadata-only or metadata-plus-codec accounting.
- Four small-payload native modifier edges: bpchar(1) emits bare character; bpchar(2), varchar(1) and varchar(10,485,760) emit the expected qualified names. The large declared varchar length does not create a giant payload.

The complete core also passed exact arbitrary-size signed coefficients, scale-28/112 unit materialization, canonical rational pairs and invalid-pair rejection, truncation-toward-zero SQL division, numeric parameter binding, bounded arrays, canonical codecs, scalar/embedded NULL, negative-zero server semantics, nullable sync/async projections and cumulative scalar/array budgets. Unsupported JSONB/UUID/BYTEA string reads still reject. Malformed synthetic metadata/Unicode and work/allocation exhaustion are covered by retained offline tests; this task does not pretend a real server emitted those synthetic names or malformed text.

All ten actual-driver lifecycle cases pass: deterministic Reserve/Dispose ordering, prepaid primitive completion under non-draining disposal, next-reservation rejection, AsyncLocal cleanup, successor authority and independent connection/reader ownership. Source uses barriers/signals and caller-owned lifetimes; these are process-local compositions. They do not prove durable reservations, cross-process fencing, physical memory ceilings, arbitrary caller thread safety or active-network cancellation semantics.

TRXs retain the test output; `core-217-sql-resource-output.txt` and `typmod-18-sql-resource-output.txt` expose native metadata, SQL descriptions and complete budget records where the unchanged tests emit them. No extra production instrumentation was introduced. The code/compiled assertions and source hashes provide linkage for cases without printed SQL/budget details.

## Gate D — older controls and absent-schema limitation

Reviewed the exact nine-case filter and helpers before execution: two PostgresPaperLedgerSchemaTests, the identity method, four numeric cast theory cases, unsupported-decimal text control and installed-column catalog comparison. All statements are side-effect-free built-in/catalog SELECTs through the same read-only runner. The DbContext in the model comparison builds metadata only with a null connection string; it never opens DefaultConnection or runs schema initialization.

All nine pass. Actual output: **public paper relations 0; migration history absent; public numeric columns 0**. Consequently the catalog checks prove absence of misplaced objects and partial installations only. They do **not** validate installed ledger constraints, schema precision, migrations, committed writes or financial persistence. Their older decimal boundary/cast tests are explicit legacy controls, not an authoritative exact-arithmetic conversion fallback.

All **five PostgresPaperLedgerPrivilegeTests** remain excluded and unexecuted; some issue negative DML/admin-function probes, prohibited here. The 25 other offline/config/SQLite integration cases were not selected. Optional test was not run. Thus **31 catalog cases never executed** in this assignment (5 + 25 + 1); no freshly skipped tests are claimed.

## Gate E — optional citext qualification

A small **evidence-only** console helper, confined to the new ignored bin folder, reused the existing compiled guard/runtime and installed compiler/reference assemblies. Its fixed catalog SELECT checks the same public base-type/extension-membership/text-codec prerequisites as the unchanged optional test, plus counts existing extension/type records. It opens an explicit read-only transaction and rolls it back. No application/test/project source, dependency or configuration changes; no solution rebuild. Helper source, compiler log, DLL/PDB, SQL and result are retained for review.

Actual result: **0 installed citext extensions; 0 named citext types; CompatiblePublicCitext=false**. The optional test therefore **NOT RUN / unqualified**, not passed or skipped. No extension installed/upgraded/altered. A top-level unknown literal still resolves to text in the passing core; **actual unknown-OID delivery remains unverified**. Any acceptance recommendation must retain these capability qualifications.

## Storage safety and evidence linkage

Initial inspection free 6,444,650,496 bytes; evidence-entry free **6,443,421,696** (about 6.00 GiB). Before each execution a **100 MiB incremental artifact allowance** was reserved above the **5 GiB** floor. Small TRXs/logs/manifests and one helper fit comfortably; no restore/download, binary duplication, cache deletion or recovery cleanup. No unexpected large drop was observed; small shared-volume changes are not attributed entirely to this task. The historical unexplained decline/storage/backup risks remain recorded, not repaired.

| Execution | Free before, bytes | Free after, bytes |
|---|---:|---:|
| Release discovery | 6,442,921,984 | 6,442,856,448 |
| Runner identity | 6,442,659,840 | 6,442,651,648 |
| Security metadata | 6,442,393,600 | 6,442,385,408 |
| Original regression | 6,442,184,704 | 6,442,172,416 |
| Direct native metadata | 6,442,033,152 | 6,442,024,960 |
| New native 18 | 6,442,024,960 | 6,442,049,536 |
| Complete core 217 | 6,441,783,296 | 6,441,009,152 |
| Older nine | 6,440,640,512 | 6,440,615,936 |
| Citext catalog | 6,439,968,768 | 6,439,960,576 |

The helper compilation also passed the same preflight allowance (6,440,009,728 bytes before). `storage.jsonl`, `invocations.jsonl` and final closure record exact timing/space, including the final free bytes after documentation/evidence. Source before/after manifests, full Git inventory, test IDs, five TRXs, filtered output, security/native/citext SQL/results, dependency hashes and final artifact manifest are preserved in the new evidence root. Hash references to existing symbols avoid duplicating large historical artifacts. Original failure and recovery snapshots are unchanged; E:/F: never accessed.

## Findings, limitations and next gate

- **No new P0/P1/P2 failure demonstrated within this execution scope.** All required gates passed; the previous P2 native rejection no longer reproduces with the corrected provider.
- **Unqualified optional capabilities:** citext unavailable; unknown OID not directly delivered. These are coverage limitations, not manufactured passing results or new diagnosed production defects.
- **Production properties unverified:** durable entity writes/round trips, ledger installation/immutability/balancing, atomic financial transactions, crash/restart recovery, cross-process reservation authority, provider-inclusive physical/capacity certification, runtime API identity security, independent evidence backup and deferred browser authentication.

Recommended next task, subject to manual approval: **independent final Stage 3A.2.1 provider review** of the exact working tree, parser/resource boundaries, retained offline and fresh native evidence, old identity preservation, optional capability exclusions and documentation. No self-acceptance. Phase 5 remains incomplete; no Stage 3B/4/6, ledger/store/reservation production implementation, execution or trading authorization follows.

## Exact final file inventory and closure

This assignment changes **eight documentation paths only**: creates this report; updates PHASE5_STAGE3A21_TYPMOD_REMEDIATION.md, PHASE5_STAGE3A21_FINAL_PROVIDER_ACCEPTANCE_PLAN.md, PHASE5_STAGE3A21_POSTGRESQL_VALIDATION.md, DEVELOPER_HANDOFF.md, PROJECT_STATUS.md, ROADMAP.md and DECISIONS.md. Application, tests, projects, database configuration and existing credentials are unchanged.

Final modified tracked **6** (all pre-existing): docs/DECISIONS.md; docs/DEVELOPER_HANDOFF.md; docs/PROJECT_STATUS.md; docs/ROADMAP.md; src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs; tests/Shared/ExactTextObservationReader.cs.

Final untracked **11**: docs/PHASE5_STAGE3A21_FINAL_NATIVE_REVALIDATION.md; docs/PHASE5_STAGE3A21_FINAL_PROVIDER_ACCEPTANCE_PLAN.md; docs/PHASE5_STAGE3A21_POSTGRESQL_VALIDATION.md; docs/PHASE5_STAGE3A21_TYPMOD_REMEDIATION.md; tests/TradeCore.IntegrationTests/ExactProviderAcceptanceSupport.cs; tests/TradeCore.IntegrationTests/ExactProviderAdditionalAcceptanceTests.cs; tests/TradeCore.IntegrationTests/ExactProviderNativeTextAcceptanceTests.cs; tests/TradeCore.IntegrationTests/ExactProviderReaderLifecycleAcceptanceTests.cs; tests/TradeCore.IntegrationTests/ExactProviderTypmodPostgresTests.cs; tests/TradeCore.UnitTests/ExactProviderAllowlistAcceptanceTests.cs; tests/TradeCore.UnitTests/ExactProviderTypmodTests.cs.

All database readers/connections/transactions are scoped by using/await using/finally; helper transactions rolled back and connections disposed, pooling disabled. All test/helper subprocesses exited and no task build/test process remains. Final closure confirms this and source/symbol stability. No DDL/DML, migration, schema init, temp table, sequence/admin/financial function, role/grant/credential/dependency change, development database connection, E:/F:, commit/push, disk repair, later stage, trading or shutdown. Stop for manual approval.
