# Phase 5 Stage 3A.2.1 bounded text and NULL-literal remediation

2026-11-27, Asia/Dubai. **Implementation and permitted validation complete; request a fresh independent Stage 3A.2.1 audit.** This is targeted remediation, not independent acceptance of Stage 3A or completion of Phase 5. Stop for manual approval.

## Scope and fresh before/after evidence

Reviewed the required provider/audit/arithmetic/capacity documents, status, roadmap, decisions, actual decoding/literal APIs and tracked/untracked files. Baseline HEAD is `32f2fb4`; the workspace was clean. A SHA-256 inventory was captured before work. Before editing source, rebuilt and reran the previous independent audit probe against the current baseline and existing restricted read-only test database. Both remaining findings reproduced; all 585 probe checks completed. No source rollback or historical-only observation was used as the before result.

The user's targeted **F1/P2** is F5 in the preceding audit; targeted **F2/P3** is its F6. Earlier F1–F4 refer to division, canonical rational pairs, arrays and codecs.

| Original counterexample | Fresh before | After, same numeric quotas |
|---|---|---|
| Read a 2,000,000-character text field under InputBytes=2,000 | One native GetChars scan of all 2,000,000 characters, then CapacityExceededException; scan work/input deltas both zero | **Zero GetChars calls / zero characters scanned**; reject at wire-length metadata, before stream/payload allocation/decode. Bounded metadata work charge=1,024; no field input bytes consumed. |
| GetString with missing scope | Scans 1,000 characters before InvalidOperationException | Rejects before reader metadata, stream opening or decoding. |
| GetString with exhausted work | Scans 1,000 characters before CapacityExceededException | Rejects before reader metadata, stream opening or decoding. |
| Embedded provider NULL literal at exhausted output quota | Returns NULL, no charge | Throws CapacityExceededException; all counters unchanged by the failed literal. |
| Same embedded NULL literal without active scope | Returns NULL | Throws InvalidOperationException. |

Independent final probe diagnostics for the large-field rejection: **1,232 current-thread allocated bytes / 423 microseconds**, versus **4,352 bytes / 1,957 microseconds** in the fresh before run. Prepared input and initial row receipt are outside this measurement. These are individual boundary observations, not independent benchmark samples, peak heap/RSS, production latency or physical-memory guarantees. Correctness is asserted through processing counters, not timing thresholds.

Actual ordinary EF reproduction remains:

```sql
SELECT repeat('9',2000000) AS "Value"
```

It now rejects with **6 operations / 430,336 modeled bytes / 430,336 work / 84 input bytes** for the complete operation, including command handling. Initial row buffering remains Npgsql-owned. Additional real SELECT cases use two million supplementary Unicode characters (8,000,000 UTF-8 bytes); they also reject with **zero payload stream opens/reads** at the instrumented wrapper boundary.

Evidence: `%USERPROFILE%/AppData/Local/Temp/TradeCoreStage3A21-603c2e51981f40cb815df2a083b93a78`, including before-counterexamples.txt, after-counterexamples-final.txt, unchanged prior probe source and separately adapted AfterProbe source. The after probe changes the old unsafe-behavior assertions into rejection/no-scan assertions, retaining the independent arithmetic/array/canonical oracles. It completes **585 checks**; these are not extra xUnit cases or a substitute for an independent acceptance audit.

## F1: bounded text decoding and ingress

[ExactProviderEncoding.ReadText:44](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs:44) replaces character-count discovery:

1. Require the matching pinned operation before any reader call. Prepay fixed metadata work before inspecting a field.
2. Accept plain textual wire representations explicitly. Unsupported containers/JSONB fail rather than interpreting binary framing as text. Numeric fields still require the exact numeric reader; numeric-to-text evidence uses an explicit SQL text projection.
3. Obtain the **wire byte length** using Npgsql's GetBytes with a null buffer. This seeks field metadata without running its character decoder; [installed-driver source](https://raw.githubusercontent.com/npgsql/npgsql/v10.0.4/src/Npgsql/NpgsqlDataReader.cs) and real PostgreSQL observations establish that distinction from GetChars.
4. Reject negative lengths, lengths exceeding CLR array support, or lengths exceeding the remaining input quota. No payload buffer/stream/decode is started for an oversized field.
5. Atomically reserve the full actual input bytes and codec buffer/decode/string cost in the shared meter. A concurrent consumer cannot spend the same input allowance. Failure publishes no partial resource charge for this reservation.
6. Open the native raw field stream, read exactly that bounded length, reject inconsistent/trailing bytes, and decode with strict UTF-8. Malformed byte sequences throw a fixed FormatException without replacement characters or raw-input leakage. No truncated result is returned.

[ExactProviderDataReader.GetString:72](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderDataReader.cs:72), generic string reads and their async wrapper all share this implementation. [Character overloads:79](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderDataReader.cs:79) now use the same paid text boundary and require exactly one UTF-16 character; they cannot silently return a prefix or expose a lone surrogate from a supplementary scalar. Public raw stream/GetChars/GetTextReader/untyped/approximate numeric getters remain unsupported. The raw stream used internally is not an exported escape hatch.

[Command preflight:21](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs:21) checks the negotiated connection's client_encoding metadata is UTF8 before using this raw decoder. This reads Npgsql's current backend-parameter dictionary; it does not execute SET, change the connection string, credentials, PostgreSQL configuration or permissions. The positive real test connections independently SELECT-verify UTF8. Alternate encodings fail explicitly rather than being guessed.

### Direct strings, JSON and numeric parsing

[Measure:13](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs:13) first requires the pinned scope and computes the **remaining cumulative** byte allowance. Since each UTF-16 code unit requires at least one UTF-8 byte, impossible character lengths reject before inspecting even the first character. It then prepays bounded scan/work/scratch cost and walks Unicode scalars with Rune.DecodeFromUtf16:

- Count exact UTF-8 bytes, including Persian characters and supplementary pairs.
- Stop at the first quota-crossing scalar; do not scan a later malformed tail merely to discover an already-exceeded quota.
- Reject unpaired surrogates, never use replacement fallback.
- Use checked counts and explicit CLR representation bounds; no overflow-to-negative or silent truncation.
- Atomically reserve the measured bytes before any subsequent encoded buffer is allocated. Concurrent final charges recheck the shared quota under the existing lock.

This shared helper covers command text, text parameters, debug SQL and [explicit JSON input:55](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderJson.cs:55). JSON's complete document is paid before UTF-8 buffer creation; its internal component parser still avoids charging the same document bytes twice. [Public numeric parsing:119](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs:119) now uses the same actual UTF-8 input accounting, then prepays numeric parsing work with zero additional input bytes. Canonical ASCII/GCD/sign/zero semantics are unchanged; localized digits and escaped/noncanonical components still reject. BigInteger parsing never becomes a decimal/float/double conversion.

For known-length database text, a full prepaid bounded buffer suffices; unknown-length decoding is not exposed. Incremental preflight is used for already supplied UTF-16 strings where UTF-8 length is not metadata. Immutable input may already have been allocated by a caller/framework; this boundary does not claim to undo that allocation. Independent Stage 1 codecs remain separate explicit-limit APIs, not a silent unmetered provider compatibility route.

### Processing and resource evidence

- [Scope/decoder traps:27](E:/Projects/TradeCore/tests/TradeCore.UnitTests/ExactProviderTextNullTests.cs:27): missing/disposed/wrong-profile/exhausted arenas reject with zero reader metadata calls and zero stream/decode calls.
- [Wire boundary traps:45](E:/Projects/TradeCore/tests/TradeCore.UnitTests/ExactProviderTextNullTests.cs:45): huge/negative/overflow-length metadata rejects with one bounded length lookup and zero payload reads; empty/1,999/2,000 bytes preserve exact values.
- [UTF-8/remaining quota:63](E:/Projects/TradeCore/tests/TradeCore.UnitTests/ExactProviderTextNullTests.cs:63): below/exact/above allowances; malformed overlong, surrogate, invalid-range and truncated UTF-8; supplementary/Persian text and strict error behavior.
- [Early scalar stop:140](E:/Projects/TradeCore/tests/TradeCore.UnitTests/ExactProviderTextNullTests.cs:140): ten 3-byte scalars followed by a lone surrogate, with only 20 remaining bytes. The seventh scalar causes CapacityExceededException; the later malformed tail is never reached. Both input and output paths are tested; bounded scan work is paid before execution.
- [Independent model boundaries:155](E:/Projects/TradeCore/tests/TradeCore.UnitTests/ExactProviderTextNullTests.cs:155): reading `abc` costs **132,288 modeled bytes and work units** at factors 2: metadata 512*2 plus codec (65,536+32*3)*2. Remaining cost -1/exact/+1 tests verify no stream opens on failure. This is a logical cost envelope, not physical allocation certification.
- Concurrent/repeated en-US/fa-IR reads accumulate actual byte counts. Two workers competing for four remaining bytes produce exactly one successful supplementary-character decode and one predecode rejection. No reader instance is concurrently shared.
- Maximum verified **65,536-bit** signed integer text and a large canonical rational JSON pair round-trip; over-limit integers and malformed/noncanonical input reject. Existing certificates/reservations, arrays and exact arithmetic regressions remain unchanged and passing.

## F2: complete supported NULL literal dispatch

[ExactIntegerTypeMapping:59](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactTypeMappingSource.cs:59) retains the guarded ordinary provider literal and explicitly overrides **both inherited embedded methods** at lines 66/67. The model-value method routes through normal model conversion/GenerateSqlLiteral; the provider-value method routes through GenerateProviderValueSqlLiteral. Non-null numeric literals retain exact invariant formatting. [Array literal NULL:122](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactTypeMappingSource.cs:122) uses the same [internal Null boundary:149](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactTypeMappingSource.cs:149).

Supported dispatch matrix:

| Mapping / entry | Dispatch |
|---|---|
| Scalar GenerateSqlLiteral(null) | EF null converter bypass -> guarded provider method -> shared Null |
| Scalar GenerateProviderValueSqlLiteral(null) | Shared Null |
| Scalar GenerateEmbeddedSqlLiteral(null) | Override -> ordinary model/provider path -> shared Null |
| Scalar GenerateEmbeddedProviderValueSqlLiteral(null) | Override -> ordinary provider path -> shared Null |
| Array model/provider NULL literals | Shared Null; non-null collection literals remain rejected |
| Base-typed references/clones | Virtual dispatch retains the guarded implementation; JSON helper metadata stays unavailable |

Null requires an active pinned operation and atomically charges **four UTF-8 output bytes**, one operation and the existing codec envelope before returning canonical SQL `NULL`. No new resource arena, special unmetered return, extra double charge, alternative NULL syntax or JSON helper is introduced. The generic mapping resolves its active operation; executed queries still require their context's matching policy. It does not authenticate a caller or grant database execution privileges.

[54 boundary cases:246](E:/Projects/TradeCore/tests/TradeCore.UnitTests/ExactProviderTextNullTests.cs:246) exercise four scalar type mappings/four entry methods and arrays/two methods with **3/4/5 bytes** remaining. Missing/disposed scopes, profile/budget mismatch, retained cumulative budgets, clones, repeated/concurrent calls, memory/work/node exhaustion and failed-charge immutability are additional cases. No failed charge resets a budget or returns success. Existing usage survives disposal/reopening; a fresh authorized budget is distinct, not a reset API.

[Four real SQL cases:77](E:/Projects/TradeCore/tests/TradeCore.IntegrationTests/ExactProviderTextNullPostgresTests.cs:77) call the actual model methods and execute `SELECT NULL::numeric AS "Value"`; each literal adds exactly four output bytes and materializes SQL NULL as nullable BigInteger. Bound parameters remain the preferred financial transport; no arbitrary text is interpolated.

## Versioning and preserved architecture

Provider marker **bigint-numeric-components-v4**, resource model **exact-provider-resources-v4** distinguish the revised boundary/cost behavior. The component/JSON schema and integral scales do not change. The existing model-cache key already includes this marker and the immutable profile/count policy. Synthetic new tests explicitly identify profile version **21**; wrong version **22** rejects in a retained scope. Existing test profile v2 and all Stage 2/2.1 profile/hash/certificate/reservation grammar/source are retained. No production profile/default or migration is invented; production provider-inclusive certificates remain unverified.

No existing decimal model, 46-column policy, schema/snapshot/migration/SQL or value denomination is changed. PriceUnits/QuantityUnits remain scale 28, MoneyUnits scale 112; rational components remain independent and canonical. Corrected RiskCalculator and completed MessageBuilder/Phase 4 are unchanged. No Financial Ledger, Transactional Store, matcher/execution integration or trading is added.

## Final validation actually executed

| Final permitted Release run | Passed | Failed | Skipped | Excluded |
|---|---:|---:|---:|---:|
| Full solution build | **0 warnings / 0 errors** | 0 | — | — |
| Full unit suite | **782** | **0** | **0** | **0** |
| New targeted unit cases, subset | **122** | **0** | **0** | — |
| Full integration suite | **176** | **0** | **5** | **0** |
| Actual PostgreSQL SELECT cases, subset | **151** | **0** | — | **0** |
| New PostgreSQL cases, subset | **13** | **0** | — | — |

The remaining **25 integration passes** are offline/SQLite. All prior **660 unit / 163 integration passing names** still pass, including all 138 prior PostgreSQL cases, exact division/rational/array/codec regressions, Stage 1/2/2.1, RiskCalculator and MessageBuilder. All 14 existing Release benchmark cases run with the full unit suite. No new 24-process benchmark/performance certification is claimed. Counts overlap as subsets; they are not statistically independent observations.

Five unchanged installed-ledger skips remain: RuntimeRoleCannotCreateSchemaObjectsOrBecomeAnOwnerOrMigrator; RuntimeRoleHasNoDirectHistoryWritesOrAdministrativeExecution; RuntimeRoleCannotInsertJournalOrAlterAccountProjection; RuntimeRoleCannotInvokeAdministrativePostingEvenForInvalidInputs; LedgerHistoryGuardsAndDeferredConstraintsAreInstalledAndEnabled. They require separately approved installed schema/roles/grants/functions/triggers. Negative DML/admin probes are also prohibited in this task. No unsafe test was enabled or counted as passed; no filter exclusions or mocked substitute PostgreSQL acceptance.

Intermediate development found two **new fixture** mistakes: UTF-8 attribute metadata replaced lone-surrogate strings, and a four-byte total profile rejected its own metadata. Runtime code-unit construction and preconsuming a valid budget reproduce the intended adversarial conditions without weakening assertions. Intermediate failures/logs remain separately labeled; the table above reports final runs only. Earlier valid tests were not edited.

Actual stack unchanged: SDK **10.0.404**, CLR/EF **10.0.15**, Npgsql EF/ADO **10.0.4**, PostgreSQL **18.7**. No packages installed/upgraded. Tests use only existing User Secrets PaperTradingTest credentials and the restricted runner. Connection guards run first; independent SELECTs verify **tradecore_paper_test / session_user=current_user=tradecore_paper_test_runner / public / read-only=on / client_encoding=UTF8**. No superuser or development-database connection; no PostgreSQL write, fixture, DDL, migration, provisioning, grant/revoke or credential/permission change.

Reproduce from existing assets:

```powershell
dotnet build TradeCore.sln -c Release --no-restore
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c Release --no-build --no-restore
dotnet test tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj -c Release --no-build --no-restore
```

Evidence directory above contains final Release log, unit-final.trx, integration-final.trx, case classifications, before/after probes, baseline hashes and verification inventories. Temporary local evidence needs retention; it is not durable production audit storage. Tests establish SELECT transport/materialization and controlled offline behavior, not committed entity persistence, financial rollback, durable recovery or concurrent settlement.

## Exact changed files and remaining gates

Modified provider files under src/TradeCore.Infrastructure/Persistence/ExactNumerics: ExactProviderEncoding.cs, ExactProviderDataReader.cs, ExactNumericPolicy.cs, ExactProviderOperation.cs, ExactProviderCommandInterceptor.cs, ExactTypeMappingSource.cs. New test files: tests/Shared/ExactTextObservationReader.cs, tests/TradeCore.UnitTests/ExactProviderTextNullTests.cs, tests/TradeCore.IntegrationTests/ExactProviderTextNullPostgresTests.cs. Both existing test project files link the new shared observer. Documentation: this report, PROJECT_STATUS.md, ROADMAP.md, DECISIONS.md. No existing test assertion/skip changed; no automatic commit/push.

Remaining gates: fresh independent Stage 3A.2.1 audit; version-sensitive native field-length/raw-stream verification on upgrades; calibrated provider/framework/server resource composition and physical availability; persistent reservation authority/recovery; separately approved financial schema/ledger/store/transaction tests under the permission freeze. Raw initial network/row buffering, EF model/query compilation, JIT/GC/native work and PostgreSQL server execution are not fully preempted by this meter. No complete provider-owned allocation or guaranteed-close certificate is claimed.

RiskCalculator SHA-256 remains **4209764C4FD3DE849E3D68AA6723150934D73D6A8B607F1415B00B261BF74531**. Phase 2 browser verification remains DEFERRED. No automatic shutdown or next-stage work.

Completion verification: four documentation deliverables were saved/read back and hashed. Reviewed all tracked/untracked changes: **11 expected baseline files modified / four new files / zero unrelated baseline changes**; whitespace check passed. All task builds/tests/probes completed; task compiler/build servers shut down normally. Two remaining MSBuild processes are owned by the user's Visual Studio (devenv.exe) and were left untouched; they are not running commands from this task. No subagents were spawned and no applications were force-closed.

**Request a fresh independent Stage 3A.2.1 safety audit. Stop and wait for manual approval. Stage 3A/Phase 5 are not self-approved or complete; no Stage 3B/4/6, Financial Ledger, Transactional Store, execution or trading activation.**
