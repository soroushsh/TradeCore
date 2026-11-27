# Phase 5 Stage 3A.2 numeric-array and canonical-codec remediation

2026-11-27, Asia/Dubai. **Implemented and tested; request a fresh independent Stage 3A.2 audit.** No self-approval, durable-persistence claim or next-stage authorization. Phase 5 remains incomplete.

## Scope and independently reproduced counterexamples

Reviewed the required arithmetic/capacity/provider/audit reports, status, roadmap, decisions, actual provider source and tracked/untracked checkpoint. Before changing application code, reran the independently authored Stage 3A.1 alternate-path probe against the current assemblies and dedicated read-only database. Both blockers reproduced. The user calls them **F3 arrays** and **F4 codecs**; these correspond to F3-A/F3-B in the previous audit.

| Counterexample | Fresh before result | After result under the same tight numeric quotas |
|---|---|---|
| LINQ Contains, BigInteger[1] containing 2^65536-1 | Accepted; native array envelope 9,898 bytes under InputBytes=2,000; only 2,031,652 modeled bytes charged | CapacityExceeded before native encoding/dispatch; committed input=24, modeled bytes=541,952 in the retained probe |
| SELECT numeric[] containing 6,000 decimal digits under IntegerBits=16,384 | Returned a 19,932-bit coefficient, modeled bytes=297,216 | Rejected before coefficient construction. With the original InputBytes=2,000, payload byte quota rejects first (input=121 / modeled bytes=443,968). A separate permitted PostgreSQL case with sufficient byte quota verifies bit-limit rejection itself. |
| Money mapping GenerateSqlLiteral, 19,729 digits | Accepted under OutputBytes=10,000; output charge=0 | CapacityExceeded before formatting |
| Inherited EF JSON helpers, 19,731-character input/output | Accepted under 2,000 input / 10,000 output; corresponding byte charges=0 | Unsafe inherited helper is unavailable. Explicit bounded Stage 1 JSON codec rejects the same input/output. |
| Native EF JSON `+0001`, negative signs under fa-IR | Noncanonical input accepted; culture-dependent output | Explicit codec rejects noncanonical input and emits identical ASCII `"-3"` in en-US/fa-IR, charging exactly 4 UTF-8 bytes |

The same numeric limits remain explicit: the original 8,000,000 modeled-byte profile was not enlarged to make rejections pass. New collection tests supply a separate **explicit count cap** (usually 4), bounded by the existing profile's AllocationSteps. No permissive production default was added.

Reproduction evidence: `%TEMP%/TradeCoreStage3A2-15126b3ab24d425cad446ab9455d151a`, `before-counterexamples.txt`, `AfterProbe/Program.cs`, `after-counterexamples-final.txt`. The before probe is preserved unchanged in the previous audit directory. The new after probe checks rejection/positive controls independently of the new xUnit tests. Credentials/connection strings are never printed.

## F3: bounded native arrays

### Explicit policy and supported shapes

[ExactNumericPolicy.cs:23](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs:23) accepts an explicit `maximumArrayElements` in addition to the immutable CapacityProfile. It must be nonnegative, fit CLR array limits and not exceed the profile's configured AllocationSteps. The original one-argument constructor remains compatible and sets **0: array conversion disabled**, rather than inventing a count allowance. Scalar behavior remains available. Null, empty and nullable-element semantics are preserved when collections are explicitly enabled.

Supported inputs/results are one-dimensional BigInteger / nullable-BigInteger arrays and Lists. Unknown/lazy enumerables are rejected **before enumeration**. Jagged/multidimensional arrays, nonstandard lower bounds, ranges/multiranges and collection SQL literals are explicitly unsupported. No JSON-array format was invented. The bounded aggregate operation may reject an array below the count cap if its remaining bytes/work/operation quota cannot accommodate it.

Provider format/resource model are **bigint-numeric-components-v3 / exact-provider-resources-v3**. [Scope matching](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderOperation.cs:49) now includes the provider count cap as well as Profile.Hash; [model cache identity](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialDbContext.cs:40) also includes it. The count cap is an explicit provider policy, not a new field silently inserted into the Stage 2 certificate/profile hash grammar. Tests use explicitly versioned synthetic profiles; retained Stage 2/2.1 profiles/certificates/reservation contracts are unchanged. Future production composition must retain the provider configuration/model too.

### Parameter/converter/comparer boundary

[ExactNumericArrays.Snapshot:31](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericArrays.cs:31) checks count, reserves bounded collection copies/framing/iteration and snapshots mutable inputs before native conversion. Every non-null immutable BigInteger is checked against the active profile and prepays native encoding into the shared meter. No fractional, decimal or floating-point adapter is used. The snapshots prevent later caller mutations from changing the bound parameter.

[ExactTypeMappingSource.cs:31](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactTypeMappingSource.cs:31) supplies guarded native collection mappings. Their public converters, CreateParameter, model/key/provider comparers and snapshots use the same bounded paths. This covers direct mapping APIs, not just executed queries. Inherited arbitrary collection enumeration is removed from the supported conversion surface. EF comparison hashes are only in-process change-tracking hashes; they are not canonical certificate/idempotency digests.

[ExactProviderCommandInterceptor.cs](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderCommandInterceptor.cs) additionally recognizes Array | Numeric parameters and snapshots raw caller-created parameters before Npgsql execution. Scalar Numeric validation is retained; unsupported numeric ranges reject. These guards apply only in the isolated exact context, not to a caller deliberately bypassing it through an unrelated raw Npgsql connection.

### Preallocation-safe result parsing

[ExactProviderDataReader.cs:20](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderDataReader.cs:20) no longer delegates numeric arrays to Npgsql's whole-array BigInteger decoder. It obtains the public raw field stream through `GetFieldValue<Stream>` and invokes [ReadBinary:51](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericArrays.cs:51):

1. Read fixed header metadata; reject unsupported rank/OID/null flags/lower bounds.
2. Check count and reserve framing/result-array resources **before allocating the result collection**.
3. Check each encoded length and reserve byte scanning before reading the numeric payload. Reject special signs, malformed lengths/scales/digits and unsupported magnitude headers.
4. Prepay bounded coefficient work before exact base-10000 BigInteger multiplication/addition. Check intermediate/final bit lengths. Fractional nonzero limbs reject; exactly integral trailing fractional zeros preserve value.
5. Return only the complete exact result; null elements require a nullable array, and trailing binary bytes reject.

There is no whole-array native allocation before count inspection and no authoritative value escapes from a rejected partial result. The fixed header/stream object still has bounded overhead. Npgsql may already have buffered network/row bytes before this boundary: that is **provider-owned receipt**, not eliminated by the decoder. Physical allocator/GC/native memory guarantees are not claimed.

## F4: bounded canonical literals and JSON

### Actual mapping boundary

[ExactTypeMappingSource.cs:50](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactTypeMappingSource.cs:50) replaces BigInteger's native mapping **only inside ExactFinancialDbContext**. Direct GenerateSqlLiteral and GenerateProviderValueSqlLiteral call the metered invariant component formatter, including null literal accounting. Unit converters/native NUMERIC types and 28/28/112 semantic scales remain intact. Collection literal APIs reject before conversion; parameterized arrays are the supported path. Scalar literals contain canonical integer characters only; tests execute those trusted generated literals and compare them with bound Numeric/BigInteger parameters. No external string is interpolated as a financial literal.

**Why inherited JSON helpers are disabled:** EF Core 10's [FromJsonString/ToJsonString methods](https://raw.githubusercontent.com/dotnet/efcore/v10.0.15/src/EFCore/Storage/Json/JsonValueReaderWriter.cs) are nonvirtual; FromJsonString encodes the complete input before reaching a custom reader. Replacing only FromJsonTyped cannot enforce a pre-encoding quota. The exact mapping therefore advertises **no JsonValueReaderWriter**, including its array element mappings. Getter overrides preserve that restriction across clones and explicitly supplied native element metadata. This explicitly closes the inherited bypass instead of returning a misleading partially guarded helper. Stage 3A never implemented JSON-column persistence; none is enabled here.

### Explicit Stage 1 codec, unchanged schema

[ExactProviderJson.cs:20](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderJson.cs:20) / [Deserialize:43](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderJson.cs:43) provide the supported direct codec APIs:

- BigInteger, PriceUnits, QuantityUnits, MoneyUnits: **canonical ASCII integer strings**, e.g. `"1"` for one 10^-112 MoneyUnits book unit.
- Rational and ExactRationalComponents: ordered lowercase **`{"numerator":"-1","denominator":"3"}`**. Components remain independent and canonical, never divided into an approximate scalar.
- Nullable values retain JSON null. Escaped/localized/ambiguous integer strings, extra/reordered/duplicate members, negative zero, unreduced/invalid rational pairs, malformed Unicode/JSON and trailing content reject. Structural JSON whitespace remains compatible with Stage 1.

No schema ambiguity was found in Stage 1's opt-in ExactJson contract, and no replacement format was invented. The explicit helper preserves that shape and exact values while adding the shared operation meter. It does not change global API serializer options or the completed Phase 4 pipeline.

[ExactProviderEncoding.cs:11](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs:11) prepays bounded Unicode scanning, measures with strict UTF-8 without replacement fallback, then charges **actual UTF-8 bytes before allocating the encoded buffer**. SQL/text/debug paths also use actual encoded counts rather than four-times-character accounting. Serializer output consists only of the existing ASCII grammar, so its complete framed byte count is known before component string construction. Cheap lower bounds reject impossible output before power/format allocations; charged exact-length preparation resolves bit/digit boundaries without rounding.

JSON input is charged once as a complete document; internal component parsing still charges work/scratch/bit validation without charging the same input bytes again. Component token lengths are checked before GetString copies them. Complete output, including quotes/member names/braces, is reserved before formatting. Rational deserialization validates via the metered canonical-pair boundary; serialization trusts the immutable Stage 1 Rational invariant while checking retained component bounds. No System.Decimal, double or float intermediary is introduced.

## Boundary, meter and version evidence

All new operations require the active shared arena. Missing/disposed/mismatched profiles and changed count caps fail closed. Public component helpers, codec methods, array converter/copy/comparer/parameter paths and typed materialization were inspected; unsupported untyped, streaming, approximate and numeric-container getters reject. Provider service replacement remains isolated; no production context/DI registration is changed.

Verified tests include:

- Array count **0 / 1 / configured maximum 4 / 5 rejected**; null/nullable/repeated/signed values; mutable-input isolation; oversized element within otherwise valid input; malformed/truncated headers; rank/lower-bound/OID/special/fraction rejection; unknown enumerable rejection before its enumerator runs.
- Signed coefficient **2^512-2 / 2^512-1 accepted, 2^512 rejected**; actual PostgreSQL **positive and negative 65,536-bit dense array coefficients** round-trip exactly.
- Individually valid tiny coefficients whose aggregate native/copy charge exceeds the unchanged **8 MB** arena reject; exact modeled-byte -1/exact/+1 cases do not exceed their caps.
- Complete JSON **input/output byte -1/exact/+1** cases; multibyte UTF-8 -1/exact/+1 preflight, malformed surrogates and canonical rejection; large signed units/ratios, one book unit, zero/null, en-US/fa-IR, repeated serialization, direct mapping literals/converters/comparers and JSON helper availability.
- Independent shared-operation concurrency charges accumulate without reset; scope count mismatch rejects. Existing profile-version/certificate/reservation tests remain passing.

Fresh after-probe observations (current-thread cumulative allocation, prepared operands excluded): direct literal rejection **9,192 bytes**, JSON output **576 bytes**, JSON input **864 bytes**. These include ordinary exception/first-use overhead, are not statistically independent benchmarks, and are not peak heap/RSS or production memory guarantees. Initial probe input construction was moved outside the measurement interval; the final log/source record that corrected boundary.

One actual permitted small binary-array read under the same tight 8 MB profile returned exactly `[1,-7]` with **26 shared operations / 199 input bytes / 1,247,336 modeled bytes / 1,247,800 work units**. Thus legitimate small arrays remain usable while the original oversized examples reject. Scalar native reads retain their earlier conservative full-range reservation; this stage does not weaken that guard. The array decoder can reserve from inspected metadata because it owns coefficient construction.

## Actual final validation

| Final permitted Release check | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Full solution build | **0 warnings / 0 errors** | 0 | — |
| Full unit suite | **660** | **0** | **0** |
| New unit cases, subset | **55** | **0** | **0** |
| Full integration suite | **163** | **0** | **5** |
| Actual PostgreSQL SELECT cases, subset | **138** | **0** | — |
| New PostgreSQL cases, subset | **21** | **0** | — |

The remaining **25 integration passes** are offline/SQLite. **Zero filter exclusions**. All **605 prior unit / 142 prior integration passing test names** remain present and passing, including all **117 previous PostgreSQL SELECT cases**, F1/F2 regressions, Stage 1/2/2.1, RiskCalculator and MessageBuilder. Counts are xUnit cases, not assertion counts or statistically independent samples. Existing Release benchmark cases run with the full unit suite; no new provider performance certification is claimed.

Five unchanged installed-ledger tests remain explicitly skipped for unapproved schema/grants: owner/migrator/schema isolation; history/admin ACLs; negative INSERT/UPDATE privileges; administrative posting invocation; installed immutable/deferred triggers. They were neither enabled nor substituted with mocks. No durable financial commit/rollback/concurrent settlement test ran.

Intermediate development runs found one JSON exception-classification expectation and one test SQL brace issue; both were corrected without weakening existing assertions. Earlier warnings on the two deliberately constructed test SQL expressions are locally documented/suppressed: only fixed tokens and metered canonical BigInteger literals are used, never external input. Only the final counts above are acceptance-run results; intermediate evidence remains separate.

Dependencies unchanged: .NET SDK **10.0.404**, CLR/EF **10.0.15**, Npgsql EF/ADO **10.0.4**, PostgreSQL **18.7**. No package installed/upgraded. Actual PostgreSQL connections use only existing PaperTradingTest User Secrets and the restricted runner; database/session/current role/public schema/read-only and privilege guards run before query work. The independent identity SELECT confirms **tradecore_paper_test / tradecore_paper_test_runner / public / read-only=on**. No development database, superuser, schema/permission/credential operation or PostgreSQL write.

Reproduce using existing restore assets:

```powershell
dotnet build TradeCore.sln -c Release --no-restore
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c Release --no-build --no-restore
dotnet test tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj -c Release --no-build --no-restore
```

Evidence directory above contains release-build-final.txt, **unit-stage3a2-complete.trx / integration-stage3a2-complete.trx**, before/after counterexamples, AfterProbe source, class inventories and baseline hashes. Temporary file evidence needs retention; it is not production audit durability.

Completion checks: required documentation saved/read back and hashed; tracked/untracked changes inspected against the starting checkpoint. All build/test/probe commands finished; compiler/build servers shut down gracefully, with **zero remaining matching build/test/probe subprocesses**. No subagents were spawned. Existing uncommitted work was preserved.

## Exact Stage 3A.2 file changes

New source:

- src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactTypeMappingSource.cs.
- src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericArrays.cs.
- src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderJson.cs.
- src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactProviderEncoding.cs.

Modified source in that directory: ExactNumericPolicy.cs, ExactProviderOperation.cs, ExactFinancialDbContext.cs, ExactProviderCommandInterceptor.cs, ExactProviderDataReader.cs, ExactQuerySqlGeneratorFactory.cs.

New tests: tests/TradeCore.UnitTests/ExactProviderArrayCodecTests.cs; tests/TradeCore.IntegrationTests/ExactProviderArrayCodecPostgresTests.cs. No existing test assertion or skip changed. Documentation: this report, PROJECT_STATUS.md, ROADMAP.md, DECISIONS.md. Pre-existing tracked/untracked remediation/audit work remains preserved; no automatic commit/push.

## Remaining risks and approval stop

- Independent review must verify the new binary-array protocol parser, guarded mapping/converter/comparer composition and deliberate JSON API restriction. No self-approval of F3/F4 or complete provider safety is claimed.
- EF/Npgsql internal extension compatibility is version-pinned; upgrades require revalidation. Logical cost envelopes need production calibration/composition, including provider-owned buffering/model/JIT/native work. No complete physical memory protection or guaranteed-close certificate is established here.
- Explicit count policy must be retained with the future provider-inclusive configuration/certificate. Arrays with missing count policy reject; unsupported ranks/bounds/enumerables/ranges/JSON collections are not silently coerced or enumerated.
- Durable entity/ledger/store persistence, transactional rollback, concurrent financial settlement, authenticated administration and production reservation authority remain unimplemented/unverified. The permission/schema freeze remains active.

RiskCalculator SHA-256 remains **4209764C4FD3DE849E3D68AA6723150934D73D6A8B607F1415B00B261BF74531**. Stage 1/2/2.1 source/contracts, Phase 4, existing EF models/snapshot/migrations/SQL, security configuration and credentials remain unchanged. No Financial Ledger, Transactional Store, Stage 3B/4/6, execution or paper/live trading activation. Phase 2 browser verification remains DEFERRED.

**Request a fresh independent Stage 3A.2 safety audit. Stop for manual review/approval; do not proceed automatically.**
