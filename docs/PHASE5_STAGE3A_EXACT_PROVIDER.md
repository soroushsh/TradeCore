# Phase 5 Stage 3A: exact EF Core / Npgsql provider

2026-11-27, Asia/Dubai. **Stage 3A implemented and verified; stop for manual review.** Isolated mappings and SELECT-only transport/materialization, not a financial writer or production persistence acceptance. No Stage 3B/4, ledger/store, execution or trading activation.

## Installed versions and verified path

| Component | Actual version |
|---|---|
| .NET SDK / runtime | 10.0.404 / 10.0.15 |
| EF Core | 10.0.15 |
| Npgsql EF provider | 10.0.4 |
| Npgsql ADO.NET | 10.0.4 (assembly 10.0.4.0) |
| Connected PostgreSQL | **18.7** |

No packages or dependency versions changed. The native path was tested before selecting the implementation:

`PriceUnits / QuantityUnits / MoneyUnits -> validating EF ValueConverter -> BigInteger -> Npgsql binary NUMERIC -> PostgreSQL NUMERIC -> GetFieldValue<BigInteger> -> validating EF converter -> original unit type`.

The installed native reader/writer round-trips positive/negative **65,536-bit** integers exactly. NUMERIC fractions and NaN/Infinity are rejected as BigInteger, not truncated. Npgsql documents BigInteger numeric support from 6.0 onward; the EF provider exposes supported ADO types. These documents support the design, while the tests establish compatibility with the installed versions. [Npgsql mappings](https://www.npgsql.org/doc/types/basic.html), [EF provider mappings](https://www.npgsql.org/efcore/mapping/general.html).

No textual write adapter or custom native type mapping is needed. Text reads are independent verification projections (`numeric::text`) parsed directly to BigInteger, with no GetDecimal or floating-point intermediate.

## Representation and mapping decisions

| Domain value | Provider CLR value | PostgreSQL metadata | Meaning of stored 1 |
|---|---|---|---|
| PriceUnits | BigInteger | unconstrained `numeric` | nominal price 10^-28 |
| QuantityUnits | BigInteger | unconstrained `numeric` | nominal quantity 10^-28 |
| MoneyUnits | BigInteger | unconstrained `numeric` | nominal money 10^-112 |
| Coefficient | BigInteger | unconstrained `numeric` | exact integer component |
| Rational numerator | BigInteger | independent unconstrained `numeric` column | exact signed component |
| Rational denominator | BigInteger | independent unconstrained `numeric` column | exact positive component |

These columns store **integral component counts**, not nominal monetary amounts. Unit scales remain Stage 1 semantics and model annotations; there is no persistence rescaling or numeric(p,s). A ratio remains n/d; no authoritative division into a finite NUMERIC or decimal occurs. Existing nominal/decimal columns cannot be reused for these counts without a separately reviewed migration/adapter.

Unconstrained NUMERIC avoids typmod scale coercion; it still has PostgreSQL implementation limits. The provider's explicit bit bounds are substantially below PostgreSQL's documented numeric range. [PostgreSQL NUMERIC](https://www.postgresql.org/docs/18/datatype-numeric.html).

Implementation:

- [ExactNumericPolicy.cs:9](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactNumericPolicy.cs:9): requires a supplied immutable CapacityProfile. Enforces component bits, bounded canonical text, rational numerator/denominator bounds, positivity and canonical reduction. No production profile/default admission limit is supplied.
- [ExactFinancialMappings.cs:11](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialMappings.cs:11): opt-in converters to native BigInteger, `numeric` with no precision/scale facets, and explicit format/semantic-scale annotations. All seven sample numeric properties, including nullable price and the two ratio fields, are verified against model metadata and actual EF parameter/read mappings.
- `ExactRationalComponents`: immutable EF **complex value**, not an owned entity requiring identity/join semantics. Its numerator and denominator are independent columns in the containing row (`Ratio_Numerator` / `Ratio_Denominator` in the fixture). Factories and whole-pair materialization validation reject noncanonical data instead of normalizing it silently. Stage 3A supports required, direct CLR entity properties only; nested/shadow rational mapping rejects during model construction, preventing an interceptor bypass. Default rational zero is 0/1; 0/2, 2/4, negative/zero denominator and missing required values reject.
- [ExactFinancialDbContext.cs:9](E:/Projects/TradeCore/src/TradeCore.Infrastructure/Persistence/ExactNumerics/ExactFinancialDbContext.cs:9): opt-in abstract context installs a stateless materialization interceptor and profile-hash/format-sensitive model cache. Same-profile models reuse safely; different profiles cannot inherit one another's converter limits. All SaveChanges overloads throw. There is no production context, entity registration, DI integration or writer. The mapping extensions are intended for this context contract.

EF nullable lifting preserves database NULL as null; required values reject NULL. BigInteger and unit structs are immutable and have exact comparison/snapshots. Tests prove change detection at magnitudes beyond System.Decimal and distinguish different column values, preventing a false round trip from swapped fields. Sensitive-data logging is not enabled.

## Capacity boundaries and rejection

V1's **verified maximum component width is 65,536 magnitude bits** (at most 19,729 decimal digits). The actual bound is the supplied profile's IntegerBits, which may be smaller. Profiles wider than the verified ceiling reject at policy construction; values outside the pinned range reject on both conversion directions. This is an explicit, tested provider-capability/resource boundary, not a market precision, decimal-place restriction, database typmod or production K default. Larger support requires a new verification/review, not silent acceptance.

Canonical text length is bounded before parsing; malformed text, localized digits, signs/zeros/exponents outside the Stage 1 grammar and unsupported magnitudes reject. There is no round/truncate fallback. Native NUMERIC values such as 1.000 can read as integer 1 because their value is exactly integral; strict textual component parsing still rejects noncanonical `1.000`.

Rational reconstruction uses the retained metered normalization engine and checks that the resulting pair equals the stored pair. The adapter derives **one additional scratch-marker bit** because the unchanged engine conservatively charges signedBits+1 before negative-magnitude conversion. Stored input/output bounds, numerator/denominator bounds and GCD/operation/byte/work quotas remain unchanged. This is scratch headroom only; `-(2^MaximumBits)` still rejects. Both signs at `(2^65536)-1` and adjacent overflow are covered. No arithmetic-core or RiskCalculator change was made.

This provider is not yet included in an execution certificate's end-to-end resource accounting. Native buffering happens before EF's post-read value guard; the current tests do not prove a hard wire/allocation ceiling. Before execution integration, account for provider parsing, buffering, materialization/GCD, evidence and transaction work in the complete admission/close proof, retaining prior profiles. No physical resource or production durability guarantee is claimed here.

## Read-only PostgreSQL evidence and safety

All new PostgreSQL cases use **only** `ConnectionStrings:PaperTradingTest` from the existing API .NET User Secrets provider. No environment/appsettings/default/migrator fallback. No credential changes or new credentials. Expected target is localhost:5432 / `tradecore_paper_test`, authenticated/effective/session identity `tradecore_paper_test_runner`.

`PaperTestConnection.OpenVerifiedAsync(..., readOnly:true)` adds the fixed session-start option `default_transaction_read_only=on` to an in-memory connection builder. The existing parser still rejects caller-supplied arbitrary startup options. Identity catalog SELECTs are read-only too. Existing privilege guards verify no superuser/CREATEDB/CREATEROLE/replication/BYPASSRLS, ownership/migration membership, schema-create, evidence-deletion or migration-object privileges. Existing roles/grants and defaults are not altered.

Each case then opens an explicit repeatable-read transaction and SELECT-verifies database, login, effective user, public schema and `transaction_read_only=on` before transport tests. Connections are unpooled and independently authenticated. Disposal rolls back read-only transactions. **Transaction control is BEGIN/ROLLBACK; all data/catalog statements are SELECT only.** No connection to tradecore, no migrator/superuser, temporary table, financial operation, DDL, migration, row write or permission change.

The complete EF loop uses parameterized derived SELECTs, with parameters produced by actual EF property type mappings and full EF unit/complex materialization on return. No physical probe table is created or required. Invalid external-data tests deliberately supply raw synthetic parameters to test the read boundary, retaining production converters/interceptors.

**30 real PostgreSQL cases passed**:

- Signed native binary/text round trips: 0/1 and 96/256/4096/16384/65536-bit vectors; parameter type verified as numeric.
- Full EF unit/coefficient/nullable/ratio pipeline at 0/1/96/4096/65536 bits, using distinct values per column and exact independent expected values.
- en-US/fa-IR and one 10^-112 book unit, one 10^-28 price/quantity unit, and exact nominal SQL scaling for verification only.
- Fractional/special reads reject; exactly integral trailing-zero values preserve value; required NULL and fractional EF fields reject with InvalidCastException.
- Noncanonical pairs reject during materialization; external zero/negative denominator and oversized numeric values reject on read.

These tests prove transport/mapping/materialization, **not committed table writes, ledger persistence, reconciliation or transaction-store correctness**.

## Final validation

| Executed check | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Full solution Release build | 0 warnings / 0 errors | 0 | — |
| Full unit suite | **499** | **0** | **0** |
| New provider unit cases, included above | **30** | **0** | **0** |
| Permitted integration selection | **54** | **0** | **5** |
| New real PostgreSQL cases, included above | **30** | **0** | **0** |

The remaining 24 integration passes are existing offline/SQLite/configuration/SQL-generation cases, not PostgreSQL financial persistence. Five existing installed-ledger privilege/trigger cases remain skipped for unapproved schema/grants. **Nine older PostgreSQL cases are excluded** because they do not use this Stage 3A read-only fixture or concern other database/schema verification. No assertions/skips/security gates were weakened. Existing 469 unit cases, including RiskCalculator regressions, Stage 1/2.1 and MessageBuilder tests, still pass.

Reproduce with existing assets:

```powershell
dotnet build TradeCore.sln -c Release --no-restore
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c Release --no-build --no-restore
dotnet test tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj -c Release --no-build --no-restore --filter 'FullyQualifiedName!~PostgresPaperLedgerSchemaTests&FullyQualifiedName!~PaperTestIdentityTests&FullyQualifiedName!~FinancialPrecisionBoundaryTests.PostgreSql&FullyQualifiedName!~FinancialPrecisionBoundaryTests.InstalledTestNumeric'
```

Final build log/TRX and baseline hashes: `C:/Users/Tarahan/AppData/Local/Temp/TradeCoreStage3A-8de5c8f1c4564e959b43f5ff57a22459` (`release-build-final.txt`, `unit-acceptance.trx`, `integration-acceptance.trx`, `before.csv`). Earlier focused development results are retained under `%TEMP%/TradeCoreStage3AProviderTests`; temporary native capability probe under `%TEMP%/TradeCoreStage3AProbe`. No passwords/connection strings are printed in those results. No commits/pushes.

## Files, remaining risks and stop

New implementation: `src/TradeCore.Infrastructure/Persistence/ExactNumerics/{ExactNumericPolicy,ExactFinancialMappings,ExactFinancialDbContext}.cs`. New tests: `tests/Shared/ExactProviderFixture.cs`, `tests/TradeCore.UnitTests/ExactNumericProviderTests.cs`, `tests/TradeCore.IntegrationTests/ExactNumericPostgresTests.cs`. Updated both test csproj files to share the fixture, and PaperTestConnection's opt-in read-only startup path. Updated this report, PROJECT_STATUS.md, ROADMAP.md and DECISIONS.md. Tracked and untracked work was inspected; existing Stage 2/2.1 work is preserved.

RiskCalculator SHA-256 remains `4209764C4FD3DE849E3D68AA6723150934D73D6A8B607F1415B00B261BF74531`. Phase 4, arithmetic-core source, existing EF model/snapshot/migrations and database/security configuration are unchanged. No global decimal-model replacement. A separate DecimalStringConverter.cs working-tree byte-normalization difference was observed; its normalized Git diff is empty and it was retained, not rewritten by this stage.

Remaining gates: independent provider review (especially cache/policy/materialization/resource boundaries); whole-operation capacity accounting; verified schema constraints for future integral components and canonical pairs; value-preserving migration/compatibility with the 46-column architecture; separately approved durable writes/rollback/concurrency; production reservation authority, ledger/store and execution acceptance. Existing database permission/schema blockers remain. Native support alone is not production persistence.

**Recommend an independent Stage 3A provider safety review next, followed only by separately approved Stage 3B work. Stop for manual approval. Phase 5 remains incomplete; Phase 2 browser verification stays DEFERRED. No Stage 3B/4/6, financial execution or paper/live trading.**
