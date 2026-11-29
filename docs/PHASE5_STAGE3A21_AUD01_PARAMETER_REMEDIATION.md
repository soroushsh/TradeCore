# AUD-01 parameter remediation — 2026-11-29

**REMEDIATED — OFFLINE VALIDATED.** This is an implementation/validation result, not independent provider acceptance. Stage 3A.2.1 independent acceptance remains pending, Phase 5 incomplete, and Stage 3B/Stage 4/Phase 6 remain unauthorized.

## Authorization, repository gate and authorship

The human user's AUD-01 targeted-remediation request (attachment `2986c750-ad08-4eb8-958c-be0bef7283f4/Pasted text.txt`) authorizes this production correction, directly related offline tests, affected builds, complete Debug/Release unit runs and milestone documentation. It overrides older task-specific stop instructions only for this scope.

Verified root **E:\Development\TradeCore**, branch **main**, HEAD **e4a52f8c3658d695412f7fb11c3c91764a51df6e**, one registered worktree at that root. Initial inventory: **8 modified tracked / 14 untracked paths**, listed below and retained verbatim in `bin/Aud01-20261129/initial-status.txt`. Read AGENTS.md, status, roadmap, decisions, unified handoff and current provider acceptance documentation. No recovery/reconciliation audit was performed; no protected repository, frozen recovery source or F: location was accessed.

Implementation, new tests and this milestone documentation were authored by the **Codex /root assistant in this AUD-01 remediation conversation on 2026-11-29**. No human developer number or historical authorship independence is inferred. This assistant cannot serve as the independent acceptor of this change. No subagents or external reviewers participated.

## Reproduction and root cause

The original loop handled numeric ranges, numeric arrays, NUMERIC scalars, BigInteger values and strings, then implicitly admitted every other parameter. Bytea arrays, streams, JSON/composites and other unsupported carriers could pass without their payload being charged. A Boolean result did not close the outbound parameter gap.

Before changing validation behavior, moved the existing fixed command charge, SQL accounting and parameter loop unchanged into internal `PrepareCommand(DbCommand, ExactNumericPolicy)`. Both synchronous and asynchronous production interceptor callbacks still call `Prepare`, which checks the exact context/active operation/negotiated UTF8 and calls this method before returning to EF/native execution. Original and extracted-control source snapshots are retained.

Two tests called this actual production method through a reflection-created delegate, using disconnected real NpgsqlCommand/NpgsqlParameter objects, SQL `SELECT octet_length(@payload::bytea) = 2000000 AS "Value"`, a 2,000-byte input allowance and a 2,000,000-byte payload. Generic `NpgsqlParameter<byte[]>` and non-generic `NpgsqlParameter` both reached the end without an exception. The pre-fix control therefore produced **0 passed / 2 expected failures / 0 skipped**, each reporting `Assert.Throws() Failure: No exception was thrown`. This demonstrates admission at the real offline production validation boundary; it is not an executed SQL or native transport reproduction.

No mock substitutes for the validator. Tests cannot run through negotiated-connection checks without a connection; those checks and callback ordering remain unchanged. Native parameter binding, socket execution and Boolean materialization were not exercised.

## Production correction and supported contract

Only `src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs` changes production behavior. Parameter admission now has an explicit type/name/carrier allowlist and a rejecting default. Input direction and Npgsql parameter identity are required. A bounded metadata check precedes Npgsql's enum-name parser; supported names must be built-in names or explicitly `pg_catalog` qualified, never arbitrary-schema suffixes/domains/composites.

| Provider type | Admitted non-NULL carrier | Existing accounting retained |
|---|---|---|
| NUMERIC | BigInteger | Bit validation, component inspection and native encoding reservation |
| NUMERIC[] | One-dimensional BigInteger[] / BigInteger?[] / List<BigInteger> / List<BigInteger?> | Explicit count policy, snapshot/framing charge, per-element inspection/native reservation; nullable elements skipped |
| Text, Varchar, Char (bpchar), Name | string | Prepaid strict Unicode scan and actual UTF8 byte accounting; cumulative quota enforced |
| Boolean | bool | Existing fixed command overhead for bounded primitive work |
| Smallint | short or byte | Existing fixed command overhead |
| Integer / Bigint | int / long respectively | Existing fixed command overhead |
| Uuid | Guid | Existing fixed command overhead |
| Timestamp | DateTime | Existing fixed command overhead; native temporal validity remains driver's responsibility |
| TimestampTz | DateTime or DateTimeOffset | Existing fixed command overhead; native temporal validity remains driver's responsibility |

The bounded primitive set comes from the existing isolated reader/query surface; this adds no variable-payload family. Decimal, float and double are not financial fallbacks. A string explicitly sent as Text and later cast by SQL retains its text contract; a string declared NUMERIC rejects.

Explicit supported metadata accepts NULL/DBNull without a value payload charge. Typed NULL cannot bypass a rejected family. Untyped DBNull with Unknown/null metadata remains the driver's unspecified-server-type NULL path. Bare untyped CLR null rejects because no carrier/type contract exists. Typed nullable NUMERIC and array parameters have explicit NULL coverage. Their NULL accounting is command overhead, not SQL-literal output charging.

Pinned Npgsql 10.0.4 offline observation showed ordinary untyped int/string/BigInteger parameters reporting enum Unknown and no type name before an inference resolver initializes. For this state only, infer from the closed supported CLR list and pin the admitted NpgsqlDbType after successful validation. This also routes inferred numeric arrays through snapshots and their meter. Explicit Unknown metadata and custom names are never repaired/inferred into acceptance. Supported built-in aliases are validated with a bounded exact-name switch; reader typmod implementation is untouched.

Explicitly rejected: Bytea (including generic/non-generic byte arrays and memory), streams/TextReader/char arrays, all nonnumeric arrays, arbitrary enumerables/multidimensional numeric arrays, JSON/JSONB documents or strings, custom composites/domains/schemas, ranges/multiranges and their arrays, unknown/unrecognized metadata, output parameters and incompatible CLR/provider combinations. NULL does not open these families. No Bytea codec is introduced.

Command charges still precede parameter validation. A rejected family retains legitimate fixed/SQL charges; no unsupported payload is scanned, streamed or enumerated. Earlier parameter/snapshot/component charges survive a later failed reservation. There is no refund or per-command budget reset. Numeric, array and text codecs/cost formulas are unchanged. Type pinning/snapshot assignment is not a transactional rollback of caller parameter objects if a later parameter fails.

## Regression coverage and results

New file `tests/TradeCore.UnitTests/ExactProviderParameterTests.cs` contains **94 executed cases**. Coverage includes both original Bytea shapes; memory/stream payloads; nonnumeric arrays; JSON/JSONB; composites/domains/custom metadata; numeric and integer ranges/multiranges; mismatches and floating/decimal rejection; unknown/oversized metadata; input direction; typed/untyped NULL; explicit/inferred and generic/nongeneric supported carriers; all four numeric array/list shapes; missing arena; oversized text/numeric magnitude/count and disabled arrays; malformed Unicode; and cumulative short/exact/spare boundaries for strings, scalar NUMERIC and NUMERIC[].

Tests compare complete ResourceRequirements records against independent fixed/scan/codec/component/native/framing formulas. They retain charges at partial failure, assert snapshots isolate mutable input, and observe zero stream reads/enumerations for unsupported sources. No connection is attached, and no native execution is invoked. Production control flow establishes that failed validation prevents the callbacks returning to EF execution; real native sequencing still requires separately authorized validation.

| Execution/artifact | Passed | Failed | Skipped |
|---|---:|---:|---:|
| control-bytea.trx, before correction | 0 | 2 expected | 0 |
| targeted-debug.trx, initial implementation | 81 | 3 | 0 |
| targeted-debug-final.trx, metadata investigation | 81 | 3 | 0 |
| metadata-debug.trx, focused metadata observation | 11 | 3 | 0 |
| targeted-debug-pinned.trx, expanded cases | 93 | 1 | 0 |
| **targeted-debug-pass.trx, final targeted Debug** | **94** | **0** | **0** |
| **complete-debug.trx, unfiltered unit project** | **1,322** | **0** | **0** |
| **complete-release.trx, unfiltered unit project** | **1,322** | **0** | **0** |

Intermediate failures are retained: inferred metadata reported Unknown/null until closed-carrier pinning was implemented; oversized explicit metadata reached Npgsql's enum parser before the new length precheck was moved ahead of it. Assertions were preserved, not relaxed to conceal failures. All seven affected-project builds succeeded with **0 warnings / 0 errors**, including control Debug, final Debug and final Release. Nine dependency/target projects build; no full-solution/API build is claimed.

Debug/Release contain the same **1,322 unique runtime test IDs**, with zero differences and zero exclusions. The 94 new cases leave **1,228 existing-source cases**, all passing in both runs. Prior historical TRXs were not accessed for identity comparison; this is fresh cross-configuration evidence. Focused and complete results overlap and must not be summed.

## Exact commands and environment

Working directory for all commands: `E:\Development\TradeCore`. The retained `bin/Aud01-20261129/validate.ps1` runs the following expanded command forms; `commands.jsonl` preserves every exact argument array in execution order:

```powershell
dotnet build tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore -c Debug --nologo -p:UseSharedCompilation=false -nodeReuse:false
dotnet build tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore -c Release --nologo -p:UseSharedCompilation=false -nodeReuse:false
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Debug --nologo --results-directory E:\Development\TradeCore\bin\Aud01-20261129 --logger 'trx;LogFileName=LABEL.trx' --filter 'FullyQualifiedName~ExactProviderParameterTests'
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Debug --nologo --results-directory E:\Development\TradeCore\bin\Aud01-20261129 --logger 'trx;LogFileName=metadata-debug.trx' --filter 'FullyQualifiedName~ExactProviderParameterTests.ExistingBoundedAndInferredCarriersRemainSupported'
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Debug --nologo --results-directory E:\Development\TradeCore\bin\Aud01-20261129 --logger 'trx;LogFileName=complete-debug.trx'
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-restore --no-build -c Release --nologo --results-directory E:\Development\TradeCore\bin\Aud01-20261129 --logger 'trx;LogFileName=complete-release.trx'
```

Debug build labels in order: control-build, remediation-debug-build, corrected-debug-build, metadata-debug-build, final-debug-build, final-debug-build-v2. Release build label: final-release-build. Targeted LABEL values in order: control-bytea, targeted-debug, targeted-debug-final, targeted-debug-pinned, targeted-debug-pass; the focused metadata run occurred between targeted-debug-final and targeted-debug-pinned. Complete runs followed the passing targeted run and final Release build respectively. Exact wrapper invocations and expansions are reproducible from validate.ps1 and commands.jsonl.

SDK **10.0.404**, existing pinned packages, no restore/install/download/upgrade. Installed package assemblies were read from the existing cache; outputs, TRXs, logs, CLI home, TEMP/TMP and empty credential-configuration fallback directories were on E:. Child APPDATA/LOCALAPPDATA/HOME overrides prevented the existing configuration-provider unit test loading real User Secrets. No secret store was accessed; no permanent user environment changed. Telemetry, certificate generation and workload notifications disabled in validation children; shared compiler and MSBuild node reuse disabled.

## Storage, evidence and preserved inventory

Before each build/test invocation, require C: **5 GiB + 256 MiB free** and E: **2 GiB free** for this small affected-project workload; no C: build/output copy is used. Initial C: free **6,335,070,208 bytes**, E: **875,653,046,272 bytes**. Minimum measured during validation: C: **6,330,892,288 bytes** (about 5.90 GiB), E: **875,603,013,632 bytes**. The 5 GiB floor held. Final storage is recorded separately after documentation/evidence writes. No deletion, cleanup, repair or new CRC/I/O/storage failure was encountered. These observations do not certify future HDD health.

Evidence root: **E:\Development\TradeCore\bin\Aud01-20261129**. Includes all eight TRXs and build/test logs, original/extracted-control/final source snapshots, initial/final inventories, incoming-change hashes, preservation checks, command arrays, storage records, result/identity summaries, final Infrastructure/UnitTests Debug+Release DLL/PDB copies and SHA-256 manifests. This is local ignored evidence, not an independent backup or a portable-PDB linkage audit.

Initial modified tracked paths (all eight were already dirty):

```text
docs/DECISIONS.md
docs/DEVELOPER_HANDOFF.md
docs/PROJECT_STATUS.md
docs/ROADMAP.md
src/TradeCore.Api/Properties/launchSettings.json
src/TradeCore.Api/TradeCore.Api.csproj.user
src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs
tests/Shared/ExactTextObservationReader.cs
```

Initial untracked paths (all fourteen preserved):

```text
MEE_PROJECT_HANDOVER.md
TRADECORE_HANDOVER_CODEX_02.md
docs/PHASE5_STAGE3A21_FINAL_NATIVE_REVALIDATION.md
docs/PHASE5_STAGE3A21_FINAL_PROVIDER_ACCEPTANCE_PLAN.md
docs/PHASE5_STAGE3A21_POSTGRESQL_VALIDATION.md
docs/PHASE5_STAGE3A21_TYPMOD_REMEDIATION.md
docs/PHASE5_STAGE3B_ARCHITECTURE_DRAFT.md
tests/TradeCore.IntegrationTests/ExactProviderAcceptanceSupport.cs
tests/TradeCore.IntegrationTests/ExactProviderAdditionalAcceptanceTests.cs
tests/TradeCore.IntegrationTests/ExactProviderNativeTextAcceptanceTests.cs
tests/TradeCore.IntegrationTests/ExactProviderReaderLifecycleAcceptanceTests.cs
tests/TradeCore.IntegrationTests/ExactProviderTypmodPostgresTests.cs
tests/TradeCore.UnitTests/ExactProviderAllowlistAcceptanceTests.cs
tests/TradeCore.UnitTests/ExactProviderTypmodTests.cs
```

Final inventory: the above eight tracked paths plus **src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs** (**9 modified tracked**); the above fourteen untracked paths plus **tests/TradeCore.UnitTests/ExactProviderParameterTests.cs** and **docs/PHASE5_STAGE3A21_AUD01_PARAMETER_REMEDIATION.md** (**16 untracked**). New ignored build/evidence files are below E: bin/obj paths, outside Git inventory. No staged files, commits, pushes or worktree changes.

All 22 incoming paths matched their entry SHA-256 hashes before the documentation update. Required new milestone sections were inserted in PROJECT_STATUS, ROADMAP, DECISIONS and DEVELOPER_HANDOFF; original document bodies remain byte-preserved and independently checked against retained entry copies. Remaining 18 incoming changed/untracked files, including both historical handovers, API launch/IDE configuration, typmod implementation and shared observer, remain unchanged. No RiskCalculator, messaging, settlement, schema or exchange changes.

## Remaining gates and independent review

No database/PostgreSQL integration tests or connections, API launch, secret-store access, migrations, grants/security changes, trading, recovery-source access or package restore occurred. Offline tests establish production parameter admission/accounting only. They do not establish native binding/type/OID behavior, server metadata, transport, persistence or physical memory guarantees. Unchanged UTF8 connection preflight and complete EF execution remain native validation gates. Existing citext/unknown-OID qualifications and all permission/runtime identity/browser/capacity/durable recovery/backup limitations remain.

An independently attributable reviewer who did not author this implementation/tests must review the allowlist, inference pinning, NULL/type-name/carrier rules, cumulative charge behavior, source and retained control/final results. Any fresh native validation requires separate explicit authorization. No self-acceptance or final provider APPROVE/ACCEPT verdict is issued. Stop after this AUD-01 milestone; Stage 3B, Stage 4, Phase 6 and execution/trading do not follow automatically.
