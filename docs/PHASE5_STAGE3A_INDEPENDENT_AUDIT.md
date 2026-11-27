# Phase 5 Stage 3A independent exact provider audit

2026-11-27, Asia/Dubai. **Recommendation: REQUEST CHANGES. One P1 and two P2 findings remain.** This is an audit of the isolated provider, not authorization for remediation, durable persistence, Stage 3B/4 or trading. Phase 5 remains incomplete.

The findings below were reproduced independently against the installed assemblies and PostgreSQL, rather than inferred from the implementation report or passing test counts. Application and repository test code were not changed.

## Findings by severity

| Finding | Severity | Result |
|---|---|---|
| F1: translated BigInteger division silently changes results | **P1** | PostgreSQL rounding can produce an integral result that passes the exact reader/converter. Predicates also change meaning. |
| F2: direct rational complex projections evade canonical-pair validation | **P2** | Invalid pairs escape as ExactRationalComponents; only full-owner materialization or a later explicit ToRational call rejects them. |
| F3: provider conversions do not enforce the complete pinned resource policy | **P2** | Input/output quotas are bypassed, native work is unmetered and ratio reads reset local budgets. Predecode bounds are absent. |

These are defects in the exported provider surface, although no production execution flow is connected to it. No existing order, balance or database data was changed by these reproductions.

### F1 — P1: native NUMERIC transport does not give SQL BigInteger division its CLR semantics

Source: [ExactFinancialMappings.cs:31](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialMappings.cs:31) maps coefficients to native NUMERIC; the ratio fields use the same native type at [line 43](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialMappings.cs:43). [ExactFinancialDbContext.cs:13](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialDbContext.cs:13) installs cache/materialization services but no query-arithmetic restriction or exact integer-division translation.

Use the existing derived SELECT fixture, with Coefficient=23, a valid Ratio=1/3 and all other required columns present. In a verified read-only transaction:

    var divisor = new BigInteger(3);
    var threshold = new BigInteger(7);
    await rows.Select(x => x.Coefficient / divisor > threshold).SingleAsync();

Actual SQL includes:

    SELECT t."Coefficient" / @divisor > @threshold
    FROM (SELECT ... 23::numeric AS "Coefficient", ...) AS t

**Observed:** CLR expression is false because BigInteger 23/3=7; translated PostgreSQL returns true. Projecting 23/3 directly throws InvalidCastException because the fractional SQL result is not an integer. This rejection alone does not make the mapping safe:

    var power = BigInteger.Pow(10, 40);
    var offset = power - 24; // source coefficient is 23
    await rows.Select(x => (x.Coefficient + offset) / power).SingleAsync();
    await rows.Select(x => -(x.Coefficient + offset) / power).SingleAsync();

| Expression | CLR BigInteger | Actual EF BigInteger |
|---|---:|---:|
| (10^40−1) / 10^40 | 0 | **1** |
| −(10^40−1) / 10^40 | 0 | **−1** |

All operands fit comfortably inside the tested profile. PostgreSQL NUMERIC division rounds its finite quotient before the reader sees it. Once that result is integral, neither GetFieldValue<BigInteger> nor the bit validator can detect the lost information. This is a silent error, not an overflow, fractional-read failure or CLR decimal conversion. A separately written command interceptor also confirmed that the LINQ numeric parameter values were BigInteger, not decimal/double/float.

PostgreSQL distinguishes integral division from NUMERIC division and provides a separate integer-quotient function; see its [mathematical operators](https://www.postgresql.org/docs/18/functions-math.html). The installed mapping's NUMERIC selection agrees with [Npgsql EF 10.0.4 source](https://raw.githubusercontent.com/npgsql/efcore.pg/v10.0.4/src/EFCore.PG/Storage/Internal/Mapping/NpgsqlBigIntegerTypeMapping.cs). The finding is established by the actual queries, not just those references.

**Required remediation:** explicitly constrain the supported query surface, rejecting unsupported arithmetic before execution, or supply independently verified exact translations. Do not implement integer division as trunc(a/b): the quotient may already have rounded. Rational division must preserve the two components. Ordinary BigInteger truncation toward zero and the financial core's signed mathematical floor are different contracts.

**Missing tests:** positive/negative nondivisible quotients, near-integer results at several magnitudes, exact multiples and ±1 neighbours, predicates/CASE/subqueries as well as scalar projections, division by zero, and permitted add/subtract/multiply/remainder semantics. The existing [SELECT helper:94](E:/Projects/TradeCore/tests/TradeCore.IntegrationTests/ExactNumericPostgresTests.cs:94) round-trips operands without exercising LINQ arithmetic, so its passing tests do not cover this defect.

### F2 — P2: an entity-only materializer misses directly projected complex values

Source: [ExactFinancialDbContext.cs:42](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialDbContext.cs:42), particularly the owner enumeration at line 48. [ExactFinancialMappings.cs:35](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialMappings.cs:35) rejects nested/shadow shapes, but still allows a supported direct property to be projected independently. Individual numerator/denominator converters cannot establish a joint GCD/zero invariant.

For each synthetic pair 2/4, 0/2 and −2/4 in the same parameterized derived SELECT:

    await rows.SingleAsync();                         // rejects ArgumentException
    var pair = await rows.Select(x => x.Ratio)
                         .SingleAsync();             // succeeds, unchanged invalid pair
    pair.ToRational(policy);                          // rejects only at this later call

The fresh probe observed all three invalid component objects escape. A canonical 1/3 projection succeeds as a control. These are real EF/PostgreSQL projections, not reflection-created invalid objects. Complex values have no owning entity instance in this result shape, so the entity interceptor never performs its joint check. The component class's private EF constructor/setters at [line 69](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialMappings.cs:69) do not validate the pair themselves.

**Required remediation:** guarantee validation whenever the entire rational value is materialized, or reject unsupported projection shapes before command execution. Document raw scalar-component projections separately from a validated rational value; a caller should not receive an object advertised as canonical and be required to remember an extra validation call.

**Missing tests:** direct complex projection, projected DTO/anonymous containers containing the complex value, tracking/no-tracking variants, negative/zero numerator canonicality, required NULL components and invalid-pair projection under retained profiles. Existing [noncanonical entity tests:180](E:/Projects/TradeCore/tests/TradeCore.IntegrationTests/ExactNumericPostgresTests.cs:180) cover only the full-owner shape.

### F3 — P2: profile pinning is not complete provider resource enforcement

Source: [ExactNumericPolicy.cs:60](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs:60) formats directly through the Stage 1 codec; line 66 derives only a digit bound. Neither applies the profile's InputBytes, OutputBytes or shared operation meter. [ReadRational:70](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs:70) creates a fresh standalone BoundedArithmetic each time. No new provider method accepts/charges the existing [CapacityOperationBudget.cs:13](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityOperationBudget.cs:13) infrastructure contract.

Independent offline reproduction starts from the explicit synthetic fixture limits, then successfully constructs a new CapacityProfile/ExactNumericPolicy with:

    IntegerBits = 65536
    InputBytes = 2000
    OutputBytes = 10000
    EstimatedBytes = 8000000
    // Other limits retained from ExactProviderFixture.Policy().Profile.Limits.
    // Test-only identity: independent-provider-audit / version 7 / K=256.

Construct n=2^65536−1 outside the measurement interval:

| Operation | Expected quota enforcement | Actual result |
|---|---|---|
| FormatComponent(n) | reject output above 10,000 bytes before formatting | **accepts 19,729 ASCII bytes** |
| ParseComponent(that text) | reject input above 2,000 bytes before parsing | **accepts the same 19,729 bytes exactly** |
| EF CreateParameter for MoneyUnits(n) | participate in a bounded provider operation | accepts native BigInteger/Numeric without shared accounting |

Retained fresh-probe current-thread allocation observations: formatting **39,480 bytes**, parsing **121,176 bytes**. The profile is valid constructor input; it is not asserted to be a complete admitted close certificate. This reproduction establishes a public provider-policy bypass, not a bypass of Stage 2 admission itself.

The native reader adds a separate preallocation problem. A SELECT of the same 65,536-bit coefficient allocated **40,696,040 current-thread bytes** inside GetFieldValue<BigInteger> in the retained run; earlier fresh runs observed approximately 40.72 MB. The 8,000,000-modeled-byte policy subsequently accepts the value without accounting for that work. A 16,384-bit policy rejects it only after the native BigInteger already exists. These are cumulative managed-allocation observations, not peak live heap, working set, native memory or a statistical performance bound. EstimatedBytes is a logical model quota, not a hard CLR allocator cap; the absence of any provider charge is the issue, not an invented physical guarantee.

The installed driver's [BigInteger numeric reader/writer](https://raw.githubusercontent.com/npgsql/npgsql/v10.0.4/src/Npgsql/Internal/Converters/Primitive/NumericConverters.cs) and [numeric builder](https://raw.githubusercontent.com/npgsql/npgsql/v10.0.4/src/Npgsql/Internal/Converters/Primitive/PgNumeric.cs) allocate/construct native values before the EF converter can validate them. No profile-aware predecode boundary is installed. Native length limits and a post-read value check are not an operation reservation.

The Stage 3A report already discloses that complete provider accounting is deferred. That is an accurate limitation, but does not satisfy this audit's requirement that serialization/parameter conversion respect configured limits without bypassing Stage 2 metering.

**Required remediation:** define a provider-operation budget/envelope; preflight and charge codec/binding/native conversion/materialization/GCD and temporary work cumulatively; enforce byte bounds before parsing/formatting; and establish a verified predecode strategy for oversized results. Preserve retained profile identity, cost-model/version compatibility and existing close reservations. Independent bounded conformance tests may be prepared without authorizing a ledger, writer or database change.

**Missing tests:** -1/exact/+1 input/output quotas, signed encoded lengths, cumulative multi-column/multi-row budgets, repeated rational normalization, shared admission/verification/provider accounting, measured worst-shape native allocations, oversized-result rejection before decoding and failures preserving the original reservation. No provider-inclusive close capacity certificate is proved here.

## Verified implementation properties and compatibility

Actual installed/loaded stack:

| Component | Evidence | Version |
|---|---|---|
| SDK | dotnet --info/build | 10.0.404 |
| Executing CLR | independent Environment.Version | 10.0.15 |
| EF Core | project.assets + loaded DbContext assembly | 10.0.15 |
| Npgsql EF provider | project reference/assets | 10.0.4 |
| Npgsql ADO.NET | assets + loaded NpgsqlConnection assembly | 10.0.4 |
| PostgreSQL | verified read-only SELECT current_setting | 18.7 |

No package/dependency changes were made. The dotnet host entry is not used as the executing application's CLR version.

- **Native integral transport:** typed Numeric parameters contain BigInteger; mapped readers call GetFieldValue<BigInteger>. Positive/negative dense coefficients up to 65,536 bits and zero round-trip exactly. Independently added sparse and adjacent signed 10^19700 vectors preserve native and canonical text values. No arbitrary/unbounded magnitude guarantee follows beyond the explicit verified ceiling.
- **Scale semantics:** PriceUnits/QuantityUnits/MoneyUnits preserve integral component counts; their scales remain 28/28/112. The seven fixture properties use unconstrained numeric with no precision/scale typmod. No nominal amount or decimal scaling is injected by the converter. One money component remains 10^-112 nominal USDT.
- **Text versus binary:** the authoritative parameter path is native binary NUMERIC, not a text-write adapter. Independent numeric::text projections and canonical parsing verify the integer value. Text parameters in rejection tests are explicitly Text followed by a numeric cast. The factory parameters in full EF tests are Numeric/BigInteger.
- **Zero/lexical form:** canonical component parsing rejects −0, redundant zeros, exponent/plus/localized digits and fractions. PostgreSQL accepts textual negative zero and integral trailing fractional zeros, returning integer zero/the same integral value. This is value-preserving PostgreSQL representation behavior, not preservation of the original lexical scale. It must not be confused with nominal-money serialization.
- **Reader types:** GetFieldValue<BigInteger> returns BigInteger; default GetFieldType reports Decimal for NUMERIC. The probe's untyped GetValue on a huge coefficient rejected with ArgumentOutOfRangeException. The tested EF property mapping does not use that default path. DbType.Decimal in generated parameter comments denotes NUMERIC metadata, not evidence of a CLR decimal value.
- **Rational representation:** numerator and denominator are independent numeric columns. Factory/full-owner materialization validates positivity, GCD and zero=0/1 without decimal/double/float. Large signed components and 1/3 pass; 2/4 and 0/2 reject on that path. F2 limits this conclusion for other result shapes. The additional scratch-marker bit does not widen stored operands; shared resource coverage remains F3.
- **Tracking/null/cache:** existing metadata/comparer tests pass. Fresh tracked SELECT preserves nullable price=NULL and detects money changes beyond decimal capacity and a normalized ratio replacement. Same-profile model reuse and different-profile cache separation pass. Required NULL/fractional price reads reject; nullable database values bypass conversion as intended.
- **Write/update boundary:** all four SaveChanges calls are tested to throw. Conversion-to-provider parameter tests prove exact proposed outbound values, not an executed UPDATE/INSERT. SaveChanges overrides are not a universal database read-only sandbox: raw SQL/ExecuteUpdate are separate APIs. Server read-only transactions, constrained statements and the verified restricted connection provide this audit's actual protection. No such write API was invoked.
- **46-column compatibility:** the controlling audit still assigns 19 D + 10 E28 + 13 B + 2 R + 2 frozen L. Stage 3A is an opt-in fixture/foundation; it does not change those 46 legacy mappings, reinterpret nominal history, install canonical/integrality constraints or migrate the two frozen columns. Durable adaptation of that matrix remains unverified.
- **Certificate/profile integrity:** existing immutable-profile, hash/culture/tampering/resource/concurrency regressions pass and the relevant core files were unchanged during this audit. This is regression evidence for Stage 2.1, not evidence that certificates cover the new provider. The provider has no persistent certificate/profile association or durable reservation authority.

No direct CLR decimal, double or float fallback was found in the new exact converters/policy/materializer. **This does not remove F1: server-side finite NUMERIC division can silently round without any CLR decimal conversion.** No financial-input SQL interpolation or secret logging was found in the reviewed provider cases; operands are bound parameters, and SQL fragments are fixed test-controlled expressions.

## PostgreSQL test quality and actual execution

The [connection fixture:23](E:/Projects/TradeCore/tests/TradeCore.IntegrationTests/PaperTestConnection.cs:23) loads only the dedicated User Secrets key. It checks localhost/port/target/login before opening; it pins public,pg_temp, disables pooling/multiplexing/enlistment and suppresses sensitive provider details. [Read-only startup:54](E:/Projects/TradeCore/tests/TradeCore.IntegrationTests/PaperTestConnection.cs:54) enforces default_transaction_read_only=on before catalog verification. Catalog checks reject elevated attributes, unsafe memberships/ownership, schema/database create/temp and other prohibited rights.

Every new PostgreSQL case uses that opt-in read-only path, then [opens RepeatableRead and rechecks identity/read-only:26](E:/Projects/TradeCore/tests/TradeCore.IntegrationTests/ExactNumericPostgresTests.cs:26). Current database, session/effective user and public schema were independently verified as tradecore_paper_test / tradecore_paper_test_runner / public, with read-only=on and no elevated role attributes. No connection to tradecore, migrator or superuser was used.

Each case opens/disposes its own unpooled connection and transaction. All data/catalog statements executed by this audit are SELECT; transaction disposal rolls back the read-only transaction. The independent probe also catalog-verified that public.stage3a_exact_probe does not exist.

| New PostgreSQL test category | Actual cases passed |
|---|---:|
| Signed native binary/text vectors | 7 |
| Full EF unit/coefficient/nullable/ratio derived SELECTs | 5 |
| en-US/fa-IR smallest-unit/nominal verification | 2 |
| Fractional/NaN/Infinity rejection | 6 |
| Integral values with trailing fractional zeros | 3 |
| Required NULL/fractional EF price | 2 |
| Noncanonical full-owner rational rejection | 2 |
| Zero/negative external denominator rejection | 2 |
| Oversized external price rejected after native read | 1 |
| **Total** | **30** |

The test count is not a count of independent statistical samples: theory cases and multiple sign assertions share code. The full EF cases really exercise parameter construction and unit/complex materialization, but the source and destination are SELECT expressions. **None is an entity committed to, then reloaded from, a physical table.** Constraints, durable update/materialization, financial atomicity, rollback/concurrent settlement and production privileges remain unproved.

### Five skipped cases

All are pre-existing explicit skips in [PostgresPaperLedgerPrivilegeTests.cs:12](E:/Projects/TradeCore/tests/TradeCore.IntegrationTests/PostgresPaperLedgerPrivilegeTests.cs:12), requiring separately approved schema provisioning/runtime grants:

1. RuntimeRoleCannotCreateSchemaObjectsOrBecomeAnOwnerOrMigrator.
2. LedgerHistoryGuardsAndDeferredConstraintsAreInstalledAndEnabled.
3. RuntimeRoleCannotInvokeAdministrativePostingEvenForInvalidInputs.
4. RuntimeRoleCannotInsertJournalOrAlterAccountProjection.
5. RuntimeRoleHasNoDirectHistoryWritesOrAdministrativeExecution.

They did not execute. One contains prohibited-for-this-audit INSERT/UPDATE negative probes; another invokes an administrative posting function. They must not be enabled merely to improve the count. No skip or assertion was changed.

### Nine excluded older PostgreSQL cases

| File/class | Excluded cases | Reason |
|---|---:|---|
| PostgresPaperLedgerSchemaTests | 2 | Older identity/catalog fixture without the Stage 3A explicit read-only startup; installed-schema/independent-session checks, not exact provider tests. |
| PaperTestIdentityTests, in PaperTestConfigurationTests.cs | 1 | Older OpenVerifiedAsync call without readOnly:true; identity is freshly verified by all 30 selected cases. |
| FinancialPrecisionBoundaryTests.PostgreSqlNumericCastsAndWireValuesAreCheckedAgainstExplicitPolicies | 4 | Legacy decimal/typmod cast path and older fixture mode. |
| FinancialPrecisionBoundaryTests.PostgreSqlCanRepresentValuesThatMustBeRejectedByTheDecimalReadBoundary | 1 | Legacy decimal boundary/older fixture mode. |
| FinancialPrecisionBoundaryTests.InstalledTestNumericColumnsMatchTheOfflineModelWhenPresent | 1 | Existing numeric model/catalog, not new exact persistence; older fixture mode. |

These nine currently contain SELECT-based checks, not automatic migration execution. Exclusion avoids invoking the older connection mode under this audit's read-only requirements; it is not evidence that they passed or failed. The remaining 24 integration passes are 6 offline precision/JSON, 9 configuration, 4 offline EF migration-SQL generation/comparison, 3 SQLite messaging, 1 SQLite identity and 1 offline health-check case. No offline/SQLite result is counted as PostgreSQL financial evidence.

## Build, reproduction and evidence

| Executed check | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Full solution Release build | 0 warnings / 0 errors | 0 | — |
| Full unit suite | **499** | **0** | **0** |
| New provider unit cases, subset above | **30** | **0** | **0** |
| Permitted integration selection | **54** | **0** | **5** |
| Actual new PostgreSQL cases, subset above | **30** | **0** | **0** |

Nine older PostgreSQL cases were filtered out before execution, not counted as skips/passes. Existing capacity regressions/benchmark cases run inside the full unit suite; no new provider performance benchmark or production throughput/memory guarantee was established.

Reproduce using existing assets:

    dotnet build TradeCore.sln -c Release --no-restore
    dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c Release --no-build --no-restore
    dotnet test tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj -c Release --no-build --no-restore --filter 'FullyQualifiedName!~PostgresPaperLedgerSchemaTests&FullyQualifiedName!~PaperTestIdentityTests&FullyQualifiedName!~FinancialPrecisionBoundaryTests.PostgreSql&FullyQualifiedName!~FinancialPrecisionBoundaryTests.InstalledTestNumeric'

Evidence retained at **C:/Users/Tarahan/AppData/Local/Temp/TradeCoreStage3AAudit-fe7ee62a43044ffaa2fcb4247abdb78f**:

- release-build.txt, unit.txt / audit-unit.trx, integration.txt / audit-integration.trx.
- before.csv with SHA-256 for 196 tracked/untracked inventory files.
- Probe/Program.cs and Probe.csproj: independently written assertions, SQL/arithmetic oracle and parameter interceptor; no repository application/test edits. It links the unchanged shared model and verified connection guard as systems under test, using the existing dedicated User Secrets configuration. It does not copy/print secret values.
- independent-probes.txt contains the retained complete fresh reproduction and safe identity/version observations; probe-offline.txt contains the initial offline quota reproduction. The temporary project restored against empty package sources using already installed assets/cache; no package was added/upgraded.

Rerun the retained independent probe with:

    dotnet run --project <evidence>/Probe/Probe.csproj -c Release --no-restore

The probe exits successfully when the counterexamples are reproduced and control assertions hold; **that does not mean the unsafe results satisfy acceptance**. Its assertions/cases are separate from xUnit counts. Timing/allocation observations vary with JIT/pooling/GC and are not independent benchmark samples.

## Change inventory, unverified production properties and stop

Baseline was **aabd55a**, whose 51-file commit includes prior Stage 2/2.1 work as well as Stage 3A. Reviewed tracked history/diffs plus the untracked-file inventory; the working tree was clean before this audit, unlike the historical implementation checkpoint. Existing source/tests, dependency assets, metadata, connection queries and required architecture reports were inspected. All **196 baseline repository files remained byte-identical through inspection/build/probes before documentation edits**.

Authorized documentation changes only:

- This new independent audit.
- PROJECT_STATUS.md: current authorization, findings, actual validation and stop.
- ROADMAP.md / DECISIONS.md: concise audit outcome/manual-review gate, following repository milestone instructions.

RiskCalculator SHA-256 remains **4209764C4FD3DE849E3D68AA6723150934D73D6A8B607F1415B00B261BF74531**. Phase 4/MessageBuilder, exact arithmetic core, migrations/SQL, production EF model, dependencies and database/security configuration were not modified. No PostgreSQL writes/DDL, migrations/provisioning/permissions, credentials, commits or pushes. Existing SQLite tests use their isolated in-memory databases.

**Verified:** bounded native integral transport, typed property conversion, selected metadata/null/cache/tracking behavior and full-owner rational validation, plus the three counterexamples. **Simulated/expression-only:** fixture rows, prospective outbound parameter/update conversion and offline capacity/reservation tests. **Unverified:** committed entity persistence/constraints, durable multi-process reservations, provider-inclusive close capacity, migration compatibility, financial rollback/reconciliation/concurrency and production authorization.

Remediation must close F1-F3 with meaningful regressions and a fresh independent audit. Passing the current 499/54 tests is insufficient for approval. Later durable writes and the 46-column migration still require separate review/authorization; SELECT transport alone cannot approve them.

**REQUEST CHANGES. Stop and wait for manual approval. No remediation, Stage 3B/4/6, ledger/store/execution integration or paper/live trading starts automatically. Phase 2 browser verification remains deferred.**
