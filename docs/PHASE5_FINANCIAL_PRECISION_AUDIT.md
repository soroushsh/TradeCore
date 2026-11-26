# Phase 5 financial precision persistence audit

This is a source/model audit with safe boundary tests, not approval to change PostgreSQL. No model precision, snapshot, migration or SQL artifact was changed. Roles, grants, databases and data remain untouched. RiskCalculator and MessageBuilder are unchanged. Phase 5 is incomplete and execution/Phase 6 remain disabled.

**Latest arithmetic review, 2026-11-26:** the [financial arithmetic safety proposal](#financial-arithmetic-safety-proposal-for-approval) supersedes the earlier D-for-all-active-columns recommendation below. Recommend exact BigInteger-backed application arithmetic, rational allocation/carry, and PostgreSQL numeric persistence with admission-time closure headroom. The revised 46-column compatibility matrix separates 19 D inputs/settings, 10 exact price/quantity fields, 13 wide money fields, 2 derived rational averages and 2 frozen legacy fields. It retains weighted-average economics and defines deterministic final settlement. No implementation or database changes are authorized or made; the guarantee is conditional on implementing and verifying this complete contract, not just widening columns.

## Numeric column inventory

Offline Npgsql EF metadata lists **46 decimal columns**: 45 `numeric(28,10)` and one `numeric(9,4)`. Nullable `Orders.Price` is included. Every decimal property has explicit precision/scale, and EF reports no pending model changes against the existing snapshot. The global convention in `TradeCoreDbContext.ConfigureConventions` supplies `(28,10)`; `RiskProfile.RiskPercent` overrides it with `(9,4)`.

All columns below are in the intended public schema. These are declared mappings, not an inspection of development database state; no connection to `tradecore` was opened. The dedicated test database's public numeric catalog is checked read-only, separately from this complete offline inventory. An empty catalog cannot prove installed schema behavior.

| Table | Columns | Declared type |
|---|---|---|
| Fills | Price, Quantity | numeric(28,10) |
| Orders | Price (nullable), Quantity | numeric(28,10) |
| PaperAccounts | Available, Balance, DeficitLiability, OrderReserved, PositionMargin, ReservedMargin | numeric(28,10) |
| PaperBalanceEntries | BalanceChange, MarginChange | numeric(28,10) |
| PaperFills | Fee, Price, Quantity, RealizedPnl | numeric(28,10) |
| PaperFundingAudits | Amount | numeric(28,10) |
| PaperJournalLines | Amount | numeric(28,10) |
| PaperOrders | FilledQuantity, Quantity, ReservedMargin | numeric(28,10) |
| PaperPositions | AverageEntryPrice, Leverage, Multiplier, PriceTick, Quantity, QuantityStep, RealizedPnl, ReservedMargin | numeric(28,10) |
| PaperProtections | Quantity, TriggerPrice | numeric(28,10) |
| Positions | EntryPrice, Quantity | numeric(28,10) |
| RiskProfiles | FixedRiskUsdt, Leverage, MaxDailyLoss, MaxExposure, MaxLeverage, MaxOpenRisk, MaxPositionNotional, MaxRiskPercent, MaxRiskUsdt, MinAvailableMargin | numeric(28,10) |
| RiskProfiles | RiskPercent | numeric(9,4) |
| RiskSnapshots | AppliedLeverage, AppliedRisk | numeric(28,10) |

Migration declaration counts agree: InitialFoundation has 9 numeric columns; RiskProfilesAndPolicies adds 10; PaperLedger adds 21; PaperDoubleEntryLedger adds 6. The other migration bodies add no numeric columns. The existing snapshot and both reviewed SQL migration scripts retain these same definitions; no script was regenerated or executed. Legacy non-paper declarations were previously applied to development; paper declarations remain unapplied.

SQL-only ledger routines also contain unconstrained `numeric` variables, aggregate return values and the `paper_admin_adjust(... p_amount numeric ...)` argument. They are not extra numeric table columns. The admin function explicitly rejects `scale(p_amount) > 10` and amounts above its historical magnitude bound; it stays ungranted/unexecuted and unchanged. Aggregate numeric values can exceed CLR bounds even when individual columns fit.

## Separate precision policies

| Boundary | Policy |
|---|---|
| Calculation | All financial results remain .NET decimal: signed 96-bit coefficient, scale 0–28. Check exact addition/multiplication and reject overflow, underflow and lost nonzero digits. No universal ten-place limit. Non-terminating division needs an explicit approved quantization/residual policy; it is not made exact by choosing a database scale. |
| Storage | Validate numerical equality under the **specific destination** numeric precision/scale before parameter construction/casts. `NumericStoragePolicy` supports unconstrained numeric and explicit PostgreSQL typmods, including negative scales and scale greater than precision. It never rounds. The current mapped limits remain binding until an approved migration; they are not a calculation or exchange policy. |
| Display | Format a copy using explicit instrument/asset/locale rules. Display rounding must never feed risk, persistence, signatures or idempotency hashes. Preserve exact transport strings and never show a nonzero small price as zero without an explicit representation. MessageBuilder's existing two-digit defaults/ten-digit formatting cap are presentation limitations, not storage rules; no Phase 4 change was made. |
| Exchange price tick | Use the trusted instrument's versioned TickSize/PriceTick, not decimal-place counting. Exact multiples only; adverse buy/entry/exit treatment is side-aware. Record original and effective values. Rounding that changes an entry requires risk, fee, margin and minimum-notional revalidation. |
| Quantity step | Independent trusted QuantityStep and minimum quantity/notional. Opening quantity rounds down, never up to use a minimum; validate the resulting risk budget. Entry minimums must not automatically prohibit reduce-only exits or valid partial fills. |

An exact value with redundant trailing zeroes can fit a destination even when its source lexical scale is longer. That removes no financial value; preserve original text separately if audit semantics require it. `PaperDecimal` is now explicitly a compatibility adapter for the old ledger, using an explicit legacy storage policy plus its existing business magnitude bound. It is not the general calculation policy. The old SQL admin scale check is stricter about lexical scale and must be reconciled in a future approved schema review.

The final proposal below selects unconstrained `numeric` plus exact CLR/business/instrument constraints for active financial values. Retained legacy/percentage fields are explicit exceptions, not global financial precision rules. No production maximum, instrument metadata or fee quantum was invented and no mapping was changed.

## Rounding and truncation boundary audit

| Location | Finding / action |
|---|---|
| EF global `(28,10)` / RiskPercent `(9,4)`, snapshot and migration table declarations | PostgreSQL can round excess input scale before a row check sees it. New `FinancialPrecisionGuard` validates Added/Modified decimal values against actual EF facets before synchronous/asynchronous SaveChanges reaches the provider. Nullable values, magnitude and every numeric field are covered. Unsupported writes fail without opening a connection. Provider mappings inconsistent with the declared typmod fail closed. |
| API DecimalStringConverter | `decimal.TryParse` and JSON GetDecimal were not evidence of lossless input: both could receive over-precise text. Exact lexical coefficient comparison now rejects changed numeric values, overflow and underflow, for strings and numeric tokens. Writes remain invariant decimal strings. Exponents are permitted for JSON numbers, not canonical strings. |
| Risk:System configuration parsing in RiskEndpoints | Ordinary TryParse could round limits before validation. It now uses exact canonical invariant parsing; grouping separators, surrounding whitespace and exponent strings are not accepted. Invalid/missing settings continue to fail closed; no limits/defaults changed. |
| RiskProfileInputValidator | Round-to-4/Round-to-10 comparisons are rejection checks tied to existing persisted profile limits, not value assignments. They remain unchanged. Future field-specific storage policy is needed before lifting those profile bounds. |
| RiskCalculator | Exact checked operations and adverse ticks are preserved. Floor-to-step sizing and the final budget check remain. Budget/step and margin divisions can be non-terminating; retain the corrected loss-budget safety and define an explicit future reservation quantum/residual policy before execution. No calculator code changed. |
| PaperMarketSimulator / PaperExactDecimal | Slippage multiplication/addition is checked for exactness; adverse tick alignment and downward quantity-step truncation are deliberate, tested business operations. They never imply permission to execute or persist. |
| PaperTransactionGuard | Checked addition now detects precision loss before reconciliation, including tiny fees/PNL. Explicit policy overload supports independently reviewed storage envelopes. Existing callers retain legacy storage checks; actual EF writes cannot bypass the mapped column policy by selecting a wider plan policy. The old single-posting contract still needs the complete journal redesign. |
| PositionActionValidator | Ten-place quantity and historical magnitude checks remain tied to draft persisted state; Round equality does not mutate quantities. This is a known compatibility boundary, not a new universal precision rule. Wider position quantities require a coherent future contract/schema review. |
| SQL functions/projections/reconciliation | Unconstrained numeric arithmetic/aggregates are assigned back to `(28,10)` columns; this can coerce scale unless prevalidated. Only the ungranted admin function currently guards raw amount scale. Future trading functions and all aggregates need exact destination/CLR checks before coercion. None are enabled, granted or changed here. |
| Npgsql parameter and numeric read boundary | Decimal parameters map to PostgreSQL numeric; a target typmod can still round. New checks precede ordinary tracked EF writes. For future unconstrained/raw/aggregate reads, validate exact server text before decimal conversion or use an equivalently verified provider conversion; do not assume the wider PostgreSQL domain fits CLR. Tests cover exact wire values and reject an over-scale server text result. |
| Bulk SQL / ExecuteUpdate / raw commands | These bypass SaveChanges checks. Existing bulk updates change messaging status/leases, not financial numeric columns. No paper financial raw writer exists. Future posting/raw/bulk/import paths must independently use the same exact policies before casts and must be tested; the EF guard alone is not a database security boundary. |
| MessageFormatter / MessageModels | N/P formatting intentionally rounds displayed copies and defaults to two fraction digits; explicitly supplied precision caps at ten. Unchanged. Instrument-aware financial presentation is a separate blocker, and formatted output must never be reparsed as an amount. |
| Decision/receipt/outbox JSON and frontend | Decimal JSON serialization preserves already-representable values; it cannot recover precision lost earlier. Generic JSON payload strings are not inspected by EF's numeric guard. The current frontend scan found no financial Number/parseFloat/toFixed conversion; future code must retain decimal strings rather than binary floating-point amounts. |

The documented numeric behavior is supported by [PostgreSQL numeric semantics](https://www.postgresql.org/docs/18/datatype-numeric.html), [.NET decimal parsing](https://learn.microsoft.com/en-us/dotnet/api/system.decimal.parse?view=net-10.0), and [Npgsql numeric mappings](https://www.npgsql.org/doc/types/basic.html). PostgreSQL rounds to declared scale; .NET parsing may round excess precision; provider mapping alone is not exactness validation.

## Actual validation and remaining gates

Offline tests cover all 46 mapped columns, snapshot parity, per-column synchronous/asynchronous rejection, nullable prices, `(9,4)` risk profiles, exact trailing-zero compatibility, minimum-scale/negative-scale typmods, extreme prices/quantities, 1e-21 fees/PNL, 1e-28 values, out-of-range/over-precise input, exact reconciliation and unchanged risk regressions. No-connection EF tests assert the intended precision exception before any provider call. They are not PostgreSQL persistence tests.

Real PostgreSQL tests use only the existing verified non-superuser paper runner and dedicated test database. New cases execute SELECT expressions to compare unconstrained/`numeric(38,28)` with legacy casts, read exact driver values and reject a server numeric outside decimal representation. Another read-only catalog check inventories installed public numeric columns without writing a schema. Zero installed columns means no installed persistence coverage. No DDL, grants, migration, table write, financial posting or development-database access occurs.

Final validation: `dotnet build TradeCore.sln --no-restore` passed with zero warnings/errors; `dotnet test TradeCore.sln --no-build --no-restore` passed **176 unit and 33 integration tests, 5 integration tests skipped**. Nine of the integration cases used actual PostgreSQL SELECTs (three existing identity/catalog/independent-session cases and six new precision/catalog cases); all others are offline/SQLite. The dedicated test database numeric inventory returned **0 columns**, confirmed by a detailed targeted run. The five installed-ledger permission/admin/trigger cases are skipped because approved schema and grants are absent. No table-write, financial commit/rollback or concurrent-write test passed or ran. RiskCalculator SHA-256 remains `4209764C4FD3DE849E3D68AA6723150934D73D6A8B607F1415B00B261BF74531`; completed MessageBuilder has no source changes.

Additional LONG/SHORT risk cases preserve tiny representable fee contributions in worst-case loss and reject costs below decimal representability. Their fixture amounts are chosen to keep **all** accepted intermediates, including notional-based entry fees, exact. Rejection of an unrepresentable fixture was retained as expected safe behavior; calculator logic was not changed to accept it.

No database-write authorization is available. Full acceptance is blocked on a reviewed storage/schema policy, safe runtime identity, controlled posting/administrator binding, complete transactional contracts/store, and approved real table-write/rollback/concurrency/reconciliation tests. Display policy and remaining legacy profile/position/admin bounds also need their own coherent integration review. Preserve the permission freeze and all existing security checks; do not mark Phase 5 complete.

## Final proposed storage architecture for manual approval

This is the **earlier storage-only proposal**. Its numeric carrier and semantic separation remain useful, but D on every active aggregate, its all-decimal CLR mapping plan, and its average-price recommendations are superseded by the later arithmetic section. The S01-S26 table remains an earlier acceptance backlog; the T-series below defines the additional/revised arithmetic acceptance. Do not implement the earlier matrix in isolation.

### Recommendation and exact representation contract

Use PostgreSQL **unconstrained `numeric` with explicit exact-value checks**, rather than a shared `numeric(p,s)` typmod, for the 44 active columns identified below. Keep decimal in .NET, with no conversion through float/double. The representation check is shared; price, quantity, fee, money and other business policies remain distinct. A common representation does not imply common ticks, amount quanta or permitted ranges.

Define the conceptual predicate **D(v)** as follows; this is a mathematical specification, not an installed PostgreSQL domain or function:

1. Require a finite numeric value; reject NaN and positive/negative Infinity explicitly before other operations.
2. For zero use coefficient 0 and scale 0. Otherwise remove only fractional trailing zeros that do not change the value. Let `s` be the smallest nonnegative fractional scale and `c = abs(v) * 10^s` the resulting integer coefficient.
3. Accept exactly when `0 <= s <= 28` and `c <= 79228162514264337593543950335` (`2^96 - 1`). Apply the field's sign/range/instrument rules separately. Null is permitted only for the existing nullable Orders.Price.

For a later PostgreSQL implementation, a pure predicate over unconstrained numeric can branch on special values, use `pg_catalog.min_scale(v)`, and compare the exact numeric coefficient. Use numeric/integer operations, never floating-point powers. Short-circuit invalid scale before expensive coefficient work. Use ordinary CHECKs and the predicate, not a custom PostgreSQL domain initially, to avoid introducing an unverified EF/Npgsql domain mapping. Function ownership, invocation ACLs, pinned schema and helper validation require their own reviewed migration/permission plan; nothing is provisioned now. `min_scale` and `trim_scale` distinguish numeric value from redundant zeros. [PostgreSQL numeric functions](https://www.postgresql.org/docs/18/functions-math.html)

D accepts every .NET decimal numeric value, including `1e-28`, and rejects values that would need rounding on a decimal read. Checking only `abs(v) <= decimal.MaxValue` and `scale <= 28` is insufficient: `7922816251426433759354395033.6` satisfies both but its normalized coefficient exceeds 96 bits. Conversely, `1.00000000000000000000000000000` is exactly 1 and is accepted. Original lexical formatting, if required as evidence, belongs in separate immutable source text; it is not a monetary scale policy.

No database cast may decide a financial rounding rule. Validate raw numeric/text before a constrained cast; do not validate an already-rounded result. Controlled posting functions must accept unconstrained numeric arguments and check every argument, product, delta, account projection and position result before assignment. A database CHECK is defense in depth; ordinary runtime roles still cannot write ledger history or projections directly. Preserve the current permission freeze.

### Storage strategies compared

PostgreSQL typmods coerce input to their declared scale; unconstrained numeric does not impose a scale. Those semantics motivate the selection, rather than any assumption that a bigger typmod is automatically safe. [PostgreSQL numeric types](https://www.postgresql.org/docs/18/datatype-numeric.html)

The bounds/examples below are derived from the declared types and the project's required decimal domain:

| Strategy | Coverage and limitation | Decision |
|---|---|---|
| Current numeric(28,10) | 18 integer places, 10 fractional; `3.5e-13` becomes zero on an unguarded assignment. | Retain only for frozen legacy postings; existing active mappings remain in force until approval. |
| Per-field numeric(38,18), for example | 20 integer places, 18 fractional; misses tiny fees such as `1e-21` and CLR's largest integers. A field-specific typmod can work only with authoritative narrower limits plus pre-cast checks. | No guessed price/quantity/money scales. |
| numeric(28,28) | Holds `1e-28`, cannot hold 1. | Reject as general storage. |
| numeric(38,28) | Ten integer places and 28 fractional; cannot hold `10000000000`. Also admits some coefficients too large for CLR decimal. | Useful existing SELECT test fixture, not a production envelope. |
| numeric(57,28) plus D | Can encode the value of every CLR decimal: 29 integer plus 28 fractional places. Still rounds incoming scale >28 before a table CHECK, and admits many non-CLR values without D. | Possible only with trusted pre-cast ingress; no advantage over unconstrained numeric here. |
| Unconstrained numeric plus D and semantic checks | No typmod coercion; retains the original numeric value until validation. Includes exactly the supported CLR values after D, with distinct business constraints. | Recommended active storage. |
| Unconstrained numeric without D | Can retain finite values beyond CLR's range/scale and special values; unsafe to materialize into decimal. | Reject for active decimal entity columns. Wider SQL reconciliation intermediates are checked before returning to CLR. |
| Fixed scaled bigint | Exact only for one chosen quantum and a 64-bit integer range; metadata/scale changes complicate history and small-value support. | Not a general replacement. |
| Coefficient plus scale columns | A checked 96-bit coefficient and scale could model decimal exactly, but doubles scalar columns and complicates joins, numeric arithmetic and EF tracking. A numeric coefficient typmod also requires guarded integer input. | Unnecessary redesign for this phase. |
| Text, money, float/double | Text needs numeric validation/conversion for every operation; money embeds a monetary scale; binary floating point loses decimal exactness. | Exact text is transport/evidence only; none is the financial storage type. |

### Separate policies by financial meaning

All active policies use numeric plus D, but none inherits display precision or another field's tick/step. Mandatory business limits and metadata remain explicitly configured; missing policy rejects new exposure. The old 18-integer-place business caps are not automatically raised to decimal.MaxValue by removing a typmod.

| Policy | Exact storage and semantic rules |
|---|---|
| PRICE | Positive quoted/executed/trigger prices; trusted versioned instrument tick alignment for executable prices. Do not impose two digits or reuse QuantityStep. An actual venue execution price follows the venue's authoritative precision rules; no venue rules are guessed. |
| COST_PRICE | Positive derived entry cost/average, not necessarily tick aligned. Retain exact fill notionals and quantities as cost-basis authority; never round an average to the trade tick to calculate PNL. Non-terminating averages are the gate described below. |
| QUANTITY | Nonnegative or strictly positive according to state; trusted quantity step, minimum quantity and minimum notional checked separately. Full entry, partial fill and reducing-exit minimum rules are distinct. Exact remaining quantities and OCO coverage under lock; no forced upward rounding. |
| MULTIPLIER | Strictly positive, versioned instrument metadata. Neither a price tick nor a quantity step; retain exactly and apply once. |
| FEE | Nonnegative charged amount in an explicitly identified asset; exact notional/rate calculation. Current simulated fees have no rebate semantics. Future signed rebates require a separate type/policy. Rate schedules are versioned, fractional rates are independently bounded, and no price tick is applied to fees. |
| BALANCE | Nonnegative owned asset projection equal to ledger-derived funds. Tiny deltas must survive both posting and projection arithmetic; deficit is a separate nonnegative liability, not silently created cash. Explicit business caps remain. |
| MARGIN | Nonnegative order/position reservation, with exact transfers/releases and account reconciliation. A division that cannot be represented needs the separate approved reservation/residual policy; it must not be rounded by storage. |
| REALIZED_PNL | Signed asset amount with immutable fill/journal attribution and no tick/quantity-step constraint. Define gross PNL versus separate fee legs once and charge fees once. Deficit accounting does not change the exact economic loss. |
| UNREALIZED_PNL | Signed derived valuation from a trusted, valid frame and exact cost basis. Not settled cash and not a journal credit. There is no audited column today; return exact decimal plus frame/valuation identity only if representable, otherwise valuation is unavailable and new exposure fails safely. Any later persisted valuation needs D and provenance. |
| FUNDING_SETTLEMENT | Strictly positive audited transfer/settlement amount in the declared asset, bounded by available funds/liability as appropriate. Initial balance uses the same exact journal, audit, receipt and projection boundary. No silent simulated funds. Any external asset settlement quantum is explicit/versioned, never inferred from two-digit display. Perpetual funding charges, if added later, are a different signed operation, not this existing administrative funding audit. |
| JOURNAL | Strictly positive debit/credit line amounts, exactly balanced per journal/asset with immutable history. Exact SQL totals are reconciled before projection/CLR conversion; no epsilon balancing. |
| LEVERAGE / LIMIT | Dimensionless leverage or explicitly denominated risk amounts/percentages. Respect configured ceilings and mode, independent of market tick/step. Preserve inactive legacy zero settings without allowing them to authorize execution. |

Calculation uses decimal's available coefficient and scale, not a fixed number of places. Storage preserves the result only when D and semantic rules pass. Display formats a copy in the instrument/asset/locale context and must show a nonzero tiny amount meaningfully, without feeding a rounded string back into risk or persistence. Tick and quantity-step adjustments are explicit business operations; keep original/effective values, apply adverse direction and revalidate cost, margin and risk. Phase 4 formatting is unchanged and remains a separate integration gate.

### Per-column precision matrix: all 46 audited columns

`N` means recommended SQL `numeric` **without typmod**, plus D and the stated policy. `L` is unchanged numeric(28,10), immutable legacy history with no new writer. `P4` is an additional RiskPercent value policy: exact normalized fractional scale <=4 and absolute value <=99999.9999, retaining the existing representation/input envelope, implemented over N instead of a rounding typmod. The active percentage rule remains stricter at (0,100]. No row is an implemented mapping change. Existing historical data is not rewritten to satisfy a newly proposed state rule.

| # | Table.Column | Current | Recommended | Policy / individual constraint |
|---|---|---|---|---|
| 1 | Fills.Price | (28,10) | N | PRICE; positive actual execution price, exact instrument provenance. |
| 2 | Fills.Quantity | (28,10) | N | QUANTITY; positive executed quantity under venue/instrument rules. |
| 3 | Orders.Price | (28,10), nullable | N, nullable | PRICE when supplied; preserve null for kinds without an explicit price. |
| 4 | Orders.Quantity | (28,10) | N | QUANTITY; positive requested total, entry/reducing semantics validated separately. |
| 5 | PaperAccounts.Available | (28,10) | N | BALANCE; nonnegative ledger projection after reservations. |
| 6 | PaperAccounts.Balance | (28,10) | N | BALANCE; reconcile exactly to available plus reserved components under the approved ledger model. |
| 7 | PaperAccounts.DeficitLiability | (28,10) | N | BALANCE liability; nonnegative, block exposure, audited settlement only. |
| 8 | PaperAccounts.OrderReserved | (28,10) | N | MARGIN; nonnegative, exact sum of live order reservations. |
| 9 | PaperAccounts.PositionMargin | (28,10) | N | MARGIN; nonnegative, exact sum of position margin. |
| 10 | PaperAccounts.ReservedMargin | (28,10) | N | MARGIN; equal order reserve plus position margin; no independent source of funds. |
| 11 | PaperBalanceEntries.BalanceChange | (28,10) | L | Preserve signed historical values; obsolete write path remains forbidden. |
| 12 | PaperBalanceEntries.MarginChange | (28,10) | L | Preserve signed historical values; do not reuse as a new ledger. |
| 13 | PaperFills.Fee | (28,10) | N | FEE; nonnegative exact charged amount, link to schedule and separate fee leg. |
| 14 | PaperFills.Price | (28,10) | N | PRICE; positive tick-valid deterministic fill, trusted frame identity. |
| 15 | PaperFills.Quantity | (28,10) | N | QUANTITY; positive fill, remaining-order/position bound and correct step. |
| 16 | PaperFills.RealizedPnl | (28,10) | N | REALIZED_PNL; signed, per-fill gross PNL with fees separate; opening fill has zero realized PNL. |
| 17 | PaperFundingAudits.Amount | (28,10) | N | FUNDING_SETTLEMENT; positive exact amount equal to audited journal and receipt. |
| 18 | PaperJournalLines.Amount | (28,10) | N | JOURNAL; positive, allowed operation template and exact debit/credit balance. |
| 19 | PaperOrders.FilledQuantity | (28,10) | N | QUANTITY; zero through Quantity, exact sum of fills, monotonically increased. |
| 20 | PaperOrders.Quantity | (28,10) | N | QUANTITY; positive owned order total, valid entry/reduce-only policy. |
| 21 | PaperOrders.ReservedMargin | (28,10) | N | MARGIN; nonnegative live order reservation, terminal release exactly once. |
| 22 | PaperPositions.AverageEntryPrice | (28,10) | N | COST_PRICE; positive for open positions, not forced to tick; non-terminating quotient remains a blocker. |
| 23 | PaperPositions.Leverage | (28,10) | N | LEVERAGE; positive authoritative snapshot within approved limits. |
| 24 | PaperPositions.Multiplier | (28,10) | N | MULTIPLIER; positive exact metadata snapshot. |
| 25 | PaperPositions.PriceTick | (28,10) | N | PRICE increment; strictly positive trusted tick, not display precision. |
| 26 | PaperPositions.Quantity | (28,10) | N | QUANTITY; nonnegative net ONE-WAY quantity; zero on full close. |
| 27 | PaperPositions.QuantityStep | (28,10) | N | QUANTITY increment; strictly positive trusted step, independent of tick. |
| 28 | PaperPositions.RealizedPnl | (28,10) | N | REALIZED_PNL; signed cumulative realized projection reconciled to fill/journal attribution. |
| 29 | PaperPositions.ReservedMargin | (28,10) | N | MARGIN; nonnegative, proportionate releases under reviewed allocation policy. |
| 30 | PaperProtections.Quantity | (28,10) | N | QUANTITY; active quantity positive and capped by remaining owned position; terminal zero only where state allows. |
| 31 | PaperProtections.TriggerPrice | (28,10) | N | PRICE; positive trusted-tick alignment, SL/TP side and reference direction validated. |
| 32 | Positions.EntryPrice | (28,10) | N | COST_PRICE; preserve cost semantics; do not impose executable-price tick on a weighted mean. |
| 33 | Positions.Quantity | (28,10) | N | QUANTITY; nonnegative magnitude with direction/status separate. |
| 34 | RiskProfiles.FixedRiskUsdt | (28,10) | N | LIMIT amount; positive in active fixed-USDT mode, preserve zero when inactive/incomplete. |
| 35 | RiskProfiles.Leverage | (28,10) | N | LEVERAGE; active value positive; legacy incomplete zero stays disabled. |
| 36 | RiskProfiles.MaxDailyLoss | (28,10) | N | LIMIT asset amount; active ceiling positive and explicitly configured. |
| 37 | RiskProfiles.MaxExposure | (28,10) | N | LIMIT notional; active ceiling positive, instrument notional calculation exact. |
| 38 | RiskProfiles.MaxLeverage | (28,10) | N | LEVERAGE ceiling; active value positive, actual leverage no higher. |
| 39 | RiskProfiles.MaxOpenRisk | (28,10) | N | LIMIT asset amount; active aggregate-risk ceiling positive. |
| 40 | RiskProfiles.MaxPositionNotional | (28,10) | N | LIMIT notional; active per-position ceiling positive. |
| 41 | RiskProfiles.MaxRiskPercent | (28,10) | N | LIMIT percent in (0,100] when active; do not narrow existing ten-place values to four places. |
| 42 | RiskProfiles.MaxRiskUsdt | (28,10) | N | LIMIT asset amount; active per-operation ceiling positive. |
| 43 | RiskProfiles.MinAvailableMargin | (28,10) | N | MARGIN floor; nonnegative, explicitly configured. |
| 44 | RiskProfiles.RiskPercent | (9,4) | N + P4 | Existing four-place percentage policy checked on the original numeric value; (0,100] when percent mode active, preserve inactive zero. |
| 45 | RiskSnapshots.AppliedLeverage | (28,10) | N | LEVERAGE; positive exact decision snapshot, never recompute old audit values. |
| 46 | RiskSnapshots.AppliedRisk | (28,10) | N | LIMIT; exact mode-specific amount/percent, require source mode/unit context before interpretation. |

Matrix totals: **44 numeric columns (43 N + 1 N/P4) + 2 frozen L = 46**. RiskPercent's four-place contract is retained as validation, while its physical type is widened to avoid database rounding before a check. Existing precision/sign/range/state checks stay effective until reviewed replacements are implemented. Historical zeros/invalid legacy states require explicit inactive handling, not fabricated defaults or data repair.

Unrealized PNL, stored entry notional/cost-basis allocation, paper limit prices, fee-rate/asset snapshots, funding-rate accruals and complete operation/fill journal links are not additional audited numeric columns today. The matrix does not pretend those contracts already exist. Any new field requires its own exact semantic policy, provenance and separately approved additive schema design; no columns are added now.

### .NET, EF Core and database implementation strategy

.NET decimal has a signed 96-bit coefficient and a scale up to 28; its useful fractional capacity depends on the coefficient, not just the scale. It cannot represent every 29-digit significand or every sum/product of valid decimals. PostgreSQL storage does not expand the CLR type. [.NET decimal representation](https://learn.microsoft.com/en-us/dotnet/api/system.decimal?view=net-10.0)

The implementation sequence after architecture approval is:

1. Keep `decimal`/`decimal?` entity properties and exact invariant API strings. Keep `DecimalPrecision.TryParseExact` at raw input boundaries. Reject unsupported external values as a localized validation error before persistence, without echoing input or secrets. Canonical request hashing must identify numerically equal trailing-zero forms identically while preserving original evidence separately.
2. Map each N column explicitly to `HasColumnType("numeric")`, removing inherited precision/scale facets for those properties; do not merely set a column type while leaving `(28,10)` metadata. Remove RiskPercent's `(9,4)` facet as well, replacing it with the P4 value policy, not removing the input restriction. Keep explicit L mappings. Replace the global financial precision convention with an audited policy registry/annotations so a new financial column cannot acquire an accidental provider default. This is planned, not edited now.
3. Extend the current `FinancialPrecisionGuard` to check the semantic registry as well as exact storage fit; it already fails if the Npgsql store type disagrees with facets. `NumericStoragePolicy(null,null)` alone only describes numeric storage, not permission to bypass sign, business limits or metadata checks. Keep synchronous/asynchronous guards and ownership checks.
4. Add database D checks and operation-specific constraints to unconstrained columns/arguments. Keep helper predicates pure, schema-qualified and controlled by the intended NOLOGIN owner; no SECURITY DEFINER is needed for a representation predicate. Existing operation functions must validate raw values and complete derived state before any narrowing, and preserve financial atomicity. Review future helper execution/ownership permissions separately; the current ACLs do not change.
5. Ordinary EF materialization into decimal is allowed only after constraints are installed and verified for the table. Until that proof, use an explicit exact-text read boundary. Raw SQL, imports, COPY/bulk updates, manual input and aggregate queries must not bypass D. Read unconstrained/aggregate numeric as exact server text and verify before decimal conversion; never assume `GetDecimal` proves exactness for arbitrary server numeric. Decimal parameters use numeric without typmod. Test the installed Npgsql version, including high magnitude and redundant scale, before relying on typed reads. [Npgsql mappings](https://www.npgsql.org/doc/types/basic.html)
6. Keep exact add/multiply verification in future financial services and exact result checks before writes. Integer coefficients may verify representation, not become a replacement financial calculation type. Add exact division validation before authoritative margin/cost-basis persistence: verify the mathematical numerator/denominator relation with integer coefficients, not a multiply-back comparison that could itself round. A SQL numeric division result is not proof of exactness either.
7. Remove obsolete ten-place compatibility checks from active plan/position/profile/admin paths only in the same reviewed change as their new schema/policy boundary. Keep P4 risk-percent behavior. No phased release may accept values that the installed database still rounds, and a legacy raw admin `scale>10` check must not survive unnoticed. Preserve RiskCalculator and Phase 4; any future calculator change would require separate evidence and review.

EF precision metadata controls mapping; EF does not independently validate precision before sending a value. That is why both application checks and the database contract are required. [EF Core precision and scale](https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties#precision-and-scale)

### Exceeding representation: required behavior and design conflict

Unsupported input is rejected before an order/funding request can mutate financial state. Unsupported instrument metadata or a fee/slippage schedule makes that deterministic instrument configuration ineligible for new exposure; no substitution, clamp or guessed quantum. Unexpected invalid stored data is an integrity fault: withhold new-exposure authorization, retain evidence, report a safe diagnostic and require investigation. A failed operation rolls back all related writes and cannot produce a success receipt or notification. Reconciliation reports the exact mismatch; it never rounds totals into agreement.

Two arithmetic cases prevent claiming a complete execution architecture from this storage decision:

- `1000 + 1e-28` is exact in PostgreSQL numeric but not in decimal. Both inputs individually satisfy D. A projection D check would reject the sum; dropping the delta or widening storage without a safe CLR representation would violate this contract. Likewise two valid large entries can overflow a cumulative balance/PNL, and historical aggregates can exceed D even when a net balance fits. Reconcile sums in SQL's exact domain, then validate only values actually crossing a CLR/projection boundary.
- A weighted entry mean `(1*1 + 2*2)/3 = 5/3`, partial cost allocation, or margin `3.5e-13 / 3` may be non-terminating. A finite decimal or numeric result is an approximation. Keep exact underlying fill costs and quantities; do not make a tick-rounded/rounded average the economic cost basis. A future authoritative allocation/settlement policy must name its quantum, direction, policy version and treatment of residuals. If quantization is ever approved, preserve any exactly representable value unchanged, retain the exact derivation/evidence and account for residuals explicitly; do not silently change existing ledger values.

**Compatibility gate:** previously approved policy allows all valid risk-reducing/protective closes, even in deficit. Merely rejecting a close because its projection cannot fit D would not fulfill that promise. A storage change alone cannot guarantee exact CLR-only accounting for arbitrary tiny increments, balances and future frames. Production execution therefore remains blocked until review approves and tests either (a) an explicit settlement/allocation quantum with audited residual handling and an admission proof sufficient for every permitted reducing exit, or (b) a broader accounting representation/application contract. Neither solution, a quantum, a weaker exit policy, nor modifications to RiskCalculator are authorized here. Missing liquidity/funds must still not prevent valid exits once that contract is solved. This gate must not be hidden by calling a rounded value exact or by treating a failed close as Phase 5 acceptance.

This selects the storage carrier and per-column domains; the calculation/settlement and guaranteed-exit compatibility decision remains explicitly open. No claim is made that all decimal-valued instruments form a closed executable accounting system.

### Existing data and future migration impact

All stored finite values of the current `(28,10)` and `(9,4)` types are representable by D. Widening N columns to numeric preserves their numeric values and nullability; it does not recover digits that older database writes may already have rounded. Original source/audit evidence is needed to investigate any suspected historical loss; never reconstruct guessed digits or rewrite history. New business/state constraints still need data review because representation compatibility does not prove those constraints.

No migration is generated, regenerated or executed in this review. A future implementation must:

1. Recheck the actual installed migration history and the 46 model/store mappings using an identity-verified, authorized connection. The dedicated test database is empty; no inference is made about development rows or installed development types. Keep existing applied migrations immutable and preserve the three unexecuted paper migrations until a separate reviewed decision about their sequence.
2. Generate a new forward migration and SQL from EF tooling with reviewed N mappings, D/P4 checks, corrected active validation and required posting contracts. There are **44 proposed widening changes** (43 from `(28,10)` and RiskPercent from `(9,4)`), with zero changes to the two L types. Do not conceal a type change as an additive-only object operation: `ALTER COLUMN TYPE` is value-preserving widening but changes existing schema. If strictly additive DDL is required, a versioned companion schema and audited cutover is a separate design, not permission to copy/update immutable history.
3. Establish D helper/checks and the operation boundary in the same controlled release; do not leave unconstrained active tables temporarily unguarded or have new code accept values before the deployed storage supports them. Review dependencies, default expressions, functions, prepared parameters, indexes, seals and constraint order. Existing immutable triggers/ownership/idempotency/FKs must remain effective. No trigger disabling, table replacement or data deletion is an acceptable shortcut.
4. Update EF configurations, model snapshot and generated SQL together; offline model parity is necessary but does not validate raw SQL triggers/checks. Revise the dedicated bootstrap review to include the new terminal precision stage; do not mark an older installed schema ready for execution.
5. Treat type/check deployment as a maintenance operation: PostgreSQL may take strong table locks and dependency/rewrite costs must be measured, not assumed metadata-only. Existing sealed journals must remain value-identical, with before/after row counts, IDs, exact text/value checks, ledger reconciliation and valid constraints. [PostgreSQL table alteration](https://www.postgresql.org/docs/18/ddl-alter.html)
6. Test only in the dedicated `tradecore_paper_test` after explicit permission and exact migrator/runner verification, preserving committed evidence. Current roles, grants, missing owner/setup, superuser runtime finding and permission freeze remain blockers. No development-database access or change is authorized by this plan.

Rollback: an uncommitted failed migration must roll back atomically; after commit and acceptance of new-scale values, narrowing to `(28,10)` would be lossy. There is no automatic Down/narrowing, truncate, reset or financial-history rewrite. Stop on incompatibility and produce a separately reviewed forward repair. Rolling application code back to a legacy scale-10 writer is also unsafe; keep execution disabled during an incompatible rollback. No new production data caps or automatic credentials/privileges are part of this proposal.

### Exact acceptance tests and evidence requirements

This is an executable-specification backlog, not a claim that proposed mappings, D database checks or posting services exist. **E** means an existing safe test covers the named limited boundary today. **P** means proposed acceptance remains unimplemented/unexecuted; in particular all table commit/rollback tests require later approval. Compare numeric equality and exact coefficient/scale, not display strings or epsilon tolerance. Normalize only redundant zeros. All instrument/rate values are explicit synthetic, versioned deterministic fixtures, not real exchange metadata or production defaults. Each future PostgreSQL case verifies database/login/effective role/schema first and uses independent verified connections to inspect committed state.

| ID | Exact vector / operation | Required result | Evidence status |
|---|---|---|---|
| S01 | Inventory all current mappings | 46: 45 (28,10), 1 (9,4); no pending model changes. | E: NumericMappingInventoryHasExplicitFacetsForEveryDecimalColumn. |
| S02 | After proposed implementation, inventory mappings and installed checks | Exactly 44 unconstrained numeric (43 N and 1 N/P4), 2 L; required nullability and D/P4/semantic checks, no inherited typmod on N. | P: model plus real PostgreSQL catalog and invalid-write probes. |
| S03 | Price `0.002`, `0.00001`, `0.00000035`, `3.5e-13`, `1e-28` with matching synthetic ticks | Preserve value through input, parameter, committed row and a fresh-connection decimal/text read. | E: parsing/pure instrument and selected SELECT cases; P: complete table matrix. |
| S04 | Quantity `1e-6`, `1e-18`, `1e-28`; non-power step `3e-6` and quantity `9e-6` | Exact accepted representation/step; quantity `8e-6` fails that step without rounding. | E: policy/instrument cases cover subsets; P: committed fill/remaining-position checks. |
| S05 | Multiplier `1e-12`, price `3.5e-7`, quantity `1e6` | Notional exactly `3.5e-13`; multiplier applied once, own domain preserved. | P: exact product and committed metadata/fill snapshot test. |
| S06 | Price `3.5e-7` * quantity `1e-6` * fee rate `1e-8` | Fee exactly `3.5e-21`, never zero; debit/credit fee legs and cumulative fee match. | E: tiny-fee plan/risk tests use other exact vectors; P: this full posting/round-trip vector. |
| S07 | Fee/PNL `1e-28`, `-1.2e-27`, `1e-21`, `2e-21` | Signed PNL preserved; negative charged fee rejected; journal amount positive and balanced. | E: parser/policy/plan/SELECT subsets; P: semantic database/commit cases. |
| S08 | Fund `1e-20`, then credit `1e-21`, then debit `1e-28` | Balance exactly `1.09999999e-20`, ledger totals/projected value identical after each commit. | P: principal-bound funding and financial posting, fresh connection evidence. |
| S09 | LONG entry `3.5e-7`, exit `3.6e-7`, quantity `1e-6`, multiplier 1, entry/exit rates `1e-8`; fixture slippage 0 | Gross realized `1e-14`; fees `3.5e-21` and `3.6e-21`; full round-trip balance delta `9.9999929e-15`. Mirror SHORT entry `3.6e-7`, exit `3.5e-7`; debit the entry fee only at entry. | P: fees separate, loss/profit signed, per-fill reconciliation and commit. |
| S10 | Notional `3.5e-13`, leverage 10, reserve then cancel/close | Margin exactly `3.5e-14`, released once with no residue or duplicated balance update. | P: margin transfer, partial fill/release and receipt replay on PostgreSQL. |
| S11 | Same position/valid mark as S09, before close | Unrealized gross `1e-14`; no cash journal; frame identity/staleness respected. | P: exact trusted valuation API/optional future persistence. |
| S12 | `M=79228162514264337593543950335`, `-M`, zero; `M+1`, `-M-1`, `7922816251426433759354395033.6` | D accepts first three, rejects last three before CLR rounding or write. Business sign/caps may separately reject representable M. | E: parser tests include M/M+1; P: entire predicate/DB/provider boundary set. |
| S13 | `1e-29`, `1+1e-29`, `0.99999999999999999999999999999`, NaN, both Infinities | Reject unsupported/nonfinite values, never replace with zero/one or clamp. | E: exact parser rejects selected vectors and server text `1e-40`; P: all DB checks/posting ingress. |
| S14 | `1.00000000000000000000000000000` vs `1` | Equal numeric value accepted by D; canonical operation hash equal, source evidence retained; P4 accepts 1 without changing its value. | E: exact parsing/storage trailing-zero cases; P: database D/admin/hash parity. |
| S15 | `1000 + 1e-28`, `M+1`, product `1e-28 * 0.1` | Detect exact sum overflow or sub-decimal product; no rounded financial posting. No success receipt on failure. | E: first exact-add/underflow guards; P: transactional tests and approved guaranteed-exit resolution. |
| S16 | Margin `3.5e-13/3`; weighted mean `5/3` | Detect non-termination before authoritative storage; no rounded mean used for realized/unrealized PNL. Verify approved residual/settlement contract once chosen. | P: calculation policy and exact division tests; unresolved approval gate. |
| S17 | RiskPercent `0.1234`, `0.12345`; MaxRiskPercent `0.1234567891` | P4 accepts first, rejects second before cast; N ceiling retains third, within range and active policy. | E: P4 mapping/precision tests cover rejection; P: exact API/DB regression pair. |
| S18 | Nullable order Price=null vs supplied positive tiny Price | Null preserved only where allowed; supplied exact value not converted to null/zero; market/limit semantics checked. | E: nullable over-precision rejection on legacy mapping; P: N mapping committed state. |
| S19 | Multiple exact lines whose SQL aggregate exceeds D but net balance fits | Exact debit/credit comparison and historical reconciliation without CLR overflow from intermediate totals; actual projected/returned values validated separately. | P: committed history/aggregate query tests. |
| S20 | 100 independent concurrent credits of `1e-21` from balance 0 | Committed balance `1e-19`, 100 unique postings; independent connections, no lost deltas. Duplicate each receipt retry. | P: account locks, posting functions, idempotency and permission approval required. |
| S21 | Fail after fill, fee, reservation, journal, projection, receipt or outbox step | No partial persisted operation; inspect from fresh connection, no cleanup/deletion of evidence. | P: real PostgreSQL failure-injection suite. |
| S22 | Over-precision raw numeric sent to each N/P4 entry point; unauthorized direct writer | Reject at raw boundary before typmod; deny direct runtime financial writes; do not rely on application guard alone. | P: real role/constraint tests, never execute provisioning as setup automatically. |
| S23 | Existing exact history captured in before/after migration verification inventory | Numeric value, IDs, ownership, seals, counts, receipts and reconciliation unchanged; no auto Down narrowing. | P: separately approved migration/maintenance tests only. |
| S24 | LONG/SHORT adverse tick tests, original $100/$252 defect, tiny exact and unrepresentable costs | Correct budget and quantity step, adverse entry/stop direction, fees counted once, unsafe arithmetic rejected; unchanged calculator source. | E: RiskCalculator/SmallAssetPrecisionTests; current full suite passes. |
| S25 | Display tiny price/fee and locale change | Exact stored/transported value unchanged; nonzero value not misleadingly zero, format never used as an order input or idempotency amount. | P: future instrument-aware presentation integration; no Phase 4 changes authorized here. |
| S26 | Audited account has available `1e-20` and deficit `3e-21` from valid immutable prior operations; authenticated Admin settles `1e-21` | Available becomes `9e-21`, deficit `2e-21`; exactly balanced settlement journal, audit, actor, receipt and projection; replay changes nothing. User cannot settle and new exposure remains blocked until deficit is zero. | P: principal-bound administrative interface and real PostgreSQL commits; no direct projection seeding. |

Re-run S03/S07/S12/S14 over the installed provider's binary numeric reads as well as exact-text reads, including PostgreSQL values carrying excessive redundant zero scale. Property-based/random coefficient tests must cover both signs and all scales 0..28, using coefficient/rational comparisons to detect rounding. These are acceptance specifications; no new test implementation or precision mapping was added during this architecture-only review.

### Review outcome and approval gates

Approve or revise the carrier/predicate, the 44-active/2-frozen column split and RiskPercent value-validation policy first. Separately resolve exact cost-basis/division, aggregate capacity and the guaranteed-close conflict; then review implementation, generated migration SQL, privileges and the real PostgreSQL test plan before any state change. Current helper/schema/runtime/store/admin prerequisites are still absent or unverified. There is no execution-ready release or database-write approval in this document.

Review validation on 2026-11-26: backend build passed with zero warnings/errors; safe full test run passed **176 unit + 33 integration**, with **5 explicitly skipped** installed-ledger tests. Nine integration cases used actual read-only PostgreSQL checks through the verified test runner. Detailed targeted catalog checks confirmed **0 paper relations, 0 public numeric columns and no public EF history**. Financial table round-trip, commit/rollback, D enforcement and concurrent-write acceptance tests did not run; the proposed checks/schema are not installed. The detailed offline inventory again printed all 46 current mappings; a document consistency check verified 46 matrix rows and the 44/2 split. No implementation, EF mapping/snapshot, migration, SQL script, permission, database data, RiskCalculator or Phase 4 code was changed in this review.

## Financial arithmetic safety proposal for approval

### Decision and scope of the close guarantee

Recommend a **hybrid with exact application arithmetic**: BigInteger-backed finite decimals for quantities/prices, integer monetary units for cash posting, normalized rational numbers for proportional cost allocation, and PostgreSQL numeric for persistence/independent verification. PostgreSQL is not an approximate-division oracle, and CLR decimal is not the authoritative aggregate/settlement type. Keep the corrected RiskCalculator unchanged as a mandatory entry gate. A lossless adapter may reject new exposure when that gate cannot represent the required inputs; the reducing-exit path must never downcast its authoritative arithmetic into that gate or apply entry funds/deficit limits.

The invariant is: **for every admitted position, an owned, state-valid, reduce-only close using a valid frame from its admitted instrument domain has an exact computable/persistable settlement; financial representation alone cannot reject it, including when cash is insufficient or the result exceeds decimal.MaxValue.** Validity is determined by ownership, state, side, remaining quantity/step and trusted data, not by whether the resulting loss happens to fit decimal. Market availability, database availability and authorization remain necessary; this is not a promise of execution without a valid price or unlimited physical storage.

This proposal changes the earlier literal CLR-decimal-only settlement policy and its D-for-every-column storage guard. It preserves decimal **semantics** (base ten, exact coefficients, explicit allocation) rather than casting to binary floating point. Adopting that change requires explicit approval. It is not implemented by this review, and Phase 5 cannot claim the invariant today.

### Three approaches compared

| Approach | Strength | Failure or necessary proof | Assessment |
|---|---|---|---|
| Arbitrary-precision application arithmetic | Exact finite sums/products and exact rational allocation avoid CLR overflow and non-terminating-average approximations. | Memory is finite; rational denominators can grow on repeated reduce/add cycles. Plain arbitrary-precision decimal division still cannot represent 1/3 exactly. Requires resource admission and a finite persistence envelope. | Necessary arithmetic capability, insufficient without a settlement/persistence contract. |
| Strictly bounded System.Decimal | Existing library/provider/preview compatibility; small scalar operations are fast. | Must prove every intermediate and future close, not just inputs, fits its 96-bit coefficient. Needs a common money quantum, magnitude headroom, bounded frames/fees and rational/residual treatment. Current accepted precision requirements do not have this proof. | Do not recommend as the sole settlement representation. |
| Hybrid PostgreSQL numeric and application arithmetic | Exact application units/ratios, atomic database posting, SQL reconciliation and independent arithmetic parity. | PostgreSQL numeric is finite and numeric division can be approximate. No default GetDecimal conversion, typmod coercion or second independent rounding policy. | Recommended with one versioned arithmetic contract and reserved close capacity. |

For bounded decimal alone, if all money uses quantum `10^-s`, **integer unit magnitudes**, including every intermediate, must be <=M. For s=28 that limits common-quantum magnitude to `M*10^-28`, approximately 7.92, not M USDT. Merely accepting a 1000 balance and a 1e-28 delta already violates closure. Four independently accepted scale-28 factors can produce 1e-112, outside decimal altogether. Bounds on price or account balance alone do not fix repeating margin/cost quotients. A narrower decimal-only product could work only after rejecting many currently requested domains and proving future close headroom; this review imposes no such new account caps or permissive defaults.

### CLR choices, EF/provider boundary and JSON

1. **Built-in BigInteger plus explicit value types (preferred dependency plan):** a finite decimal is `(coefficient, scale)` with value `coefficient * 10^-scale`; an exact ratio is `(numerator, positive denominator)` normalized by GCD, zero represented as 0/1. Distinct price, quantity, rate and money types prevent multiplying the wrong units or using display precision. BigInteger supplies exact integers, not a ready-made financial decimal or rational contract. Implementing the wrappers is safety-critical work requiring property tests and an independent oracle; none is written now. [System.Numerics.BigInteger](https://learn.microsoft.com/en-us/dotnet/api/system.numerics.biginteger?view=net-10.0)
2. **PeterO.Numbers EDecimal/ERational (alternative to evaluate, not installed):** offers extended decimal/rational operations but also NaN/Infinity and configurable arithmetic contexts. EDecimal cannot make a non-terminating quotient a finite exact decimal. ERational does not automatically reduce fractions to lowest terms. A strict wrapper would still reject special values, normalize ratios, prohibit implicit rounding and enforce the same policy/capacity certificate. Dependency/version/license/maintenance and performance review would be required before selection. [Author's decimal documentation](https://peteroupc.github.io/Numbers/docs/PeterO.Numbers.EDecimal.html), [rational documentation](https://peteroupc.github.io/Numbers/docs/PeterO.Numbers.ERational.html)
3. Decimal-only money wrappers or another fixed-width decimal format do not solve unbounded aggregates/1/3; installing one is not a resolution. No package, SDK upgrade or library installation is proposed automatically.

Npgsql supports numeric with decimal and BigInteger, but BigInteger is an **integral** representation, not an arbitrary fractional converter. For the future financial store, prefer explicit parameterized operation calls and exact-text read projections on the shared EF connection/transaction. Integral components may use a verified BigInteger mapping; nominal asset values may be constructed from validated canonical text cast to unconstrained numeric, or from exact integer units multiplied by the exact quantum. Decode a legacy decimal through its coefficient/scale bits before rescaling in BigInteger; multiplying it by 10^112 in CLR decimal would itself overflow. Never bind a string and assume HasColumnType alone makes it a numeric parameter. Do not persist unit counts into an existing nominal-amount column without explicit scaling. Do not use numeric division merely to rescale. [Npgsql mappings](https://www.npgsql.org/doc/types/basic.html)

EF migration/model configuration and the production read/write strategy must agree. Future EF financial entities need tested custom exact type mappings, or versioned integral-component persistence/read models used by the explicit SQL store; a ValueConverter through decimal is forbidden. A converter to string plus an unverified numeric store type is not an implementation. Ratios need separate numeric integer numerator/denominator columns and cannot be squeezed into one numeric column. Until those mappings are verified, no EF tracked decimal materialization of wide money is safe. Value comparers and canonical equality/hash behavior must match exact numeric equality. Existing identity/risk EF paths can retain decimal where the D contract genuinely applies. [EF Core converters](https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions)

JSON uses invariant exact strings for finite decimals and unit counts. Ratios use an explicit object such as `{"numerator":"1","denominator":"3"}` with a policy/unit version. A display approximation has a separate field and explicit rounding label; it never replaces the ratio. Normalize redundant zeros/fractions before idempotency hashing, while preserving original source evidence separately. Never serialize through a JSON number/double or the current decimal converter for a wide amount. Request-size/resource limits are versioned ingress limits; stored authorized close state is processed using its reserved budget. Exact receipt/outbox serialization is inside the transaction; delivery and Phase 4 formatting must not downcast or become a prerequisite for closing. Phase 4 remains unchanged.

### Versioned arithmetic profile and exact monetary units

For the initial Phase 5 linear-USDT grammar, retain D as the **external atom/configuration** compatibility envelope: normalized scale <=28 and coefficient <=M; positive instrument quantities/ticks/multipliers, fee/slippage fractions in [0,1), explicit trusted metadata and frame-age limits. D is not the aggregate/result envelope. No valid external exchange metadata is invented; Phase 5 uses only server-controlled deterministic frames.

After adverse slippage and exact tick adjustment the effective price is a multiple of a scale-28-or-less tick. Price * quantity * multiplier has scale at most 84, and a proportional fee adds a fourth factor, at most 112. Addition does not add scales. Therefore propose internal book quantum **delta = 10^-112** for this grammar. This is a derived accounting resolution, not a price tick, quantity step, external USDT settlement convention or arbitrary new storage cap. Every raw accepted-grammar notional, proportional fee, initial funding and full-position PNL is an exact integer number of these units. It is not rounded to 112 places; exact divisibility is required. All cash balances/journals use BigInteger unit counts and preserve tiny raw amounts such as 1e-112.

The chosen book scale, operation grammar, frame/rate bounds and arithmetic limits must be explicit, versioned and verified before entry; no missing-policy default is supplied. If a future grammar adds factors or finer input scales, compute and approve a new profile before accepting that risk. Existing positions retain their closure-capable profile. Never coarsen their quantum, reduce their capacity budget or apply a stricter new cast retroactively. Non-terminating allocations remain exact ratios with a recorded entitlement below one book unit; they are not silently discarded as dust.

For metadata-eligible reducing quantities, use exact base quantity units at scale 28 or exact multiples of the pinned QuantityStep. Remaining quantity need not satisfy D: `1000 - 1e-28` is valid exact quantity state. A full-close request can select the stored remainder by position ID. No decimal cast, minimum-entry notional or minimum-entry quantity can prevent a valid reducing exit.

### Weighted-average allocation and deterministic residuals

Keep weighted-average economics; no FIFO accounting change or freeze-on-first-reduction is selected. At each accepted risk-increasing fill record an exact close anchor:

- `Q > 0`: currently open quantity in exact base quantity units.
- `A = Na/Da`: remaining entry notional/cost basis in book units, ratio in lowest terms.
- `Pa = Np/Dp`: exact lifetime realized gross PNL already accrued in book units.
- `C = 0`, `X = 0`: cumulative quantity closed and exit notional since this anchor.
- Pinned side sigma = +1 LONG, -1 SHORT, instrument/multiplier/profile and posted cumulative gross PNL U.

For subsequent reductions, update cumulative C and X exactly, with `0 <= C <= Q`. Compute:

`P(C) = Pa + sigma * (X - A*C/Q)`

`remaining_cost(C) = A*(Q-C)/Q`

`U(C) = floor(P(C))`, `r(C) = P(C) - U(C)`, `0 <= r(C) < 1`.

Post only the difference `U(C_new) - U(C_old)` as gross PNL cash units. Preserve r as an exact, account-owned fractional entitlement with immutable operation/fill links and an equal counterparty liability in the rational subsidiary ledger. Integer cash journals balance exactly; the rational entitlement records balance exactly as ratios and reconcile to economic PNL. It is a disclosed, non-spendable claim, not invented funds or an unrecorded rounding loss. Floor is conservative for the user cash balance, including negative PNL; for -1/3 unit it is -1 with entitlement 2/3, not truncation toward zero. This allocation policy requires approval; no database cast applies it implicitly.

If new exposure is accepted after partial closes, compute `A_new = remaining_cost + exact_new_fill_notional`, `Q_new = remaining_quantity + new_fill_quantity`, and `Pa_new = current exact P`. Reset C/X at the new anchor, but **do not reset cumulative U, r, lifetime fees or audit history**. Check the prospective capacity certificate before committing the new fill. This supports repeated add/reduce cycles without changing economics or allowing unlimited denominator growth into an existing close path.

At full flat, total allocated entry cost equals total opening notionals, so `P_final = sigma*(sum exit notionals - sum entry notionals)`. Both sums are exact book-unit integers. Hence final r=0, all withheld fractional entitlement settles in the final delta, and no closed position retains a stranded economic residual. This remains true across anchor rebases. Net realized result subtracts actual entry/exit fees once; gross allocation never charges them again.

Other residual rules:

- **Fees:** proportional charges are exact raw book units, aggregated by addition, charged once per actual fill. Attribution of an already charged fee across close reports uses cumulative allocation, never a second charge. Any exact reporting remainder is retained and final allocation equals the original charge. Unknown minimum/compound/rebate fee modes are ineligible until separately specified and bounded.
- **Reservation:** compute theoretical notional/leverage as a ratio. Reserve `ceil(theoretical/delta)` book units at entry, recording the excess as collateral, not a fee. Release cumulatively `floor(R*C/Q)` from the anchored integer reserve R; final close releases R exactly. A margin transfer cannot create cash. Rebase remaining reserve explicitly when new exposure is accepted.
- **Multiple targets:** allocate integer totals with deterministic cumulative prefixes: `a_i=floor(T*W_i/W)-floor(T*W_(i-1)/W)`. Use committed execution sequence plus stable IDs to order equal-priority events, not client list order. Sum a_i=T at the final prefix. OCO and remaining quantity are validated under the same lock; no target owns a second copy of the stop coverage.
- **Funding/deficit settlement:** exact integer book units only, authenticated administrative identity and explicit audit, no allocation haircut. Derived settle-all amounts use the stored wide liability, not a decimal cast. Funds and liability remain separate; closes may create/increase the liability and new exposure stays blocked while it is positive.
- **Unrealized PNL:** retain the exact per-position ratio and frame identity; no cash journal. Account reports may return exact components and a clearly labelled conservative bound if a single portfolio ratio exceeds reporting resources. Do not approximate a value and call it exact. An expensive portfolio/common-denominator report is not a prerequisite for reducing one owned position. New exposure still requires a safe, conservative entry-risk snapshot or is rejected.

### Admission-time proof and reserved close headroom

Arbitrary precision still needs a proof that admitted state can be processed and persisted. The following is an inductive design argument, not a proof that current code implements it.

1. **Fixed domain before risk:** admitted frame atom price F<=M, tick t<=M, slippage s<1 gives positive effective price p<=(F*(1+s)+t)<=3M after tick rounding. Server frame eligibility must also guarantee the side's tick-adjusted price is positive; never invent a replacement frame. Each instrument/multiplier version remains pinned. Quantity Q and multiplier k at new-risk admission are <=M in value, and Q includes pending quantity that could increase that ONE-WAY symbol. Closing never applies the D coefficient restriction to remainders.
2. **Finite raw work:** quantity base-unit count Qb<=M*10^28<2^190. A position's cumulative future exit notional in book units is bounded by `3*M^3*10^112<2^665`. This holds for any subdivision into partial closes because closed quantities sum to at most Q. Aggregate exit fees remain bounded by the same notional when rates <1. This is a bound on reducing the admitted inventory, not a maximum number of retries.
3. **Rational anchor admission:** require each of `|Na|, Da, |Np|, Dp < 2^K` at a risk-increasing commit, with denominators positive and normalized. Give cumulative fee/reporting states their own equivalent bounded anchors; exact integer historical fee counters at admission must also fit K, with their remaining-close additions reserved. K is a mandatory configured/tested resource budget, not a guessed default. Evaluate prospective anchors exactly before any fill/state change commits. If they exceed the budget, block only that additional exposure; the old anchor and its close capacity remain intact.
4. **Reduction bound independent of fill count:** with X<2^665 and C,Q<2^190, use common denominator `Dp*Da*Q` and numerator `Np*Da*Q + sigma*(X*Dp*Da*Q - Na*C*Dp)`. All intermediate magnitudes fit a conservative bit budget **H=2K+857**. Remaining cost and residual components fit this bound too. Crucially, recompute from the fixed anchor and cumulative C/X; do not repeatedly divide the already rounded/allocated remainder. Normalize for storage without relying on cancellation for this upper bound.
5. **Rebase rule:** risk-increasing fills may enlarge denominators; they must restore the anchor budget K before acceptance. Reductions use their original H even when their current ratios exceed K. Tightening configuration cannot invalidate existing certificates. This stops unbounded rational growth without blocking any valid remaining reduction.
6. **Persistence/resource reservation:** H bounds the canonical financial result components above; generic ratio cross-products/comparisons may temporarily double their bit length. Reserve at least **W=2H+2** working bits for that verified operation grammar, not merely H, and re-derive the bound for the implementation's actual expression graph. Verify at admission that persistent H-bit values, W-bit SQL/application work, quantity/price components, money units, residuals and the bounded close operation fit PostgreSQL numeric physical limits, serialization sizes and tested memory/CPU budget, with headroom. Evaluate exact integer upper bounds, not floating-point logs. PostgreSQL supports much more than CLR decimal but is not infinite. Rational components are integral unconstrained numeric, checked for integrality before any coercion; they are not decimal expansions of the ratio. No future close may apply a lower generic request/result precision limit.
7. **Account headroom:** before funding/additional exposure, validate configured balance/funding admission cap B<=M, configured symbol-slot limit J<=int.MaxValue (including pending exposure), and their complete obligations. A conservative remaining net-cash/deficit envelope is B + J*(6*M^3 + delta), plus existing explicitly tracked obligations. Reservation releases only move existing funds. Once profitable exits exceed the admission cap or losses create deficit, reject further exposure/funding that violates admission, but accept the remaining reductions. These are one-sided admission guards, not hard output caps or invented configured values. Historical cumulative PNL/fee fields have their own exact integer capacity certificate; do not assume their magnitude is bounded by today's cash.
8. **Counters and state operations:** current long versions/journal sequences can independently reject at MaxValue. They cannot remain an unexamined close dependency. A future implementation needs wide integer versions/sequences or a proven epoch mechanism preserving uniqueness/order, reserving enough increments for all remaining quantity-step reductions and their fixed journal templates. Non-reducing management operations cannot consume reserved close capacity. Do not gate a close on recomputing all historical journal totals into a bounded counter/decimal DTO.

For each fixed-anchor reduction, the same H envelope remains valid, so induction over any valid reduction sequence establishes representable exact results. Full settlement then follows from conservation and r_final=0. On a rebase the new-risk admission proof is repeated. The guarantee covers the pre-admitted deterministic domain; accepting arbitrary unbounded new frames, coefficients, schedules or an infinite history without resource conditions would make a finite-store guarantee false. Those conditions are checked **before accepting risk**, not introduced as a surprise numeric rejection at close time.

### Operation-by-operation transaction invariants

All rows below are future design; the store and schema implementing them do not yet exist. Orders/fills, inventory/cost anchors, both ledger components, balances, margins, deficits, idempotency receipt, frame consumption and outbox must commit or roll back together.

| Operation | Required exact behavior |
|---|---|
| Order execution | Fresh trusted frame/specification/schedule, unchanged entry RiskCalculator gate plus exact actual-cost/capacity checks before new exposure; no float or hidden slippage charge. |
| Partial opening fill | Increment exact filled quantity/notional/fee; new-risk revalidation and prospective rebase/capacity check. If blocked, no fill commits and remaining entry order is blocked pending explicit action. |
| Fee aggregation | Sum book-unit integers; immutable unique per-fill fee posting; allocation reports cannot re-charge. |
| Margin reserve/release | Explicit ceiling at initial reserve, exact integer bucket transfers, cumulative release, final residue released once. |
| Realized PNL | Exact weighted cost pool, cumulative ratio/posted-unit/residual identity, signed settlement deltas, no rounded average authority. |
| Unrealized PNL | Exact per-position ratio, trusted mark identity; no cash credit and no requirement to downcast global valuations to close. |
| Funding/settlement | Administrative principal-bound audit, available/liability and integer postings atomic; no automatic simulated funding. |
| Residual allocation | Persist old/new exact ratios, policy version and operation links; subsidiary asset/liability equality, no dust write-off. |
| Journal balancing | Sum integer book units with exact equality per asset; rational subsidiary records balance by exact cross-products; no epsilon. |
| Position closing / SL / TP | Same owned reduce-only path for both sides, quantity never increases, all represented remaining quantity can close; release margin, charge exact fee and book PNL/deficit despite insufficient cash. |

Idempotency is account/user/operation scoped with a canonical exact request hash and unique receipt/posting/fill keys. Under account-first ordered row locks and the approved serializable/retry strategy, recompute a reduction from the latest committed anchor/C/X. Independent connections do not settle the same quantity twice. A replay returns the existing exact receipt without advancing U, residuals, margin, fees or versions; a different request using the same key is a conflict. A fresh over-close is a state/ownership rejection, not an arithmetic failure. Deadlock/serialization retries reuse identity and never bypass validation.

### Revised compatibility of all 46 columns

This is the controlling arithmetic compatibility matrix; it refines the earlier storage-only matrix without editing any mapping. Codes: **D** retains CLR decimal only for appropriate original atoms/settings; **E28** is an exact BigInteger-backed finite price/quantity at scale <=28 with pinned domain bounds; **B** is wide integer book-unit money exposed/persisted with explicit asset quantum; **R** is derived ratio with companion cost/quantity authority, never an approximate settlement input; **L** is frozen original decimal/numeric(28,10) history. All non-L carriers remain proposed unconstrained numeric or explicit integral components, not silently rounded typmods.

| ID | Audited column | Arithmetic role / compatibility consequence |
|---|---|---|
| C01 | Fills.Price | E28; exact actual effective execution price can exceed D's coefficient. |
| C02 | Fills.Quantity | E28; actual quantity and remainders are not downcast. |
| C03 | Orders.Price | D input, nullable; retain exact supplied limit and tick validation. |
| C04 | Orders.Quantity | E28; reducing order may select an exact remainder outside D. |
| C05 | PaperAccounts.Available | B; remove CLR ceiling from cash projection. |
| C06 | PaperAccounts.Balance | B; exact integer sum of owned cash/reservation buckets. |
| C07 | PaperAccounts.DeficitLiability | B; potentially greater than M; no close rejection or cash invention. |
| C08 | PaperAccounts.OrderReserved | B; exact reservation bucket. |
| C09 | PaperAccounts.PositionMargin | B; exact position reserve bucket. |
| C10 | PaperAccounts.ReservedMargin | B; exact bucket total, no independent funds. |
| C11 | PaperBalanceEntries.BalanceChange | L; preserve original type/value, forbid new writes. |
| C12 | PaperBalanceEntries.MarginChange | L; never repurpose as a new ledger or downcast wide postings here. |
| C13 | PaperFills.Fee | B; raw exact proportional charge and fill attribution. |
| C14 | PaperFills.Price | E28; price rounding is an explicit trusted tick operation only. |
| C15 | PaperFills.Quantity | E28; exact filled quantity. |
| C16 | PaperFills.RealizedPnl | B settled gross delta; companion exact economic ratio/residual and operation links required. |
| C17 | PaperFundingAudits.Amount | B; exact funded/settled amount with immutable administrative audit. |
| C18 | PaperJournalLines.Amount | B; positive integer cash units in declared asset, balanced exactly. |
| C19 | PaperOrders.FilledQuantity | E28; exact accumulated fill units. |
| C20 | PaperOrders.Quantity | E28; supports exact reducing remainder. |
| C21 | PaperOrders.ReservedMargin | B; integer reserve/release. |
| C22 | PaperPositions.AverageEntryPrice | R; exact finite projection only when possible, otherwise ratio/cost-basis companion; not a rounded required scalar. |
| C23 | PaperPositions.Leverage | D pinned input; margin division performed as an exact ratio. |
| C24 | PaperPositions.Multiplier | D pinned atom; apply once with exact products. |
| C25 | PaperPositions.PriceTick | D positive metadata; independent of monetary quantum. |
| C26 | PaperPositions.Quantity | E28; exact net ONE-WAY remainder, including values outside D. |
| C27 | PaperPositions.QuantityStep | D positive metadata; integer step count validation. |
| C28 | PaperPositions.RealizedPnl | B cumulative posted gross; exact lifetime P/r is separately owned and reconciled. |
| C29 | PaperPositions.ReservedMargin | B; cumulative release anchor and final remainder. |
| C30 | PaperProtections.Quantity | E28; exact OCO coverage and reductions. |
| C31 | PaperProtections.TriggerPrice | D positive supplied trigger; trusted tick/side validation. |
| C32 | Positions.EntryPrice | R for weighted cost semantics; no fabricated finite average or required decimal cast. |
| C33 | Positions.Quantity | E28; preserve exact quantity semantics. |
| C34 | RiskProfiles.FixedRiskUsdt | D settings remain; unsupported entry snapshot rejects new risk only. |
| C35 | RiskProfiles.Leverage | D settings remain; no default added. |
| C36 | RiskProfiles.MaxDailyLoss | D configured threshold; wide actual loss compares exactly, never overflows to allow risk. |
| C37 | RiskProfiles.MaxExposure | D configured ceiling; wide actual exposure not downcast. |
| C38 | RiskProfiles.MaxLeverage | D configured ceiling. |
| C39 | RiskProfiles.MaxOpenRisk | D threshold; aggregate comparisons use exact values. |
| C40 | RiskProfiles.MaxPositionNotional | D configured ceiling, exact actual notional comparison. |
| C41 | RiskProfiles.MaxRiskPercent | D percent ceiling; preserve existing semantic bounds. |
| C42 | RiskProfiles.MaxRiskUsdt | D configured risk amount, no permissive maximum guessed. |
| C43 | RiskProfiles.MinAvailableMargin | D floor; compare to B without decimal casts. |
| C44 | RiskProfiles.RiskPercent | D/P4 input policy, unchanged four-place percentage behavior. |
| C45 | RiskSnapshots.AppliedLeverage | D; unchanged calculator decision snapshot. |
| C46 | RiskSnapshots.AppliedRisk | D; preserve mode/unit context and original decision. |

Counts: **19 D + 10 E28 + 13 B + 2 R + 2 L = 46**. B does not mean changing the stored denomination of old numeric columns to integer unit counts in place. Use an explicitly approved nominal numeric mapping with exact conversion, or new named/versioned unit-component columns/tables with an audited translation. The two R columns cannot encode a non-terminating ratio in one numeric value: future nullable exact projections plus mandatory companion authority, or a versioned replacement read model, need schema approval. Existing values/history remain untouched.

Additional required state includes anchors, normalized ratio components, exact entitlements/counterparty records, policy/capacity certificates, fee attribution and wide counter strategy. These are not hidden among the 46 audited columns and do not already exist. Keeping the 44 numeric carrier recommendation while retaining decimal entity fields/D checks everywhere would be unsafe. Existing position-action quantity bounds, transaction plans, admin scale guards and runtime DTOs all need coherent future exact adapters/types; no weakening or isolated bypass of their ownership/reduce-only rules is allowed.

### Failure handling, performance and approval implications

Reject unsupported external precision, grammar, missing bounds/profile or prospective K/headroom **before new risk commits**. The unchanged RiskCalculator may conservatively reject an entry even when the future settlement type could represent it; do not weaken it to increase acceptance. Existing admitted reductions use the pinned broad types/certificate and are never rejected because a balance, fee, average or remaining quantity cannot fit System.Decimal. Funds shortfall produces a liability. Unknown/corrupt state, invalid frames, authorization failures and real infrastructure failures require explicit diagnostics/rollback; do not relabel an unproved admitted close as "unsupported precision" and silently strand it.

A GCD-normalized rational implementation needs benchmarks at the admitted K/H limits and independent correctness tests. K/headroom and maximum operation batch sizes have no production default in this proposal. Cancellation/retry policies preserve exact receipt identity. Never permit a client to select K or increase its trusted data domain. Reserve/account for reduction working space before admitting growth; do not hold locks during network calls. Exact app and SQL calculations must agree on floor for negative numerators (BigInteger division truncates toward zero), integrality, sign and scaling. Default numeric division followed by a cast/floor is not an exact quotient implementation; use integer quotient/remainder with explicit signed-floor correction.

The mathematical closure argument resolves the representation choice **as a proposed contract**; the software guarantee remains unverified until implemented, profiled and tested on PostgreSQL. No migrations or permissions are approved here. A future migration review must extend the previous plan for the 19/10/13/2/2 domains, R companions, residual ledger and counters, preserve immutable history and value/unit identity, verify exact imports, and prohibit automatic narrowing rollback. Current empty test schema, missing owner/grants, secure runtime identity, authenticated admin integration and production store remain blockers.

### Exact arithmetic acceptance criteria

T-tests below are additional/revised executable specifications, **not implemented production tests**. The unchanged safe suite and independent design-oracle checks are reported separately. No mocked transaction result can substitute for committed PostgreSQL evidence. U below denotes `10^112` book units per USDT; M is `2^96-1`. All test metadata is explicit synthetic server-side configuration.

| ID | Required vector or scenario | Exact acceptance |
|---|---|---|
| T01 | M, -M, zero, M+1 and `M + 1e-28` | Exact wide arithmetic/serialization/persistence; D rejects M+1 as an external D atom, never a valid derived cash close. No decimal/double intermediary. |
| T02 | Smallest nonzero CLR atom `1e-28`; four scale-28 factors | Exact raw fee `1e-112` = 1 book unit. An external `1e-29` atom is rejected before entry under this profile; valid close-derived fees are not. |
| T03 | Price `3.5e-7`, quantity `1e-6`, rate `1e-8`, multiplier 1 | Fee `3.5e-21`, exact price/quantity independence and notional `3.5e-13`; current RiskCalculator remains an additional entry gate. |
| T04 | Quantity 1000 minus `1e-28` | Exact E28 remainder; close-all and valid stepped reductions succeed although decimal cannot hold that remainder. |
| T05 | Entries 1@1 USDT + 2@2 USDT, three one-unit LONG closes @2 | Average is exact ratio 5/3. Gross cumulative PNL is U/3, 2U/3, U book units. Posted cumulative floor values plus entitlements equal these ratios; residuals 1/3, 2/3, 0 book unit. Total gross exactly 1 USDT. |
| T06 | Same entry basis, three SHORT closes @1 | Cumulative gross 2U/3, 4U/3, 2U; final gross exactly 2 USDT and residual zero. Correct opposite closing direction. |
| T07 | Same LONG basis, three closes @1 | Cumulative gross -2U/3, -4U/3, -2U; signed floor correct, no truncation-to-zero bias, final exact loss 2 USDT. |
| T08 | T05 first close, then add 1@4, then three closes @3 | Rebase basis 22U/3, Q=3, Pa=U/3. Cumulative gross after new closes 8U/9, 13U/9, 2U. No reset of prior U/r; total exit 11 minus entry 9 = 2 USDT. |
| T09 | Repeated reduce/add cycles generating different denominator factors | Prospective anchors exceeding K reject only new exposure atomically; immediately close all previously admitted remainder using the old H certificate. No entry fill/frame consumption/fee survives rejection. |
| T10 | Fee list: 1500 charges of `1e-21` | Exact aggregate `1.5e-18`; immutable per-fill charges, duplicates do not increase it. Entry fee attribution reports never re-charge cash. |
| T11 | Reserve 5 book units over Q=3, reduce 1+1+1 | Release deltas 1,2,2; total 5, final reserved zero, independent of retries. Ceil theoretical 1/3 unit reserves 1 and records excess collateral, not a fee. |
| T12 | Totals 1,5,U+1 allocated over weights 1+1+1, 1+2, 2+1, 3 | Each final sum equals total exactly; deterministic prefixes, no minimum-one-unit-per-fill bias or stranded fee/margin residue. |
| T13 | Multiple positions with different repeating average denominators | Close each independently; exact signed settlement, per-position final r=0 and integer account/journal totals. A portfolio reporting limit cannot block reductions. |
| T14 | Huge loss/exit fee beyond available funds and beyond M | Valid owned LONG and SHORT close/SL/TP commits with exact wide DeficitLiability, quantity decreases to zero, all collateral released; no new funding created, further exposure blocked. |
| T15 | Concurrent manual close, SL and multiple TP hits from independent verified connections | Total committed reduction <= admitted quantity, no reversal/double fee/residue settlement. Winner/retry uses committed versions; over-close is rejected by state, duplicate key replays once. |
| T16 | Same settlement key replayed after commit, timeout and serialization retry | Identical exact receipt, one fill/posting sequence, one residual transition, one fee and release. Same key/different hash conflicts; no retry-dependent allocation. |
| T17 | Every important write failure: fill, fee, anchor, cash/rational journal, projection, deficit, receipt/outbox | Fresh PostgreSQL connection observes complete rollback; exact state identical before retry. Committed evidence is retained, never deleted for cleanup. |
| T18 | Cash journals plus rational entitlements | Per-asset cash debits=credits in integer units; exact subsidiary asset=counterparty liability; `economic PNL = posted cash gross + residual*delta`; final close residual zero. Detect corruption without repair. |
| T19 | Exact funded/settled amounts below 1e-10 and wide liability settle-all | Authenticated Admin audit/receipt/journals reconcile, user denied, duplicate settlement no-op; no CLR cast or silent funding. |
| T20 | max admitted K/H components, price/quantity bounds and counter near old long.MaxValue | All legal reductions fit the reserved proof envelope and persistence/JSON limits; growth/management cannot consume reserved capacity. Future wide counter strategy must prevent old MaxValue close failure. |
| T21 | Invalid/missing quantum/profile/frame bounds, nonfinite values, zero denominator, overlarge input, tightened configuration | Fail new-risk admission/preflight safely; previously admitted close uses its unchanged valid profile/certificate. Invalid market data is rejected without invented prices. |
| T22 | App exact type vs PostgreSQL quotient/remainder/serialization on positive/negative boundary numerators | Exact parity, including -1/3 floor=-1; no typmod rounding, GetDecimal or approximate division. Property tests cover all atom scales 0..28 and bound-edge ratios. |
| T23 | Exact unrealized per-position ratios, unsupported global reporting aggregation, locale/notification paths | No fictitious cash journal or rounded value labelled exact; receipt/outbox accepts exact strings. Real reducing close succeeds independently of report/display/Phase 4 decimal formatting. |
| T24 | All C01-C46 roles, original $100/$252 risk regressions, both-side tick/step edge cases | Original RiskCalculator and Phase 4 hashes/source unchanged; 19 D + 10 E28 + 13 B + 2 R + 2 L accounted for. Frozen L rows/type/history untouched; no financial new writer reaches them. |

Required proof-oriented tests include fraction normalization/canonical hashing, conservation across arbitrary fill partitions, induction across rebases, symbolic H bounds, full-close integrality and zero residual, margin conservation, and differential testing against an independent rational oracle. Performance/working-space tests at configured limits and real PostgreSQL concurrent/rollback/privilege tests are mandatory before claiming the invariant. None of those new production paths exists yet.

### Validation actually performed and approval stop

The unchanged backend build passed with **0 warnings/errors**; full safe tests passed **176 unit + 33 integration**, with **5 installed-ledger tests skipped** for absent approved schema/grants. Nine integration cases are actual verified read-only PostgreSQL checks, not financial writes. No proposed mappings, wider values, residual ledger, settlement idempotency or concurrent financial execution were tested against PostgreSQL.

A separate, in-memory Python standard-library Fraction design oracle evaluated **50 exact checks** for extreme values, tiny fees, the quantity/notional bounds, signed cumulative allocations, margin prefixes, full-close residual cancellation and a weighted rebase. It confirmed quantity-unit bound 190 bits and actual exit-notional-unit bound 662 bits (the proof conservatively uses 665). These are mathematical design checks, not backend implementation tests or PostgreSQL evidence; no repository implementation/package was added.

Manual approval is required for the exact settlement types replacing CLR-only aggregates, the derived/versioned 112-scale book profile, rational entitlement/cumulative-floor policy, admission/resource/counter capacity certificates and revised 46-column compatibility. Then review complete contract/schema/provider implementation and migration/permission artifacts separately. Preserve the permission freeze. No RiskCalculator/Phase 4 change, database operation beyond existing read-only tests, migration, provisioning, GRANT/REVOKE or trading execution occurred. Phase 5 remains incomplete; stop here and do not start Phase 6.
