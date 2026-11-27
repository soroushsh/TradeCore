# Phase 5 Stage 3A.1 independent final provider safety audit

2026-11-27, Asia/Dubai. **Recommendation: REQUEST CHANGES.** F1 and F2 are resolved for the supported isolated provider paths. F3 remains incomplete: two independently reproduced **P2** findings affect numeric containers and exposed EF mapping codecs. No unresolved P1 was identified. Passing tests do not override these counterexamples. Phase 5 remains incomplete; stop for manual approval before remediation or another stage.

## Scope and method

Read the required Stage 3A.1 remediation, prior Stage 3A audit/provider report, Stage 2.1 final audit, Stage 2/Stage 1 reports, financial precision audit, status, roadmap and decisions. Historical prototype/report claims were assessed against the current implementation. Reviewed the tracked diff **and untracked** provider, regression-vector and test sources, public construction/conversion APIs, EF model/services, installed dependencies and actual SELECT results.

Git baseline is `aabd55a` plus the existing uncommitted remediation and audit files. A fresh SHA-256 inventory of all tracked/untracked files was captured before work. **Zero baseline files changed during inspection, builds, tests and independent probes**, before the four authorized documentation changes. No application or repository test code was edited. The independent probe is outside the repository and links the existing model/connection fixture as the system under test; its BigInteger oracle, additional vectors and API probes are independently written.

## Findings by severity

| Item | Severity / outcome | Evidence |
|---|---|---|
| F1: integer division | Previous P1 **resolved** | Actual translated `pg_catalog.div`, CLR oracle parity, signed/boundary/large vectors, predicates and CASE; explicit zero-divisor failures. |
| F2: rational construction | Previous P2 **resolved** | Immutable constructor validates the complete pair for direct/entity/DTO/anonymous and tracking/no-tracking shapes. No invalid whole pair escaped. |
| F3-A: numeric containers bypass guards | **P2, blocking** | Ordinary LINQ array parameter avoids native encode accounting; actual EF SELECT materializes a 19,932-bit integer array under a 16,384-bit policy and an 8 MB arena. |
| F3-B: exposed mapping codecs bypass policy | **P2, blocking** | Public SQL-literal/JSON helpers accept 19,729/19,731 characters against 10,000 output / 2,000 input quotas; byte counters do not change. JSON also accepts noncanonical input and uses culture-dependent negative signs. |

### F3-A — P2: collections reach native conversion without scalar protections

Sources:

- [ExactProviderCommandInterceptor.cs:27](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs:27) matches **exactly** Numeric, not Numeric combined with Array; [line 30](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs:30) charges only a scalar BigInteger. A BigInteger array/list is neither that scalar nor a string.
- [ExactProviderDataReader.cs:14](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderDataReader.cs:14) identifies only type-name `numeric`; [line 21](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderDataReader.cs:21) protects only `GetFieldValue<BigInteger>`. At [line 31](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderDataReader.cs:31), `GetFieldValue<BigInteger[]>` for `numeric[]` delegates directly to Npgsql, without native prepayment or component validation.

**Independent actual PostgreSQL reproduction, outbound:** explicitly configured synthetic profile, IntegerBits=65,536, InputBytes=2,000, OutputBytes=10,000, EstimatedBytes=8,000,000. Prepare `n=(1<<65536)-1` outside measurement and `list=new[]{n}`; execute through the normal scoped ExactProbeContext:

```csharp
rows.Select(x => list.Contains(x.Coefficient)).SingleAsync();
```

Generated SQL:

```sql
SELECT t."Coefficient" = ANY (@list)
   AND t."Coefficient" = ANY (@list) IS NOT NULL
FROM (
    SELECT 1::integer AS "Id", 1::numeric AS "Price",
      2::numeric AS "Quantity", 3::numeric AS "Money",
      @c::numeric AS "Coefficient", NULL::numeric AS "OptionalPrice",
      @n::numeric AS "Ratio_Numerator", @d::numeric AS "Ratio_Denominator"
) AS t
```

The actual collection parameter is CLR **System.Numerics.BigInteger[]**, NpgsqlDbType **Array | Numeric** (underlying integer -2147483635). Query succeeds with false for source Coefficient=1. Whole-operation usage is **1,486 input bytes / 2,031,652 modeled bytes**. A separate SELECT of `octet_length(pg_catalog.array_send($1::numeric[]))` confirms the same numeric-array binary envelope is **9,898 bytes**, already larger than the entire 2,000-byte input quota. The missing native scalar reservation alone would exceed the 8 MB modeled arena. Element conversion/ordinary command charges do not account for array framing, encoding and all native work.

**Independent actual PostgreSQL reproduction, inbound:** pin all four component/product bit limits to 16,384 with the same 8 MB arena. Execute:

```csharp
db.Database.SqlQueryRaw<BigInteger[]>(
    "SELECT ARRAY[repeat('9',6000)::numeric] AS \"Value\"")
  .SingleAsync();
```

EF returns **BigInteger[1]** with **19,932 magnitude bits**. Usage is only **297,216 modeled bytes / 388 input bytes**. The value exceeds the pinned component policy, and the full native receive envelope was not charged. This is an executed EF query/materialization counterexample, not a reflection-created reader, direct raw-connection opt-out or hypothetical provider allocation.

No lossy value was observed in this array: the defect is acceptance outside the configured resource/magnitude boundary. It defeats the fail-closed guarantee. If collections are outside Stage 3A's supported surface, reject them explicitly before encoding/decoding; leaving ordinary Contains and SqlQuery paths operational is not rejection. Otherwise require bounded collection dimensions/counts, shared framing/element/native accounting and per-component validation. Broader containers/domains need an explicit allowlist or independently verified handling; this audit does not claim every possible container has been reproduced.

### F3-B — P2: native EF mapping helpers escape the guarded codecs

Sources:

- [ExactFinancialMappings.cs:22](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialMappings.cs:22) installs a component-validation converter over the ordinary native mapping. [Mark:49](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialMappings.cs:49) adds type/annotations, without replacing or disabling its literal/JSON codecs.
- [ExactQuerySqlGeneratorFactory.cs:25](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactQuerySqlGeneratorFactory.cs:25) guards scalar SQL visitor constants. It does not intercept direct calls to the model's public `RelationalTypeMapping.GenerateSqlLiteral` or `JsonValueReaderWriter`, and [line 31](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactQuerySqlGeneratorFactory.cs:31) delegates other constant shapes to the inherited generator.
- In contrast, the intended [FormatComponent:62](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs:62) and [ParseComponent:80](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs:80) are bounded and reject the original direct-call counterexamples.

Independent offline reproduction uses the same valid tight profile and active shared scope. Obtain Money's actual model mapping:

```csharp
var mapping = db.Model.FindEntityType(typeof(ExactProbeRow))!
    .FindProperty("Money")!.GetRelationalTypeMapping();
var n = (BigInteger.One << 65536) - 1;
mapping.GenerateSqlLiteral(new MoneyUnits(n));
mapping.JsonValueReaderWriter!.ToJsonString(new MoneyUnits(n));
mapping.JsonValueReaderWriter.FromJsonString("\"" + canonicalN + "\"");
```

| Actual API | Result | Missing accounting |
|---|---|---|
| GenerateSqlLiteral | Accepts **19,729 characters**, output quota 10,000 | Output delta **0**; only 525,312 modeled component bytes charged. No bounded codec reservation. |
| JsonValueReaderWriter.ToJsonString | Accepts **19,731 characters**, including JSON quotes | Output delta **0**. |
| JsonValueReaderWriter.FromJsonString | Accepts the same **19,731-character** JSON under input quota 2,000 | Input delta **0**. Parsing precedes the component-only converter. |
| FromJsonString of `"+0001"` | Returns MoneyUnits(1) | Canonical ingress grammar is bypassed. |
| ToJsonString of MoneyUnits(-3), en-US/fa-IR | `"-3"` / `"\u200E\u22123"` | Native formatting uses current culture; identical values do not have identical canonical encoding. |

These are APIs exposed by the actual configured EF mapping, not a caller independently invoking arbitrary BigInteger arithmetic. Guarding only ToQueryString/scalar SQL visitor calls does not close the inherited API surface. The installed [Npgsql 10.0.4 mapping source](https://raw.githubusercontent.com/npgsql/efcore.pg/v10.0.4/src/EFCore.PG/Storage/Internal/Mapping/NpgsqlBigIntegerTypeMapping.cs) confirms the native JSON helper uses ordinary BigInteger parsing/formatting. The observation above comes from the installed runtime, not a documentation assumption.

No JSON-column persistence is authorized or implemented. That limits present impact, but does not make these exposed codecs bounded or canonical. Supply metered invariant helpers at the actual mapping boundary or explicitly reject unsupported helpers. Do not silently normalize noncanonical stored/request representations. Preserve Stage 1's separately approved canonical JSON behavior.

## F1: independent SQL arithmetic verification

Reviewed [ExactSqlVisitorFactory.cs:23](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactSqlVisitorFactory.cs:23), [static Divide:36](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactSqlVisitorFactory.cs:36), integral-constant handling at line 53, and [division error classification:58](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs:58).

Independently re-executed the original **SQL expression** as a control: NUMERIC `(10^40-1)/10^40` produces integral **1**, while `pg_catalog.div` and CLR BigInteger produce **0**. No old binary was rebuilt or application source rolled back. The remediated LINQ expression generates:

```sql
SELECT pg_catalog.div(-t."Coefficient", @power)
FROM (
    SELECT 1::integer AS "Id", 1::numeric AS "Price",
      2::numeric AS "Quantity", 3::numeric AS "Money",
      @c::numeric AS "Coefficient", NULL::numeric AS "OptionalPrice",
      @n::numeric AS "Ratio_Numerator", @d::numeric AS "Ratio_Denominator"
) AS t
```

For c=10^40-1 and power=10^40, execution/materialization returns **0**. Actual numeric parameters were inspected as BigInteger. PostgreSQL documents [div's truncation toward zero](https://www.postgresql.org/docs/18/functions-math.html); the local experiment independently verifies the installed server.

The independent matrix has **36 vectors**, including all eight specifically requested small divisions, exact/zero cases, four sign combinations at 97/255/777/2049/8193-bit input constructions and positive/negative near-integer boundaries. Each compares scalar execution, predicate and CASE against **System.Numerics.BigInteger**, not the provider's code. Generated SQL is checked separately. These are deterministic correctness cases, not statistically independent observations.

The repository's 44 actual PostgreSQL vector cases additionally test 4,096/65,536-bit dense values, exact divisibility, negative divisors, and repeated quotient expressions. Four static Divide/inline-literal cases and three zero-divisor cases pass. SQLSTATE 22012 becomes DivideByZeroException. No decimal/double/float intermediate, approximate SQL quotient followed by truncation, or substituted floor was found in this translation. F1 is resolved within this query scope.

## F2: canonical-pair verification

[ExactRationalComponents:67](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialMappings.cs:67) has exactly one private two-component constructor, no parameterless constructor and no property setters. It invokes the current pinned policy's [ReadRational:96](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs:96) before publishing the object. Public From checks scope/profile; ToRational checks the retained profile. EF's actual constructor binding reaches this boundary even without an owner entity callback.

Independent SELECT probes exercised **40 shape/pair combinations**: full owner, direct complex value, DTO, anonymous and tracked owner for canonical positive/negative/zero/large pairs and invalid 2/4, 0/2, negative denominator and zero denominator. No invalid whole pair escaped. A large 3,001-bit numerator / power-of-two denominator remained exact. Public factory controls and standard JSON deserialization were also tested: factory preserves the canonical pair; standard deserialization of ExactRationalComponents is unsupported and fails, rather than constructing an invalid value. No JSON persistence feature is inferred.

The repository's 17 vectors each execute six tracking/no-tracking/materialization shapes, plus six actual NULL/fraction/NaN/Infinity cases. They pass. Denominator positivity, GCD=1, zero=0/1, signed exactness and component caps are enforced; unreduced storage is rejected, not repaired. The native integer reader rejects fractional/special components before pair construction. Raw scalar numerator/denominator projections remain integers, not an object certified as a Rational. Stage 1's general Rational constructor intentionally normalizes ordinary mathematical inputs; it is not a substitute for validating a stored pair. No normal public whole-pair construction bypass was found; arbitrary full-trust reflection/uninitialized-object fabrication is outside this contract.

## Resource accounting: verified improvements and limits

Reviewed the complete policy, operation scope, cost model and [CapacityOperationBudget.cs:25](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityOperationBudget.cs:25) provider bridge. Scalar/shared-scope improvements are real:

- Original direct Format/Parse 19,729-byte counterexamples now reject before formatting/parsing: independent current-thread rejection allocations **640 / 632 bytes**, excluding prepared input. Missing operation, profile substitution and nested replacement reject.
- Independent cumulative input/output -1/exact/+1 cases reject/accept as intended, and reopening a budget retains consumed resources. Adversarial 4,096-bit Fibonacci normalization rejects before GCD consumption. The suite also exercises logical byte/work/node/GCD boundaries, independent worker ownership, atomic shared charges, converter cache reuse, disposal and predecode instrumentation.
- Supported scalar binding prepays native encoding. Supported scalar typed reads prepay a 435,413-bit envelope before Npgsql constructs a coefficient and then validate magnitude. Per-row caching avoids duplicate scalar decode. Scalar approximate/untyped getters reject. Ratio normalization is cumulatively prepaid before the local metered Euclidean engine.
- Native receive's modeled reservation is extremely conservative: approximately 189.6 billion modeled bytes with test factors=2. The test fixture's 100 TB **logical** arena is not a physical allocation or production default. The independent large matrix explicitly expands only its synthetic input quota to 100 MB so the combined probe remains one cumulative scope. An earlier 10 MB matrix run exhausted its input budget and failed closed; it was retained as diagnostic evidence, not a provider failure.

These improvements do **not** cover F3-A/B. Application-controlled container dispatch and exposed mapping codecs must be guarded before invoking native work; they cannot be classified solely as unavoidable driver buffering.

Physical memory availability, Npgsql socket/result buffering before interception, EF query/model compilation/JIT/GC/native pools and server execution remain outside the proven logical model. No hard allocator cap, production performance bound or provider-inclusive close certificate is established. Resource models require calibration and composition before any future admission/execution claim. Existing certificates are not reinterpreted as covering the provider.

## Actual build, dependency and PostgreSQL evidence

| Audit execution | Passed | Failed | Skipped / excluded |
|---|---:|---:|---:|
| Full Release solution build | 0 warnings / 0 errors | 0 | — |
| Full unit suite | **605** | **0** | **0 / 0** |
| Full permitted integration suite | **142** | **0** | **5 / 0** |
| PostgreSQL tests, subset of integration | **117** | **0** | **5 blocked ledger cases / 0** |
| Offline/SQLite integration cases, subset | **25** | **0** | — |

The five ledger tests are separately unexecuted, not extra PostgreSQL passes. Counts overlap: do not add subsets. The new **106 unit** / **78 PostgreSQL** cases are included above. All **499 previously passing unit test names** are still present and passing. The fresh suite includes Stage 1/2/2.1 and RiskCalculator/MessageBuilder regressions. Full unit execution includes the 14 existing Release benchmark cases; no new provider-performance or 24-process benchmark certification is claimed by this audit.

The independent positive-control probe finishes with **1,002 assertions**, including command/parameter checks, 36 SQL vectors and 40 rational shape/pair combinations. The alternate-path probe verifies **12 checks**, deliberately confirming the blocking counterexamples. These are additional audit checks, not xUnit cases or proof that the unsafe behavior is acceptable. Initial probe compilation/setup mistakes were corrected outside the repository; final positive/alternate runs both exit 0 and retain source/output.

Installed/loaded versions: **SDK 10.0.404; executing CLR 10.0.15; EF Core 10.0.15; Npgsql EF/ADO 10.0.4; PostgreSQL 18.7**. Verified SDK, resolved project assets and loaded/server versions separately. No dependency was installed, upgraded or replaced. The internal Npgsql extension points remain version-sensitive.

### Database safety and what SELECT tests establish

Only `ConnectionStrings:PaperTradingTest`, from existing .NET User Secrets, was loaded. No fallback, secret output or configuration changes. The fixture verifies localhost target/database/login before connecting, applies read-only startup, and catalog-validates privileges before test work. Independent identity SELECT confirmed:

- current_database = **tradecore_paper_test**.
- session_user = current_user = **tradecore_paper_test_runner**.
- current_schema = **public**, search path pinned to public,pg_temp.
- transaction_read_only = **on**.
- No superuser, CREATEDB, CREATEROLE, replication or BYPASSRLS attributes; existing fixture also rejects ownership/migration memberships and prohibited permissions.

Actual query parameters, SQL, return CLR types and canonical components were inspected. All data/catalog statements were SELECT; transaction control was BEGIN/disposal rollback of read-only transactions. No setup table, DML, DDL, migration/provisioning, permission/credential change or connection to tradecore/postgres/migrator occurred.

The 117 repository PostgreSQL passes are **30 original exact transport/materialization + 78 remediation + 9 older read-only cases**. They establish SELECT-based native transport, generated SQL and EF materialization. They do **not** establish entity commit/reload, durable persistence, schema constraints, financial rollback, concurrent settlement or recovery. Source fixture table `public.stage3a_exact_probe` is metadata only. Catalog tests accept the empty schema and must not be described as installed-ledger acceptance.

### Five skipped tests; zero excluded tests

The five skipped integration tests are the **same five prerequisite-blocked ledger cases**, not two groups of five. All retain their original Skip reason in [PostgresPaperLedgerPrivilegeTests.cs:12](E:/Projects/TradeCore/tests/TradeCore.IntegrationTests/PostgresPaperLedgerPrivilegeTests.cs:12): separately approved schema provisioning/runtime grants are required.

| Unexecuted test | Exact blocker / safety reason |
|---|---|
| RuntimeRoleCannotCreateSchemaObjectsOrBecomeAnOwnerOrMigrator | Final role/schema setup remains unapproved; expected ledger-owner role is absent. |
| RuntimeRoleHasNoDirectHistoryWritesOrAdministrativeExecution | Requires installed named financial tables and administrative function for ACL checks. |
| RuntimeRoleCannotInsertJournalOrAlterAccountProjection | Requires installed schema; its negative INSERT/UPDATE probes are forbidden by this audit. |
| RuntimeRoleCannotInvokeAdministrativePostingEvenForInvalidInputs | Requires installed reviewed function/ACLs; administrative invocation is not authorized. |
| LedgerHistoryGuardsAndDeferredConstraintsAreInstalledAndEnabled | Requires installed financial triggers/deferred constraints, which are not approved/applied. |

The formerly excluded **nine SELECT cases now actually pass**: two schema/catalog/independent-session cases, one database identity case, four legacy precision/cast theory cases, one legacy decimal-read rejection and one installed-numeric inventory case. Hardened [PaperTestConnection.cs:54](E:/Projects/TradeCore/tests/TradeCore.IntegrationTests/PaperTestConnection.cs:54) now defaults to read-only and refuses writable mode before connecting. No filter exclusions were used. Legacy decimal compatibility tests are a separate older path; they are not a decimal intermediate in the new exact provider. No skip or security assertion was weakened during this audit.

## Regression assessment and missing acceptance tests

The 106 new unit cases include 44 CLR-only oracle cases; they do not individually prove translation. The 44 actual SQL vector cases supply that counterpart. Six rational shapes per vector are assertions within 17 xUnit cases, not 102 independent test cases. Scalar decode traps are instrumentation, not PostgreSQL evidence. Exact boundary and scope tests are meaningful, but only cover the selected scalar APIs; they miss the inherited codecs and collection dispatch found here.

Required before a fresh approval recommendation:

1. Array/list/nullable/empty/multiple-element numeric parameter and result tests, via both ordinary LINQ and SqlQuery/FromSql. Either reject unsupported containers before work, or meter and validate them completely. Include -1/exact/+1 count, wire/input, byte/work and component-bit boundaries; oversized native result must not escape.
2. Direct model mapping GenerateSqlLiteral and JSON reader/writer tests, including no scope, exhausted scope, oversized input before parsing, output bounds, profile mismatch and en-US/fa-IR cross-culture round trips. Unsupported JSON must fail explicitly if it is outside the provider contract.
3. Collection/compound forced SQL constants and inherited literal-generation paths; prove preallocation accounting rather than a later rejection after serialization. Scalar EF.Constant coverage is insufficient.
4. Retain all positive scalar/ratio/division behavior, old counterexamples, scope/cache/concurrency/certificate/reservation tests. Exercise native/container paths with independent decoder-call instrumentation and actual read-only PostgreSQL where applicable.

No new Stage 1/2.1 regression was found in the executed suite. The existing exact scalar/native paths preserve BigInteger, scale-28 PriceUnits/QuantityUnits and scale-112 MoneyUnits; fractions/NaN/Infinity fail, negative zero normalizes by value in PostgreSQL while canonical text rejects it, nullable fields retain NULL, tracking detects wide changes and same-profile models reuse without reusing a mutable arena. No CLR decimal/float/double fallback, financial SQL injection or secret logging was found in these supported paths. F3-A/B limit the broader safety/canonicality claims.

All **46 legacy numeric policies** remain unchanged: 19 D inputs/settings, 10 E28, 13 book-money B, 2 rational-derived R, 2 frozen L. No nominal column was reinterpreted as integral units, no legacy history rewritten and no actual exact schema installed. Mapping this matrix, preserving historical units and proving durable integrity remain future gates.

## Verified, simulated and unverified properties

| Category | Assessment |
|---|---|
| Verified | Scalar integer SQL quotient and transport; supported whole-rational constructor validation; intended scalar canonical/metered codecs; existing logical-budget/profile/cache/Unicode/certificate regressions; actual restricted read-only SELECT execution; reproduced F3-A/B counterexamples. |
| Simulated / limited | Decoder trap instrumentation; offline logical resource estimates; Stage 2.1 in-memory shared-authority consumption, injected failure/recovery and known-fixture process tests. These are not production durability. |
| Unverified production | Physical resource reservation/calibration, provider-inclusive close certificates, durable reservation authority/profile retention, persistent entity writes/materialization, ledger/transaction-store atomicity/reconciliation, administrative identity integration, concurrent financial settlement and runtime deployment security. |

## Reproduction, saved evidence and stop

Evidence directory: **C:/Users/Tarahan/AppData/Local/Temp/TradeCoreStage3A1Audit-a37e7f211f6b462e9829493656eff6c8**. Contains baseline hashes, Release build log, audit-unit.trx, audit-integration.trx, class inventories, independent-probe.txt, alternate-probe.txt and independently written Probe source. Local evidence must be retained; temporary-directory retention is not production audit durability. No database evidence was deleted.

```powershell
dotnet build TradeCore.sln -c Release --no-restore
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c Release --no-build --no-restore
dotnet test tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj -c Release --no-build --no-restore
# In the evidence directory; project uses existing local dependencies and empty package sources:
dotnet run --project Probe/Probe.csproj -c Release --no-restore -- online
dotnet run --project Probe/Probe.csproj -c Release --no-restore -- alternate
```

Only repository changes made by this audit: this report, PROJECT_STATUS.md, ROADMAP.md and DECISIONS.md. Pre-existing tracked/untracked remediation is preserved. RiskCalculator SHA-256 stays **4209764C4FD3DE849E3D68AA6723150934D73D6A8B607F1415B00B261BF74531**; Phase 4, SQL/migrations/models, credentials and security configuration are unchanged. No commit/push, financial writer/store, execution or trading activation. All build/test/probe commands finished; build/compiler servers shut down gracefully, with zero remaining matching build/test/probe processes. The three historical child agents are completed; no new agents were spawned. Required documents were saved/read back; tracked/untracked changes and whitespace checks were reviewed.

**REQUEST CHANGES:** F1/F2 satisfy their scoped checks; F3 does not satisfy complete public/provider-path accounting and canonicality. Two P2 findings remain. Wait for explicit manual remediation approval. No automatic Stage 3B/4/6, persistence implementation or trading. Phase 2 browser verification remains DEFERRED; Phase 5 remains incomplete.
