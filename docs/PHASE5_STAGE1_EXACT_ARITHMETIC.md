# Phase 5 Stage 1: isolated exact arithmetic core

Date: 2026-11-27 (Asia/Dubai). Stage 1 implementation only. No PostgreSQL connection, mapping, ledger, transaction store or execution integration is included.

## Implementation

The new namespace `TradeCore.Application.FinancialArithmetic` uses only the .NET standard library in the existing Application project. No project, package, API, dependency-injection registration, existing decimal model or serializer configuration was changed.

| File | Contract |
|---|---|
| `CanonicalNumbers.cs` | Explicit input digit/scale limits; strict ASCII integer and plain finite-decimal parsing; normalized coefficient/scale values; invariant formatting and exact nominal rational conversion. |
| `Units.cs` | Immutable PriceUnits and QuantityUnits at scale 28, MoneyUnits at scale 112; exact same-unit arithmetic, explicit nominal/component codecs and tick/step alignment. |
| `Rational.cs` | GCD-normalized immutable ratios; positive denominators; default/zero=0/1; exact cross-cancelled arithmetic/comparison, floor/ceiling and canonical reduced n/d parsing. |
| `ExactInteger.cs` | Signed mathematical floor/ceiling for either denominator sign, exact step alignment and opt-in explicit bit-budget checks/addition/multiplication. |
| `FinancialPrimitives.cs` | Linear-USDT notional/fee formulas, rational theoretical margin, cumulative prefix allocation, exact posted/residual decomposition and fixed-anchor evaluation/rebase. |
| `ExactJson.cs` | Opt-in bounded unit-component string and normalized numerator/denominator pair codecs; no default API codec replacement. |

No `System.Decimal`, float or double arithmetic, implicit compatibility conversions or approximate quotients exist in this namespace. All coefficients/components/calculation results are BigInteger or Rational. ExactDecimal names a coefficient/scale representation; it is not CLR decimal. Arithmetic operations have exact mathematical results subject to finite machine resources.

Prices/quantities/money are distinct types. Multiplication into money is explicit: with V=10^28 and scale-28 p,q,k,r components, notional units=p*q*k*V and fee units=p*q*k*r. Inputs to the product primitives require positive price/quantity/multiplier and fee rate in [0,1); multiplier/rate/leverage atoms finer than 28 places fail. This does not authenticate instrument metadata, implement exposure limits or authorize an order.

## Canonical representation and failure behavior

- `new MoneyUnits(1)` is one **book unit**, nominal 10^-112 USDT. Its component `ToString()`/JSON is `"1"`; `ToNominalString()` inserts the decimal point exactly. A component is never implicitly treated as one nominal USDT.
- `ParseUnits` reads canonical signed integer components. `ParseNominal` reads canonical plain decimals and scales exactly. Price/quantity finer than 28 places and money finer than 112 places are rejected; exact finer values remain representable as Rational, including delta/2 and delta/3.
- Finite decimal text has no exponent, plus sign, whitespace, redundant leading/trailing zeros, localized digits or negative zero. The explicit coefficient/scale constructor normalizes redundant zeros without changing value. `ToRational()` preserves any accepted finite input exactly.
- Rational construction normalizes signs/GCD. Its canonical text parser rejects unreduced pairs, zero/negative denominators and noncanonical components. JSON is exactly the ordered pair `{"numerator":"-1","denominator":"3"}`. Duplicate/unknown/reordered members, numeric tokens, escaped numeric strings and malformed components fail. Structural JSON whitespace is handled by System.Text.Json; canonical reserialization supplies stable bytes.
- Required `ExactInputLimits` bounds lexical digits (including fractional padding) and scale before BigInteger parsing/powers. JSON checks UTF-8 token lengths before extracting strings. Oversized reads/writes fail without truncation. Limits are supplied by the caller; no production precision/resource default was invented.
- Malformed canonical input throws FormatException (JsonException at JSON boundaries); precision/input/work limits throw ExactArithmeticLimitException; zero divisors throw DivideByZeroException; invalid mathematical domains throw argument exceptions. Failed operations return no approximate result. Exception messages never echo raw input.
- Signed floor uses quotient/remainder, not rounded division. For -1/3 book unit, posted=-1 and residual=2/3. No monetary primitive automatically converts that residual into another cash credit.

Example (pure arithmetic, no order execution):

```csharp
var input = new ExactInputLimits(maxDigits: 512, maxScale: 128); // example only
var price = PriceUnits.ParseNominal("0.00000035", input);
var quantity = QuantityUnits.ParseNominal("0.000001", input);
var multiplier = ExactDecimal.Parse("1", input);
var rate = ExactDecimal.Parse("0.00000001", input);
var fee = FinancialProducts.Fee(price, quantity, multiplier, rate);
// Exact nominal fee: 0.0000000000000000000035 USDT; no decimal intermediate.
var halfBookUnit = ResidualDecomposition.FromBookUnits(new Rational(1, 2));
// Posted=0 units; Residual=1/2 unit, retained exactly.
```

## Weighted allocation invariants

`FixedAnchor` evaluates original Q/A/Pa against cumulative C/X. It never recursively rounds remaining cost. Side is fixed LONG/SHORT; `P=Pa+side*(X-A*C/Q)` and remaining cost=A*(Q-C)/Q. Rebase adds exact new notional to remaining cost, carries current lifetime PNL and preserves its posted/residual decomposition. Flat positions require a new epoch rather than a rebase.

Construction also enforces that `Pa-side*A` is integral book units. Otherwise integer exit notional could not produce integral final gross PNL. This rejects an inconsistent anchor early. Every accepted anchor therefore has zero residual at full close; actual historical provenance, ownership and capacity validation belong to future layers.

Prefix allocations telescope exactly. The caller supplies committed ordering; the core does not choose execution order, implement OCO, post claims or manage positions. Residual reversals are arithmetic differences, not ledger implementation. Fees are exact products; these helpers do not debit balances or charge fees.

## Validation evidence

The full solution build passes with **0 warnings/errors**. Unit tests: **281 passed, 0 failed, 0 skipped**, comprising all **176 existing** and **105 new** cases. Safe integration selection: **24 passed, 0 failed, 5 skipped**; **9 PostgreSQL cases excluded before execution**. No PostgreSQL connection was opened, including read-only preflight. Existing skipped tests need the unapproved ledger schema/runtime privileges; they were not converted to mocks or reported as PostgreSQL success.

New coverage includes canonical malformed/oversized/segmented JSON, en-US/fa-IR round trips, coefficient/GCD/default-zero normalization, signed division boundaries, tiny prices/quantities/fees, one 10^-112 book unit, delta/2 and delta/3, values beyond CLR capacity, budget failures, tick/step edges, prefix/margin conservation, LONG/SHORT PNL, decreasing claims, rebase and final-flat invariants. Seeded properties include 2,000 rational identity cases, 200 wide-ratio cases, 400 unit/nominal round trips, 1,000 prefix partitions and **1,000 LONG/SHORT histories with 3,489 reductions and 837 decreasing residuals**. Assertions inside these tests are not additional xUnit test cases.

Final diagnostic Debug-build sample: **5,000 fixed-anchor evaluations using 2,048-bit input took 320 ms** on .NET 10.0.15 during the full suite (an earlier sample was 539 ms). These are Stopwatch observations, not a production benchmark, throughput/p99 guarantee or basis for choosing K. No benchmark package was installed or latency assertion added.

Reproducible commands (do not run unfiltered solution tests under Stage 1):

```powershell
dotnet build TradeCore.sln --no-restore
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-build --no-restore
dotnet test tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj --no-build --no-restore --filter 'FullyQualifiedName!~PostgresPaperLedgerSchemaTests&FullyQualifiedName!~PaperTestIdentityTests&FullyQualifiedName!~FinancialPrecisionBoundaryTests.PostgreSql&FullyQualifiedName!~FinancialPrecisionBoundaryTests.InstalledTestNumeric'
```

The filter was reviewed against the selected test inventory: it excludes two schema tests, one identity test, four cast theory cases and two other numeric catalog/read cases. Existing unit preflight/configuration tests use injected failures/offline metadata; identity/messaging integration uses SQLite. Test fixtures, skip assertions and security gates were not weakened.

## Remaining technical risks and next stage

1. BigInteger/GCD work is exact but finite-resource. Operators do not silently impose a global magnitude cap. Input limits and optional per-node budget primitives are **not** the admission-time capacity certificate. Full resource traces, measured K/H/work/byte limits and preserved close reservations remain unimplemented.
2. Unit types do not carry an asset/profile/epoch envelope. Their scale is fixed by type; the future trusted boundary must bind USDT/instrument/profile identity, metadata and schedules. A JSON component string alone is not an API financial contract.
3. Provider mappings, component schema, compound identities/counters, ledger/seals, administrative integration and the transactional store remain absent. PostgreSQL financial acceptance tests did not run. Passing isolated arithmetic does not prove atomicity, idempotency or concurrent close safety.
4. The source atom/domain bounds in the approved proposal remain future admission checks. Wide numeric construction in this library neither increases accepted risk nor bypasses the unchanged decimal entry gate.

**Recommended Stage 2, only after separate manual approval:** implement and benchmark the offline, versioned capacity-profile/certificate and bounded operation-trace layer against this core, including headroom for previously admitted closes and immutable policy identity. Keep it disconnected from persistence/execution. Request explicit scope approval before EF/Npgsql mapping work or any PostgreSQL connection; schema/permission changes require their own review. No Stage 2 task starts automatically.

Stage 1 arithmetic implementation and permitted validation are complete. Phase 5 remains incomplete. RiskCalculator and MessageBuilder remain unchanged; Phase 2 browser verification remains deferred. No migration, credentials/permission change, paper/live execution or Phase 6.
