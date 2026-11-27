# Phase 5 Stage 3A.1 exact provider safety remediation

2026-11-27, Asia/Dubai. **Implementation and permitted verification complete; request a fresh independent Stage 3A audit.** This report does not approve Stage 3A, complete Phase 5 or authorize Stage 3B/4, persistence or execution.

## Scope and independent before/after evidence

Read the Stage 3A implementation/independent audit, Stage 2.1 final acceptance, Stage 2 capacity and Stage 1 arithmetic reports, status, roadmap and decisions. Re-ran the independently authored audit probe **before editing source**. All three counterexamples reproduced against the installed provider/PostgreSQL, including the original raw SQL and actual CLR parameter types. Historical audit files and evidence are preserved.

| Finding | Fresh before reproduction | After remediation |
|---|---|---|
| F1: signed near-integer division | ±(10^40−1)/10^40 returned +1/−1 instead of CLR zero; 23/3 > 7 returned true | Returns **0/0**; predicate **false**; 23/3 materializes as **7** |
| F2: rational direct projection | 2/4, 0/2 and −2/4 escaped; full-owner materialization rejected | All six whole-value result shapes reject invalid pairs; canonical values remain exact |
| F3: codec quotas | Accepted 19,729 ASCII bytes against input 2,000 / output 10,000 | Rejected before numeric parsing/formatting; measured rejection **632 / 640 bytes** |
| F3: native conversion | Approximately 40.7 MB native typed-read allocation accepted without accounting under an 8 MB modeled profile | Shared reservation rejects before native decoding; unit boundary instrumentation records **zero decode calls / 1,184 bytes** |
| F3: GCD | Each ratio read previously started a separate local allowance | Complete normalization envelope prepaid cumulatively; adversarial 4,096-bit Fibonacci case rejects before execution, **1,632 bytes** |

Allocation observations are current-thread cumulative managed bytes for the measured boundary, excluding test operand preparation. They are not peak live heap, native memory, RSS, latency guarantees or statistically independent benchmark samples. The decode-call observation is a unit instrument at the actual wrapper/driver boundary; separate real PostgreSQL tests verify tight-arena rejection. It is not presented as a PostgreSQL measurement.

The new independent after-probe verifies the original expressions, direct/anonymous rational projections, a valid 1/3 control and codec quotas using its own expected-result assertions. It reports the same restricted database identity/version and executes SELECT data/catalog statements only.

## F1: exact integer quotient

[ExactSqlVisitorFactory.cs:23](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactSqlVisitorFactory.cs:23) changes the translated BigInteger division expression to schema-qualified **pg_catalog.div**. [Static Divide:36](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactSqlVisitorFactory.cs:36) follows the same path, refusing an unsupported server expression rather than silently introducing a client fallback for that method.

Before:

    SELECT t."Coefficient" / @divisor > @threshold
    FROM (... 23::numeric AS "Coefficient" ...) AS t

After, retained independent query:

    SELECT pg_catalog.div(t."Coefficient" + @offset, @power)
    FROM (
        SELECT 17::integer AS "Id", 11::numeric AS "Price",
          13::numeric AS "Quantity", 19::numeric AS "Money",
          23::numeric AS "Coefficient", NULL::numeric AS "OptionalPrice",
          @n::numeric AS "Ratio_Numerator", @d::numeric AS "Ratio_Denominator"
    ) AS t

Here power=10^40 and offset=power−24. The result is zero, including the corresponding negative numerator. PostgreSQL's [integer quotient function](https://www.postgresql.org/docs/18/functions-math.html) truncates toward zero; no intermediate rounded division, floor substitution, decimal/double/float or finite rational approximation is used. Negative divisors preserve CLR semantics.

Both the source function and the generated SQL are tested against actual PostgreSQL. SQLSTATE **22012** maps to a fixed-message DivideByZeroException at [command failure:58](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs:58) and reader error handling. The read-only transaction is disposed after the error; no failed SQL transaction is reused.

The expanded regressions also exposed implicit integral literals retaining a boxed Int64 under BigInteger metadata. They now receive an integral CLR value/type before SQL generation. [ExactQuerySqlGeneratorFactory.cs:25](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactQuerySqlGeneratorFactory.cs:25) meters forced BigInteger/unit SQL literals and emits an explicit numeric cast, so a small scalar literal cannot return int4/int8 unexpectedly. This closes a real alternate formatting path discovered during remediation.

Regressions: **44 signed CLR/SQL vectors**, including the requested halves, odd quotients, zeros, exact divisibility, negative divisors, 40-digit near-integer boundaries, 4,096-bit and maximum **65,536-bit** operands. Each PostgreSQL vector covers scalar materialization, a comparison and an actual CASE expression. Four further cases cover static Divide and inline positive/negative divisors; three zero-divisor cases match the CLR exception. Unit oracles separately check quotient/remainder reconstruction, remainder sign and mathematical-floor distinction.

## F2: canonicality at construction

[ExactFinancialMappings.cs:67](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialMappings.cs:67) now has:

- One private constructor accepting both mapped BigInteger scalar values.
- Read-only numerator/denominator properties; no parameterless constructor or post-construction setters.
- Constructor-bound validation through the current pinned policy's metered ReadRational.
- An immutable validated Rational and profile identity retained internally; later ToRational checks the active profile and component bounds without repeating GCD.

The actual installed EF complex-type constructor binding passes both properties into that boundary. It is exercised by **full owner tracking/no-tracking, direct complex tracking/no-tracking, anonymous container and DTO constructor** result shapes. The entity-only materialization interceptor is removed; correctness no longer depends on an owner callback.

The storage pair must already be normalized: denominator positive, GCD=1 and zero exactly 0/1. Invalid stored data is rejected, not silently repaired. The retained Stage 1 metered normalization and normalized-rational construction are unchanged.

Seventeen pair vectors, each across six PostgreSQL shapes, cover positive/negative/repeating fractions, canonical zero, invalid zero/negative denominators, unreduced values and very large signed components. Six additional database-expression cases reject NULL, fractional, NaN and Infinity components in direct projection. Asymmetric numerator/denominator cap boundaries are covered offline.

Raw scalar projections of numerator/denominator are explicitly **integer components**, not a constructed or validated Rational. Any complete ExactRationalComponents object must pass its sole constructor. Arbitrary user-authored DTOs holding raw integers and general Stage 1 Rational construction remain distinct API contracts. Required direct CLR complex mappings remain the supported scope; no nested/shadow/JSON persistence feature was introduced.

## F3: explicit shared operation accounting

[ExactProviderOperation.cs:27](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs:27) requires an explicit caller-owned CapacityOperationBudget with the same immutable profile hash. No converter creates a fresh operation arena. Missing/disposed/mismatched scopes, nested replacement and competing independent ownership reject. Async continuations share the same authority; charges are synchronized. Reopening the same budget preserves consumed resources.

Typical isolated usage:

    var policy = new ExactNumericPolicy(retainedProfile);
    var budget = new CapacityOperationBudget(retainedProfile);
    using var operation = policy.BeginOperation(budget);
    // Codecs, EF parameter creation and all awaited materialization share this budget.

This is an intentional fail-closed requirement for the opt-in provider. Existing public conversion signatures remain; previously unmetered calls now require a scope. Mappings are supported through ExactFinancialDbContext, not as a promise that unrelated/raw Npgsql consumers automatically use these guards.

| Boundary | Enforcement |
|---|---|
| Component conversion / parameter object creation | [policy:40](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs:40): pinned magnitude check and charged component inspection before returning the unchanged value |
| Canonical formatting | [policy:62](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs:62): cheap lower length rejection, charged scratch/power/formatting envelope, exact signed output-length check before ToString |
| Canonical parsing | [policy:80](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs:80): input/lexical bounds before parsing; charged scratch; exact post-parse magnitude rejection |
| Ratio reconstruction | [policy:96](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs:96): prepay entire GCD/division envelope into the shared arena before the local trace/normalization |
| Native command encoding | [interceptor:16](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs:16): bound SQL/text encoding, inspect every BigInteger parameter, reject numeric parameters of incompatible CLR types and reserve native work before ExecuteReader |
| Typed decoding / scalar projections | [reader:18](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderDataReader.cs:18): reserve native receive envelope before constructing a BigInteger; validate returned magnitude even without an entity converter |
| Repeated field access / rows | Per-row immutable BigInteger cache avoids duplicate decode; each advance consumes a node; next row clears the cache |
| Alternate numeric getters | GetValue/provider-specific/decimal/double/float/string/narrow numeric paths reject; no implicit precision fallback |
| Forced SQL literals / debug SQL | Exact SQL generator uses the metered canonical codec; [debug factory:42](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactQuerySqlGeneratorFactory.cs:42) returns metered SQL with parameter names and omits parameter values |
| Unsupported execution | Existing SaveChanges refusal retained; non-query and untyped scalar execution rejected by the isolated interceptor |

[CapacityOperationBudget.cs:25](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityOperationBudget.cs:25) adds a nonnegative provider bridge. It atomically consumes cumulative input/output, modeled bytes, work, operation/GCD and allocation-node quotas. Its existing internal peak-size Sum/certificate semantics remain unchanged. Checked overflows fail closed; the provider reports counter exhaustion rather than publishing partial counters. Existing reservation/profile/certificate grammar, financial formulas and journal authority were not changed.

Model converters still capture only immutable policy information. The profile-sensitive cache remains reusable; conversion resolves the current operation arena rather than retaining the first context's mutable meter. Unit tests explicitly reuse a model across two independent budgets and verify the original budget is not charged by the second context.

### Versioned model and native boundary limitations

Provider format is **bigint-numeric-components-v2**, resource model **exact-provider-resources-v2**. [ExactProviderCosts.cs:9](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCosts.cs:9) records the conservative cost formulas. These are logical reservations, not a CLR memory preallocator:

- Component inspection: O(bits) reservation.
- Codec: fixed/encoded-buffer costs plus a conservative quadratic scratch/work term before parsing, decimal formatting and exact-length power computation.
- Normalization at scratch width b: at most 2b+1 Euclidean steps plus 16 marker/division/sign nodes. Each node uses the retained Stage 2 cost shape and safety factors. This upper envelope is charged first; the existing local engine still checks every primitive. Whole-operation counters cannot be reset by another ratio.
- Native read: reserve for **435,413 bits**, the integer upper bound derived from PostgreSQL's maximum 131,072 integral decimal digits, independently of the stored component's smaller permitted width. This prevents a tight budget from first allocating an unexpected wide coefficient and only then rejecting it. The numeric wire envelope uses two-byte base-10000 digits plus header, not a base-256 limb estimate.
- With the synthetic factors 2, one worst-range receive reservation is **189,612,478,072 modeled bytes / 379,196,958,642 work / 65,554 input bytes**. Actual measured small/large reads are much smaller. Conservative rejection is preferred over pretending an unverified smaller envelope is guaranteed.

The dedicated **test-only fixture profile is version 2**, with a **100,000,000,000,000 modeled-byte allowance**, to exercise multiple full-range receive reservations in one operation. It is not allocated memory, an accepted production profile or a permissive runtime default. Tight test profiles retain their actual 8 MB quotas and reject before decoding/encoding.

Npgsql socket/field receipt can already buffer before application interception. Server execution, EF model/query compilation/JIT, GC/native pools and physical availability are framework/provider-owned; the operation meter does not claim to preempt all of them. The receive reservation covers authentic PostgreSQL NUMERIC's range, not a malicious server/wire implementation. Very large values outside the pinned **65,536-bit maximum** reject after the prepaid native decode; unsupported bits never become an authoritative result. No rounded/truncated substitute is returned.

Native/codec logical formulas are conservative engineering envelopes supported by regression measurements, **not independently certified physical bounds or production calibration**. A future production composition must bind this provider model, framework support and row/transaction work into a new complete close-capacity certificate. Existing Stage 2.1 certificates are not silently relabelled as provider-inclusive guarantees; no existing reservation/execution flow is connected.

## Tests actually executed

| Final Release validation | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Full solution build | 0 warnings / 0 errors | 0 | — |
| Full unit suite | **605** | **0** | **0** |
| New unit regressions, subset above | **106** | **0** | **0** |
| Full permitted integration suite | **142** | **0** | **5** |
| New actual PostgreSQL cases, subset above | **78** | **0** | **0** |
| All actual read-only PostgreSQL cases, subset above | **117** | **0** | **0** |

All **499 previously passing unit test names** are still present and passing. Existing 30 provider unit and 30 provider PostgreSQL tests retain their assertions; scope setup is explicit. Stage 1 canonical/culture/quantum/arithmetic and Stage 2.1 Unicode/hash/certificate/reservation/concurrency cases pass. Existing RiskCalculator and MessageBuilder regressions pass.

The other **25 integration passes** are offline/configuration/SQL-generation and SQLite, including the new writable-mode rejection. They are not PostgreSQL persistence evidence. Native capability tests using direct Npgsql are transport controls, not proof of metered raw-ADO usage; actual EF and new scoped-reader tests establish the new provider boundaries.

The full suite includes the existing Release benchmark unit cases and process-recovery tests; all task test hosts/probes exited. No new production performance guarantee or 24-process benchmark re-certification is claimed.

During development, new tests exposed 40 implicit-integral-literal translation failures, one work-counter-overflow classification failure and two forced-literal metering failures. They were fixed without weakening assertions. Intermediate TRX files remain in evidence; **only the final counts above are acceptance-run results**.

Reproduce using existing restore assets, with the current hardened read-only fixture:

    dotnet build TradeCore.sln -c Release --no-restore
    dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c Release --no-build --no-restore
    dotnet test tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj -c Release --no-build --no-restore

No package version changed: SDK **10.0.404**, executing CLR/EF **10.0.15**, Npgsql EF/ADO **10.0.4**, connected PostgreSQL **18.7**. Version-sensitive provider extensions are deliberately isolated and must be re-audited on upgrades.

### Five skipped and nine previously excluded cases

The five existing PostgresPaperLedgerPrivilegeTests remain explicitly skipped: schema/owner isolation, history/admin permissions, negative journal/account writes, administrative invocation and installed trigger/deferred-constraint checks. Their approved-schema/grant prerequisites are absent; some contain INSERT/UPDATE or posting-function probes forbidden by this authorization. No skip/expectation was weakened.

All nine previously excluded cases were inspected and contain SELECT-only checks: two PostgresPaperLedgerSchemaTests, one dedicated identity case and six legacy precision/cast/catalog cases. [PaperTestConnection.cs:54](E:/Projects/TradeCore/tests/TradeCore.IntegrationTests/PaperTestConnection.cs:54) now starts **every** allowed connection read-only by default and rejects readOnly:false before configuration/connection. It still uses only the dedicated User Secrets key and all prior target/role/privilege checks.

After that hardening, all nine were safely executed and passed. **Zero filter exclusions remain.** A new offline case verifies writable mode cannot connect; the existing identity case also SELECT-checks transaction_read_only=on. No dedicated-database or role permissions were changed. Catalog absence of financial tables is not proof that a ledger schema was installed or correct.

All PostgreSQL connections authenticated the existing restricted tradecore_paper_test_runner against **tradecore_paper_test**, verified public schema/search path and rejected elevated role/ownership/migration privileges. No connection to tradecore, migrator or postgres. Explicit/implicit read-only transactions execute SELECT data/catalog statements only. The old legacy decimal tests are compatibility checks on their original separate path, not decimal intermediates in the exact provider.

## Exact change inventory and preserved boundaries

Modified application sources:

- src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityOperationBudget.cs — additive provider bridge and atomic publication.
- src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs — explicit arenas, charged codecs/GCD/native boundaries.
- ExactFinancialMappings.cs — immutable canonical constructor; ExactFinancialDbContext.cs — isolated service/interceptor composition.

New application files in the same ExactNumerics directory:

- ExactSqlVisitorFactory.cs.
- ExactQuerySqlGeneratorFactory.cs.
- ExactProviderOperation.cs.
- ExactProviderCosts.cs.
- ExactProviderCommandInterceptor.cs.
- ExactProviderDataReader.cs.

New tests: tests/Shared/ExactProviderRegressionVectors.cs; tests/TradeCore.UnitTests/ExactProviderResourceTests.cs; tests/TradeCore.IntegrationTests/ExactProviderRemediationPostgresTests.cs. Modified tests: shared ExactProviderFixture, both test csproj links, original ExactNumericProviderTests/ExactNumericPostgresTests scope setup, PaperTestConnection and PaperTestConfigurationTests.

Documentation: this report plus PROJECT_STATUS.md, ROADMAP.md and DECISIONS.md. The pre-existing untracked PHASE5_STAGE3A_INDEPENDENT_AUDIT.md and earlier dirty documentation were preserved. No automatic commit/push.

Evidence directory: **C:/Users/Tarahan/AppData/Local/Temp/TradeCoreStage3A1-b8a5abe5b325412393857b1c6253e0ed** contains baseline hashes, before/after counterexamples, independent Probe source, release-build-final.txt, unit-final.trx/integration-final.trx, safe diagnostic logs and intermediate runs. The probe uses the unchanged dedicated secret provider; credentials/connection strings are never printed.

RiskCalculator SHA-256 remains **4209764C4FD3DE849E3D68AA6723150934D73D6A8B607F1415B00B261BF74531**. Phase 4/MessageBuilder, financial arithmetic formulas, existing entities/model snapshot/migrations/SQL, credentials and roles/grants were not changed. No PostgreSQL writes, schema/database/permission operations, Financial Ledger, Transactional Store, execution/trading activation or Phase 6.

Remaining gates: fresh independent review of all three fixes and public/provider paths; provider API/version compatibility and production resource calibration; future provider-inclusive capacity proof; separately approved durable schema/entity/concurrency/rollback/financial acceptance. Phase 5 remains incomplete and the permission freeze remains active. Phase 2 browser verification remains deferred.

## Completion and shutdown safety

All final build/test/probe commands completed successfully. Existing ledger/pgtests/security background agents are completed; no new agent was spawned. MSBuild and compiler servers were gracefully shut down with exit code 0; the process inventory found **zero remaining build/test/TradeCore subprocesses**. The four required documents were read back successfully after saving. Tracked/untracked changes and protected-file hashes were checked; no subsequent project work is scheduled.

**No shutdown is scheduled.** Microsoft specifies that any shutdown timeout greater than zero implies forced application closure ([Windows shutdown documentation](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/shutdown)). The requested /s /t 120 therefore conflicts with the user's explicit no-force-close rule even without /f. No shutdown command, forced closure, administrator request or restriction bypass is attempted. This does not block completion of the remediation.

**Stop after this remediation and request a fresh independent Stage 3A safety audit. Do not proceed automatically.**
