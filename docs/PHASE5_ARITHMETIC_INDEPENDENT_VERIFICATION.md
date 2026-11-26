# Phase 5 independent arithmetic architecture verification

Date: 2026-11-26. Scope: review of the financial precision audit, status, decisions, roadmap, current code/model and installed provider. This is a recommendation for manual review, not implementation or database authorization.

## Verdict

**APPROVE WITH CONDITIONS — the arithmetic approach, not an implemented settlement guarantee.**

Exact integers plus rational allocation are suitable. The 112-scale raw-money bound and fixed-anchor conservation identities are justified for the specified grammar. The focused continuation in section 9 now specifies a concrete provider path, capacity certificate and residual posting contract. Their implementation, configured resource envelope and PostgreSQL acceptance evidence do not exist yet; the entire production close guarantee therefore remains unverified. None may be deferred until a position needs to close.

Two PostgreSQL/provider counterexamples were reproduced read-only. Current application financial properties are still CLR decimals; no exact settlement store, wrapper mapping, residual ledger or admission certificate is implemented. The unchanged passing suite does not certify the proposal. Phase 5 remains incomplete; execution remains disabled.

Three designs are proposed for manual approval, detailed in section 9:

1. **Concrete provider path:** versioned integral-component authority with native BigInteger/NUMERIC mappings; exact JSON strings; no fractional numeric converter or decimal settlement materialization.
2. **Capacity certificate:** bounded per-position and account obligations, complete expression/serialization/work limits, protected counters and row quotas. This includes valid-frame eligibility and audited wide deficit funding without a blanket CLR funding cap.
3. **Residual posting contract:** equal opposite rational postings with immutable reversals, a joint economic settlement seal and one atomic cash/claim/position/receipt/outbox transaction. Existing explicit administrative deficit-settlement policy is preserved.

The permission freeze, missing schema/privileges, unsafe existing API superuser setting, unimplemented authenticated administrative integration and unimplemented store remain separate blockers. This review changes none of them.

## 1. Book quantum: independent derivation and its limit

Let D = {c * 10^-s : integer c, |c| <= M = 2^96-1, 0 <= s <= 28}, after normalization. For the approved linear-USDT grammar, trusted raw frames, ticks, quantities, multipliers and proportional rates are D atoms; adverse effective prices are exact tick multiples with scale at most 28, although their coefficient can exceed M.

Write the effective price, quantity, multiplier and fee fraction with scales a,b,c,d <= 28. Then notional has denominator dividing 10^(a+b+c), and a proportional fee has denominator dividing 10^(a+b+c+d). Consequently every raw notional and proportional fee is an integer multiple of delta = 10^-112. Sums, differences and full-flat gross PNL preserve that property. Tick alignment occurs **before** this money calculation; the scale-56 pre-tick slippage product does not become a fifth money factor.

The bound is tight for the stated atom grammar: four atoms 10^-28 multiply to 10^-112; a coarser power-of-ten quantum cannot represent it. This proves a sufficient raw-money lattice, not that every such hypothetical entry passes the unchanged RiskCalculator, nor that every future financial formula belongs to that grammar. Entry admission can remain stricter. Compound fees, conversions, time-prorated funding or further multiplicative factors require a new derivation/profile before exposure is accepted.

**Counterexamples to treating delta as a universal precision cap:** allocating one book unit equally gives delta/2 = 5 * 10^-113, a terminating value finer than delta; allocating it in thirds is non-terminating. Both require rational carry. A denominator has a finite base-ten expansion exactly when its reduced prime factors are only 2 and 5; even then its required scale can exceed 112. The residual representation must cover all fractions, not only repeating ones.

This is an internal USDT book resolution, not exchange settlement precision, display precision, TickSize or QuantityStep. No literal maximum account balance, K or production resource limit is approved here.

## 2. Weighted cost, signed settlement and conservation proof

Use the proposal's fixed anchor: positive quantity Q in common quantity units, exact remaining entry cost A = Na/Da in book units, lifetime gross Pa = Np/Dp, cumulative reduced quantity C and cumulative exit notional X. Side sigma is +1 LONG or -1 SHORT. Ratios are normalized with positive denominators.

For 0 <= C <= Q:

```text
P = Pa + sigma * (X - A*C/Q)
remaining_cost = A*(Q-C)/Q
U = floor(P)
r = P-U,                 0 <= r < 1
```

Every reduction allocates exactly A*delta_C/Q. Allocations telescope to A at C=Q. Let O be lifetime opening notional and E lifetime exit notional. The invariant is:

```text
P = sigma * (E - O + remaining_cost)
```

It holds initially. A reduction adds its exit notional to E and subtracts exactly its allocated cost from remaining_cost. A new fill adds the same exact notional to both O and remaining_cost; rebasing Pa=P preserves the identity. Induction therefore covers any finite add/reduce history admitted by the capacity policy. At flat, remaining_cost=0, so P=sigma*(E-O), an integer book amount and r=0. The multiplier is included exactly once in both opening and exit notionals; average price is never an allocation input.

For each committed operation:

```text
delta_P = delta_U + delta_r
sum(delta_U) = U_final-U_initial
sum(delta_r) = r_final-r_initial
```

Post delta_U in the cash journal with an equal opposite simulation-counterparty posting; a loss/fee shortfall credits DeficitLiability. Post delta_r in the exact subsidiary ledger with an equal opposite counterparty claim/liability transition. Cash and subsidiary journals each balance, and together conserve economic PNL. Subtract each actual integer-unit fee once; net economic PNL = U - lifetime_fees + r. Reservation/release transfers collateral and is not an additional PNL or fee.

**Essential implementation condition:** delta_r can be negative while the position remains open. The independent oracle encountered 776 such transitions. Append-only history must allow an immutable reversing/reducing posting; merely appending each positive residual balance creates money. At rebasing do not reset U/r or replace prior history. At full close the final transition removes the claim; its cash effect is already included in delta_U, never an additional residual payment. Positive PNL credits Available even when a deficit exists; only an explicit audited administrative operation settles that deficit. Claims remain non-spendable before settlement.

Under one anchor, every residual denominator divides T = Dp*Da*Q; the reduced denominator of delta_r also divides T. A naive subtraction can temporarily require cross-products, but normalized per-position transitions need not accumulate a new denominator at every close. This argument does not bound a common-denominator sum across unrelated positions or accounts.

For negative P, integer truncation is wrong: P=-1/3 requires U=-1 and r=2/3. With n/d, d>0, use truncating quotient q and remainder m; floor=q-1 when n<0 and m!=0, otherwise q. Do not use rounded division followed by floor.

Integer margin release and target allocation use cumulative prefixes. For R>=0, release=floor(R*C/Q); successive differences sum to R at Q. For positive weights totaling W, differences of floor(total*prefix/W) telescope to total. Fix order by committed sequence/stable IDs. Rebase the remaining reserve explicitly; never reset previously released collateral. Theoretical margin is rational; an explicit ceiling creates additional collateral, not an expense. These proofs do not establish that a particular application's journal templates implement them.

## 3. Capacity proof: what holds and what remains unproved

From F<=M, t<=M and 0<=slippage<1, a positive tick-adjusted price is <=3M. Admitted total quantity and multiplier <=M give quantity units Qb<=M*10^28<2^190. All remaining exit notional is <=3*M^3*10^112<2^665 book units, regardless of subdivision; its exact maximum bound has 662 bits. Total proportional exit fees are below that notional. This requires a fixed multiplier and bounded trusted frame/rate domain, including pending growth under the same symbol lock.

Given |Na|,Da,|Np|,Dp<2^K, C,Q<2^190 and X<2^665, the common-denominator expression is:

```text
T = Dp*Da*Q
N = Np*Da*Q + sigma*(X*Dp*Da*Q - Na*C*Dp)
```

T<2^(2K+190). The largest numerator term is below 2^(2K+855); each other term is below 2^(2K+190). Thus |N|<2^(2K+857), so **H=2K+857 is a sufficient conservative bound for this expression and its normalized P/residual state**. Remaining cost also fits. Recomputing from the fixed anchor avoids denominator growth with fill count. Pairwise arithmetic/comparison on H-bit components needs up to approximately 2H+1 bits, so W=2H+2 is sufficient for those pairwise operations.

This is **not** a proof that W bounds arbitrary chained expressions, all SQL plans, all journal reconciliation, admin adjustments, historical fee counters, account projections, receipt/outbox fields or global aggregates. The account envelope B+J*(6*M^3+delta) is conservative for remaining close PNL/fees under the stated B/J assumptions; the phrase “plus existing obligations” still needs a complete, bounded inventory. An average-price projection may involve further scale/multiplier conversion and cannot be mandatory close work without its own proof.

The complete induction needs these outstanding facts, all checked before growth:

- Explicit K, B, J, instrument/fee grammar and future-frame bounds; prospective normalized anchors, cumulative fees and account obligations fit their certificate. No guessed defaults. All pending orders share the same inventory/symbol-slot budget.
- Measured resource limits for the actual expression graph, parameter buffers, canonical JSON, receipts/outbox, rational journal transitions and bounded protection/order updates. GCD and parsing must have bounded inputs. A logical bit proof is not a CPU/memory/disk availability guarantee.
- Persistent and intermediate values fit the **selected** provider/database paths. For example, `(2^H-1) < 10^131068` is a sufficient dense-integer binary-read bound for this Npgsql version; SQL working integer values have separate PostgreSQL limits. These theoretical limits are not proposed operating settings.
- A concrete wide-counter/epoch design and enough reserved increments for all admitted reductions and their postings. Existing long.MaxValue rejection demonstrably remains a close dependency. Non-reducing operations cannot consume reservations. Merely widening financial amounts does not fix it.
- Old profiles/capacity remain supported through all remaining closes. Concurrent new risk/funding/management cannot erode reserved resources. Ledger/receipt locks and idempotency must protect the certificate together with financial state.
- Clear positive-price eligibility: F=t=10^-28 and sell slippage 0.01 produce floor(F*(1-s)/t)*t=0. A floor-rounded sell needs F*(1-s)>=t. Define that admitted valid-frame domain in advance; do not later relabel an adverse in-domain close as invalid to hide a precision failure.
- Finite infrastructure can fail or fill up. The defensible theorem is representability and bounded work for each legal close under reserved, available infrastructure, not guaranteed wall-clock execution or unlimited immutable history. The proposal explicitly excludes outages; its operational reservation scope still needs specification.

Until these facts exist, the universal production guarantee is **unproved**, rather than disproved by CLR's old limits or proved merely by choosing BigInteger.

## 4. Actual CLR, EF Core, Npgsql and PostgreSQL boundaries

Installed stack reviewed: .NET SDK 10.0.404, EF Core 10.0.15, Npgsql/provider 10.0.4; dedicated PostgreSQL reported server_version_num=180007.

| Boundary | Independent finding |
|---|---|
| Current model | All 46 fields still have decimal/nullable-decimal CLR types: 45 numeric(28,10), one numeric(9,4). Offline metadata exactly matches C01-C46 and the current snapshot. That is current-model parity, not implementation of the proposal. |
| CLR operations | Exact Add/Multiply checks already reject unsupported results in relevant helpers. RiskCalculator still deliberately uses decimal division for sizing and `notional/leverage`; 1m/3m*3m != 1m was reproduced. It is an unchanged hypothetical entry preview, not exact settlement authority. Keep its adverse tick and risk-budget safeguards. Recompute exact actual costs/reservation in the future entry transaction. |
| Other current paths | Position-action/transaction-plan DTOs, account entities, JSON converter and legacy quantity/scale/version guards are still decimal-based. FinancialPrecisionGuard only examines values whose runtime type is decimal; it would skip new wrappers/BigInteger unless redesigned. Broadening a few database columns cannot make these paths exact. |
| Npgsql default | NUMERIC defaults to decimal; ExecuteScalar/GetValue/GetDecimal and EF decimal materialization are unsafe for broad results. BigInteger is an explicit integral mapping. 1.5::numeric was rejected rather than converted into an exact fraction. [Mappings](https://www.npgsql.org/doc/types/basic.html), [10.0.4 conversion source](https://raw.githubusercontent.com/npgsql/npgsql/v10.0.4/src/Npgsql/Internal/Converters/Primitive/PgNumeric.cs). |
| EF BigInteger | Provider 10.0.4 has an integral NUMERIC mapping and string-based EF JSON reader/writer. This does not supply a Rational or coefficient/scale mapping, API JSON policy or multi-component value converter. Do not rely directly on provider-internal APIs. [Mapping source](https://raw.githubusercontent.com/npgsql/efcore.pg/v10.0.4/src/EFCore.PG/Storage/Internal/Mapping/NpgsqlBigIntegerTypeMapping.cs), [EF conversion contract](https://learn.microsoft.com/en-us/ef/core/modeling/value-conversions). |
| PostgreSQL | Unconstrained NUMERIC avoids typmod coercion but has physical bounds: 131072 digits before and 16383 after the point; it also admits special values that the financial domain must reject. It cannot store a repeating rational as one exact scalar. Store normalized integer numerator/positive-denominator components. [Numeric documentation](https://www.postgresql.org/docs/18/datatype-numeric.html). |
| SQL division | For n=3*10^40-1, observed floor(n::numeric/3)=10^40, but exact div(n,3)=10^40-1. div(-1,3)=0, mod(-1,3)=-1: signed-floor correction is required. Integer quotient/remainder is mandatory for allocations; a default numeric quotient can already have rounded. |
| Binary read limit | Dense integers of 131068 digits read as BigInteger; 131069 and 131072 digits store/return as exact text but BigInteger binary reads throw ArgumentOutOfRangeException. Npgsql 10.0.4 reads the base-10000 digit count as signed Int16; 32768 groups cross that boundary. The safe carrier bound must account for this, even though PostgreSQL accepts the value. [Converter source](https://raw.githubusercontent.com/npgsql/npgsql/v10.0.4/src/Npgsql/Internal/Converters/Primitive/NumericConverters.cs). |
| Exact nominal transport | Parameterized canonical text cast to unconstrained NUMERIC and explicit `::text` reads can preserve finite values, including half a book unit. Alternatively, verified integral components can use BigInteger within the selected bounds. HasColumnType alone does not convert a string parameter into NUMERIC. The entire model/store strategy must be selected and tested. |
| JSON/UI/outbox | Use canonical invariant strings and explicit unit/profile IDs; ratios are normalized numerator/denominator objects. Never route authoritative wide results through the existing decimal converter, a JSON double, locale formatting or Phase 4 financial DTOs. Presentation/delivery cannot prevent a close. Equivalent numeric spellings normalize for request hashing, while source evidence remains separate. |

No financial operation traversing CLR decimal can be claimed universally exact today. Exact external D values may cross CLR decimal losslessly; settled B/E28/R values must not. Provider compatibility is **partial and conditional**, not an out-of-box BigInteger/Rational-to-NUMERIC round-trip guarantee.

## 5. Independent check of all 46 columns

Names below were matched against actual offline EF metadata, not copied counts alone. D means exact external atom/settings; E28 exact finite price/quantity; B integer book-unit authority with explicit nominal mapping; R ratio authority and optional exact finite projection; L frozen history. Current mappings remain unchanged.

| ID | Column | Review conclusion |
|---|---|---|
| C01 | Fills.Price | E28 appropriate; preserve effective tick price and metadata version, not D coefficient cap. |
| C02 | Fills.Quantity | E28; no decimal remainder cast. |
| C03 | Orders.Price | Nullable D input valid; actual execution price is separate. |
| C04 | Orders.Quantity | E28 needed for reduce-all remainders. |
| C05 | PaperAccounts.Available | B; reconstruct from integer postings, with explicit deficit/netting semantics. |
| C06 | PaperAccounts.Balance | B; bucket identity and asset denomination must be explicit. |
| C07 | PaperAccounts.DeficitLiability | B; no CLR output ceiling; audited settlement and no fabricated funds. |
| C08 | PaperAccounts.OrderReserved | B; atomic bucket transfers, not expense. |
| C09 | PaperAccounts.PositionMargin | B; exact reserved collateral. |
| C10 | PaperAccounts.ReservedMargin | B; reconcile to its components, no independent money creation. |
| C11 | PaperBalanceEntries.BalanceChange | L; preserve numeric(28,10), values and immutable history, no new writer. |
| C12 | PaperBalanceEntries.MarginChange | L; same; never downcast new postings here. |
| C13 | PaperFills.Fee | B; exact proportional raw charge, unique per-fill posting, no second allocated charge. |
| C14 | PaperFills.Price | E28; side-aware tick operation precedes exact notional. |
| C15 | PaperFills.Quantity | E28; exact committed reduction. |
| C16 | PaperFills.RealizedPnl | B only for posted gross delta; exact economic ratio/residual companion mandatory. |
| C17 | PaperFundingAudits.Amount | B; clarify wide settle-all versus B funding-admission cap. |
| C18 | PaperJournalLines.Amount | Positive B with debit/credit side; exact per-asset equality. |
| C19 | PaperOrders.FilledQuantity | E28; concurrent accumulation under the transaction lock. |
| C20 | PaperOrders.Quantity | E28; both original and remaining semantics pinned. |
| C21 | PaperOrders.ReservedMargin | B; cumulative transfer/release anchor. |
| C22 | PaperPositions.AverageEntryPrice | R; a required finite NUMERIC cannot encode 5/3. Approve nullable exact projection/companion or replacement model. |
| C23 | PaperPositions.Leverage | D input valid; use exact rational division and explicit reserve ceiling. |
| C24 | PaperPositions.Multiplier | D atom valid; pin version and include once. |
| C25 | PaperPositions.PriceTick | D metadata valid; independent of display/book precision. |
| C26 | PaperPositions.Quantity | E28; quantity-step-aligned exact net remainder. |
| C27 | PaperPositions.QuantityStep | D metadata valid; use integer alignment checks. |
| C28 | PaperPositions.RealizedPnl | B for cumulative posted gross; lifetime exact P/r stored separately. |
| C29 | PaperPositions.ReservedMargin | B; release all remaining collateral once at flat. |
| C30 | PaperProtections.Quantity | E28; OCO/remaining coverage shares one owned quantity. |
| C31 | PaperProtections.TriggerPrice | D supplied trigger valid; positive, tick/side validation retained. |
| C32 | Positions.EntryPrice | R for weighted average; keep units/multiplier conversion explicit and out of close authority. |
| C33 | Positions.Quantity | E28; no narrowed mirror of net quantity. |
| C34 | RiskProfiles.FixedRiskUsdt | D settings valid; invalid entry input rejects growth only. |
| C35 | RiskProfiles.Leverage | D settings valid; no implicit defaults. |
| C36 | RiskProfiles.MaxDailyLoss | D threshold valid; compare wide actual loss exactly. |
| C37 | RiskProfiles.MaxExposure | D threshold valid; do not downcast actual exposure. |
| C38 | RiskProfiles.MaxLeverage | D threshold valid, retain business bounds. |
| C39 | RiskProfiles.MaxOpenRisk | D threshold valid; exact/conservative aggregate comparisons for new risk. |
| C40 | RiskProfiles.MaxPositionNotional | D threshold valid; compare exact actual notional. |
| C41 | RiskProfiles.MaxRiskPercent | D percentage valid; retain existing semantics. |
| C42 | RiskProfiles.MaxRiskUsdt | D threshold valid; no permissive production default. |
| C43 | RiskProfiles.MinAvailableMargin | D threshold valid; compare directly to B, no CLR cast of B. |
| C44 | RiskProfiles.RiskPercent | D plus original four-place input rule; reject before any coercing typmod cast. |
| C45 | RiskSnapshots.AppliedLeverage | D original decision value valid; not settlement authority. |
| C46 | RiskSnapshots.AppliedRisk | D original decision value valid; preserve its mode/unit context. |

Totals verified: 19 D + 10 E28 + 13 B + 2 R + 2 L = 46. There is no existing unrealized-PNL column in this inventory; unrealized amounts remain exact derived ratios. New rate schedules, anchors, subsidiary journals, capacity certificates and counters are additional schema/contracts, not covered by the count. Do not silently reinterpret existing nominal values as unit counts or rewrite legacy history. A future value-preserving migration must widen compatible carriers and add the missing authority/ownership state; narrowing rollback is not generally safe.

## 6. Review of all 24 acceptance specifications

All T01-T24 remain **pending as production acceptance tests**. “Math checked” below describes independent identities/vectors, not application or PostgreSQL transaction coverage.

| Spec | Independent assessment / required completion |
|---|---|
| T01 | Wide integer identity supported; add coefficient/scale boundaries and exact API/EF round-trips, including negative/zero. |
| T02 | Four-factor lattice proved; include finite subquantum rational allocations, not just non-terminating division. |
| T03 | Tiny notional/fee vector correct; future matching/store must preserve it without the legacy entry preview becoming settlement authority. |
| T04 | Remainder exceeds CLR coefficient capacity; close-by-ID, protections, receipt and every mirror need E28. |
| T05 | LONG repeating allocation vector math checked; production cash/subsidiary postings pending. |
| T06 | SHORT repeating vector math checked; closing-side/ownership execution still pending. |
| T07 | Loss vector/signed floor math checked; add positive-to-negative PNL transitions. |
| T08 | Rebase vector math checked; preserve lifetime cash/residual/fees and proof certificate atomically. |
| T09 | Reject-only-growth is necessary; test K-1/K/K+1 and prior close after failed rebase/config change. |
| T10 | Fee aggregate exact; add historical counters near capacity and fees spanning duplicate/retried partial fills. |
| T11 | Cumulative releases/ceil vector math checked; add rebase/transfer and extremely small leverage without double-reserving. |
| T12 | Prefix allocations math checked; require zero weights rejection, stable order and no retry-dependent residual recipient. |
| T13 | Per-position independence valid; forbid a required unbounded account/counterparty rational aggregate. |
| T14 | Wide deficit close representable conditionally; define exact deficit netting and concurrent admin settlement. |
| T15 | Necessary PostgreSQL test; needs independent connections, locked latest anchors and mixed new-risk/close operations, not only close races. |
| T16 | Necessary PostgreSQL test; replay close-all after the stored remainder changes; hash original request rather than mutable derived state. |
| T17 | Necessary PostgreSQL failures at every write; also inject normalization/serialization/receipt failure before commit. |
| T18 | Conservation identities proved; immutable negative residual transitions and matching cash/subsidiary journal templates remain unimplemented. |
| T19 | Principal-bound audit unchanged; resolve blanket funding cap versus wide deficit-settle-all before asserting acceptance. |
| T20 | PNL H bound proved; complete full-expression/provider/counter/row/resource certificate and boundary benchmarks are missing. |
| T21 | Pin old valid profiles; explicitly define zero tick-adjusted frame handling and untrusted input resource checks. |
| T22 | Read-only provider/SQL counterexamples reproduced; exact wrapper/mapping/JSON parity still pending. |
| T23 | Reporting/display independence is necessary; exercise failure of every optional downstream formatter/aggregate. |
| T24 | All 46 names/counts match current metadata; exact future carriers remain unimplemented; risk regressions pass unchanged. |

Missing or insufficiently explicit regression cases to add before implementation acceptance:

1. **Finite subquantum:** +/-delta/2 and delta/2^n with scale >112, repeating delta/3 and coprime denominators; retain exact claims, never round to delta.
2. **Decreasing claim before flat:** e.g. LONG total cost U over Q=7 (1@0.4 plus 6@0.1), closes @0.5 produce residuals 3/7,6/7,2/7 book units; the third transition reverses 4/7 while inventory remains. Test sign crossings, rebases, zero PNL and final claim removal.
3. **SQL quotient boundary:** n=+/- (3*10^40-1), denominator 3, plus exact multiples and +/-1 neighbours; compare integer quotient/remainder floor with the independent oracle.
4. **Provider boundaries:** dense 131068/131069/131072 digits, sparse powers with large weights, negative values, integral NUMERIC with trailing zeros, fractional rejection, NaN/Infinity, exact text and parameter paths. Derive stricter supported bounds from tested resource limits.
5. **Capacity as a whole:** max prospective anchor, account/counterparty obligations, fees, reserve ceiling and all cross-products; reject admission if any future close dependency is not certified. Benchmark actual normalization and serialization, not only H-bit PNL output.
6. **Counter/row exhaustion:** near-limit versions/sequences, zero-effect retries, cancellations/protection edits and outbox/receipt identifiers cannot consume close headroom. Bound active protective/order/fill work per transaction.
7. **Account rational explosion:** many coprime per-position residuals and shared simulation counterparty; no bounded mandatory global denominator or reporting request can block one close.
8. **Concurrent growth and settlement:** same symbol pending fills, other-symbol slot admissions, manual close/SL/TP, admin funding/deficit settlement; capacity/quantity/fees/receipts remain atomic on independent connections.
9. **Deficit plus residual:** a negative fractional PNL with liability, later positive PNL, partial administrative repayment and settle-all >M; exact funding evidence, no double liability or unexplained free available balance.
10. **Profile/metadata boundaries:** F=t with sell slippage, lowest valid positive effective price, schedule/profile upgrade during an open position, multiplier version mismatch, finer unsupported external atom and retained old close policy.
11. **Canonical request/transport:** equivalent decimal spellings, negative zero, normalized ratios/signs, huge exponents/digit strings rejected before allocation, close-all replay after state changes, locale and optional Phase 4 failure independence.
12. **Migration/import semantics:** every C01-C46 round-trip under its approved carrier, nominal-to-unit translation preserving value, null finite average with mandatory rational authority, unchanged frozen history and no narrowing rollback. This requires separately approved schema work and committed PostgreSQL evidence.

## 7. Safe validation actually executed

- `dotnet build TradeCore.sln --no-restore`: passed, 0 warnings/errors.
- `dotnet test TradeCore.sln --no-build --no-restore`: passed, 176 unit and 33 integration cases; 5 integration cases skipped. A separate quiet unit run confirmed 176/176.
- Existing integration coverage includes 9 real read-only PostgreSQL identity/catalog/cast/wire cases. Other integration tests use offline configuration/SQLite. No PostgreSQL financial table transaction ran.
- Temporary external review probe: **12 read-only PostgreSQL assertions and 4 offline CLR/EF assertions passed**, reusing the existing verified User Secrets fixture. Each connection verified tradecore_paper_test/session+effective runner and restricted attributes before SELECT work; expression probes used read-only transactions rolled back afterward. The boundary failures above were expected counterexamples, not successful unrestricted mappings. No API/default/development connection was used.
- Independent Python standard-library Fraction/integer oracle: **35,011 assertions, 1,000 seeded LONG/SHORT histories, 3,437 reductions, 776 decreasing-residual transitions**; checked conservation, rebases, full-flat residual zero, reserve/prefix identities, quantum/bounds and document inventories. This is mathematical evidence, not the proposed .NET implementation, admission engine or PostgreSQL persistence.
- Five installed-ledger cases remain skipped: runtime schema/owner isolation; direct-history/admin execution restrictions; direct journal/projection writes; administrative invocation denial; installed immutable/deferred triggers. Reason: separately approved schema provisioning/runtime grants are absent. New T01-T24 committed financial/rollback/concurrency tests are not implemented or executed.
- RiskCalculator SHA-256 remains `4209764C4FD3DE849E3D68AA6723150934D73D6A8B607F1415B00B261BF74531`; Phase 4 source diff is empty. No application/test source, dependencies, migrations/SQL, roles/grants, credentials or database data changed during this review. Temporary probes are review evidence, not a production implementation.

## 8. Exact sequence after manual approval

1. Resolve/approve the five conditions above, including the physical mapping, reversible entitlement templates, scope of funding cap, valid-frame grammar and complete capacity-certificate contents. Freeze the versioned policy specification first.
2. Implement isolated exact finite/unit/rational types and canonical JSON/hash contracts; port the oracle vectors/property cases. Keep the corrected RiskCalculator and Phase 4 unchanged. No execution/store connection yet.
3. Implement and benchmark exact prospective admission and pinned close certificates for the complete operation graph, counters and bounded work. A failed growth admission leaves the prior position/certificate unchanged. Verify exact risk/margin comparisons alongside the unchanged entry gate.
4. Implement verified exact provider/model/read/write adapters for every non-L field and additional authority state. Extend write guards for all types; prove nominal/unit identity. Run read-only provider conformance first; no implicit decimal route.
5. Complete operation-specific balanced cash/subsidiary templates, reconciliation, idempotency/ownership and a single atomic transaction-plan contract. Keep execution disconnected. Add signed residual/deficit/funding and rollback tests.
6. Prepare a separate additive schema/model/migration review for all new authority, constraints/counters and 46-column effects. **Do not execute it under the present permission freeze.** Obtain separate database/permission/migration approval and verify dedicated identities before any installed-schema work.
7. Only after that approval, implement/verify the PostgreSQL transactional store with all T01-T24 and missing cases on independent connections, including committed-state failures, replay, concurrency and reconciliation. Preserve committed evidence.
8. Perform a final acceptance/security review before any separate paper-execution authorization. Phase 5 completion cannot be inferred from this architecture recommendation. No live trading or Phase 6.

Stop here for manual review. No implementation or database action is authorized by this report.

## 9. Focused continuation: the three unresolved contracts

This section continues the completed verification; it does not rerun or replace sections 1-8. It selects a concrete design for review, not an implemented store/schema. Funding and frame ambiguities are resolved inside the certificate contract rather than introduced as separate workstreams.

### 9.1 Concrete provider path: integral components end to end

**Select the versioned integral-component alternative already permitted by the audit.** New authoritative price/quantity and monetary fields are explicitly named unit components; do not reinterpret any existing nominal NUMERIC column in place. A future additive schema review must provide versioned rows/tables that do not require fabricated legacy scalar values to satisfy old NOT NULL columns. Existing history and its nominal units remain intact. This review selects representation, not DDL or a migration.

| Semantic type | Exact application / persistence components | Scale / invariant |
|---|---|---|
| Effective price | BigInteger PriceUnits | Nominal price = PriceUnits * 10^-28; exact tick multiple. |
| Quantity, remaining quantity, step | BigInteger QuantityUnits / StepUnits | Nominal quantity = QuantityUnits * 10^-28; positive step, exact integer alignment. |
| Money, fee, margin, balance, posted PNL | BigInteger AmountUnits | Nominal USDT = AmountUnits * 10^-112; signed PNL, appropriate nonnegative bucket/fee checks. |
| Exact cost, economic PNL, fractional entitlement | Separate BigInteger Numerator / Denominator | Ratio in book units; denominator >0; GCD=1; zero=0/1. Entitlement 0<=n<d. |
| D settings/source atoms | Existing exact decimal ingress, then coefficient/scale decomposition | No arithmetic rescaling through CLR decimal. A trusted multiplier/rate can be represented internally as integer units at scale 28. |
| Versions / operation and journal sequences | Nonnegative BigInteger constrained to a versioned 256-bit counter format | Financial magnitude is unrelated to counter format; reserved increments are mandatory. No signed Int64 dependency. |

EF maps the **integral component properties** using the provider's native BigInteger-to-unconstrained-NUMERIC mapping, with no precision/scale typmod. Ratio components are separate properties/owned components, not a converter that squeezes two values into one column. Immutable wrappers may convert to BigInteger; immutable numeric equality/comparers must agree. Neither the decimal global convention nor the current decimal-only guard applies implicitly to these fields: the future model/guard must explicitly validate every component and domain.

Npgsql binds BigInteger NUMERIC parameters and reads explicitly as BigInteger, including EF materialization. No GetDecimal, default numeric GetValue/ExecuteScalar, nominal decimal converter, floating point or fractional NUMERIC materialization is permitted in the authoritative path. Every persisted component is a finite integer checked **without numeric(p,0) coercion**. Database entry points enforce integrality, sign, profile limits and permitted operation templates; runtime cannot directly write components/history. Fractions arrive as numerator/denominator components, never n/d SQL expressions.

For scale-28 component integers p,q,k,r, with V=10^28:

```text
notional_book_units = p*q*k*V
fee_book_units      = p*q*k*r
margin_reserve      = ceil(notional_book_units*V / leverage_units)
```

These are exact integer formulas, including tiny fees. Prices are tick-adjusted with integer quotient/remainder before computing notional. Margin uses integer ceiling; signed PNL allocation uses signed integer floor. No multiplication by 10^112 happens inside CLR decimal. Legacy decimal imports use GetBits, then exact BigInteger powers of ten; a value must satisfy its declared source policy before import.

Transport uses canonical invariant integer **strings** with asset, component scale and immutable arithmetic-profile ID. Ratios carry normalized numerator/denominator strings and the same book-unit identity. Nominal UI strings are obtained by exact decimal-point insertion or a separately labelled display approximation. Canonical hashing rejects ambiguity; original source evidence is retained separately. Do not assume a provider's string-based JSON writer is the invariant API/hash contract; test the application codec under en-US and fa-IR. Clients do not choose scales, profiles, capacity, posting amounts or authenticated identity.

The provider limit is the minimum of configured resource bounds and the verified native path: all integer components require `digits10(abs(value)) <= 131068`, in addition to bit/field-size checks. That conservative bound avoids the demonstrated signed digit-count failure. Selected operating limits must be much smaller if benchmarks/JSON/index/buffer limits require it. This is not permission to use PostgreSQL's maximum as an operating default. Numerator/denominator amounts are not indexed as arbitrarily large financial keys.

**Compatibility outcome:** this path uses an installed native mapping and avoids an unimplemented arbitrary-fraction NUMERIC converter. It is mathematically exact within certified bounds. Actual wrapper/EF mapping, parameter/read, JSON, constraint and migration tests remain required. Do not claim the current 46 decimal fields implement it. D fields retain their original input semantics; E28/B/R roles gain explicit authority components; both L columns remain frozen. The old 46-column nominal matrix remains the semantic inventory, not an instruction to rename nominal amounts into integers silently.

### 9.2 Capacity certificate: admission facts and protected headroom

**Trusted immutable profile, mandatory configuration:** atom/frame/rate bounds, maximum frame age, positive tick-adjusted frame eligibility, quantity step, multiplier, book scale, K, active order/protection limits, work/field/receipt/outbox byte budgets, operation-row quota and tested CPU/memory limits. No production value is supplied here. A missing limit blocks growth. The original H bound covers PNL; the following certificate covers the rest of a close.

The certificate has the following required payload; it is server-derived evidence, never a client authorization token:

| Part | Required facts |
|---|---|
| Immutable scope | Version/ID, UserId/AccountId/position epoch, anchor identity/hash, side and instrument/multiplier/frame/fee/codec/profile versions. |
| Arithmetic proof | K/H/Sbits/work-bit limits; normalized anchor bounds; per-node expression-trace version and integer upper bounds; provider/database/JSON compatibility fingerprint. |
| Economic envelope | Remaining steps, Xcap/Aceil/Fcap/G/D; account wallet/deficit/bucket caps; bounded historical gross fees, PNL, funding and debit/credit totals. |
| Reserved capacity | Counter high-water marks/caps, per-position/account protected close increments, final admin slot, evidence row/byte quotas, bounded active children and per-operation work/serialization limits. |
| Commit watermark | Last committed operation, position/account versions and economic seal; remaining reservations derived from those facts, with immutable operation-linked consumption records. |

Immutable profile/proof fields remain pinned. Remaining-capacity projections change only with the financial transaction and must equal the immutable consumption history. New risk re-certifies under lock; failed admission does not overwrite the old certificate. Missing/inconsistent fields prevent admission rather than creating a permissive certificate.

V1 has one affected position and at most one actual fill per settlement transaction. Multiple targets/partial fills run separate, deterministically ordered operations. Each position epoch pins its side/instrument/multiplier; reopening after flat starts a new epoch, including an opposite-side opening. Do not apply the constant-side proof across two different epochs. Every actual fill reduces an integer number of steps. At admission, let N_i = remaining_quantity_units / step_units, an exact positive integer. All legal remaining fill subdivisions contain at most N_i nonzero reductions. An operational bound on N_i and reserved evidence bytes is mandatory; admitting 2^190 potential writes merely because a counter can represent them is not sufficient.

In the rest of this certificate, amount bounds are **integer book units**: B_u = B/delta for the configured nominal wallet cap B<=M. Quantities and prices in the Xcap formula denote their exact nominal values; implementation uses the integral formulas in 9.1. For each position i, persist the fixed anchor/certificate, current quantity and bound the remaining exit notional by the profile's worst eligible adverse price:

```text
Xcap_i = Pbar_i * remaining_quantity_i * multiplier_i / delta
Aceil_i = ceil(exact remaining entry cost in book units)
Fcap_i = Xcap_i                  # conservative proportional-fee bound
G_i = (LONG ? Xcap_i : Aceil_i) + N_i
D_i = (LONG ? Aceil_i : Xcap_i) + N_i + Fcap_i
```

Pbar is computed exactly from the trusted maximum frame price/slippage and pinned tick, and is <=3M under the reviewed domain. All divisions above are exact unit conversion or explicitly labelled integer ceiling. `G_i` bounds total positive future posted gross PNL; `D_i` bounds negative posted gross plus fees. Each signed-floor increment differs from economic PNL by less than one book unit, hence the **N_i-unit allowance**, not an assumption that only a single residual transition matters. Margin transfers cannot increase wallet balance.

The allowance also supports induction after a partial close: for allocated cost a and remaining cost b, `ceil(a)+ceil(b) <= ceil(a+b)+1`, while at least one remaining step is consumed. For LONG, positive posted gross cannot exceed its integer exit notional and negative gross is <=ceil(a); SHORT swaps these bounds. Exit notional and fees consume their proportional Xcap budgets. Therefore actual committed charges/credits plus the updated remaining G/D envelope stay within the prior envelope, including fractional cost and signed-floor cases.

Under the approved explicit deficit policy, Available and DeficitLiability can coexist: positive PNL must not silently repay liability. Account certificates therefore bound both projections separately, not merely their net:

```text
WalletCap  = B_u + sum(G_i)
DeficitCap = existing_liability + sum(D_i)
```

At a new-risk admission existing liability must be zero, wallet units must be <=B_u, and pending exposure must pass J and unchanged risk gates. Pending growth shares the symbol inventory/slot limit and must revalidate/re-certify at each fill. A failed rebase cannot consume the old certificate. Account bucket bounds, every order/position reservation and historical **gross debit/credit** counters are included; a small net PNL cannot certify arbitrarily large offsetting historical postings.

Clarify B as a cap on **new freely available wallet funding / growth admission**, not a CLR-sized cap on an audited repayment amount. Funding-only cannot raise wallet units above B_u. A combined Admin FundAndSettle operation has explicit nonnegative F and S in book units, with `S <= min(liability, available+F)` and `F-S <= max(0,B_u-wallet)`; F=S may therefore exceed M/delta while leaving wallet unchanged. Funding and settlement are separately identified/audited in the same transaction. Funding alone never repays liability. No administrative execution is granted to runtime, and no automatic top-up/offset occurs.

This also bounds admin intermediates: F <= DeficitCap+B_u and transient available <= WalletCap+DeficitCap+B_u. Over the remaining reductions, total settled deficit is <= initial liability+sum(D_i), and total additional funding is conservatively <= B_u+initial liability+2*sum(D_i), because cash can be consumed only by the bounded closing charges or explicitly repaying created liability. Other transfers/withdrawals are outside this certificate and cannot be added without a new proof.

For every required state field, derive a concrete upper magnitude, including historical fees, PNL, funding and positive debit/credit totals. Future cash-journal gross debit/credit is bounded by the sums of reserve release, absolute PNL, fees and the bounded administrative funding/settlement above. Let Sbits be the maximum of these derived bit lengths, H=2K+857, price/quantity components and the 256-bit counters. Store the actual limits/certificate, not only the name H.

Validate the complete expression trace before admission:

- Fixed-anchor PNL/cost expression: the proved H; reductions reuse it, no repeatedly divided basis.
- Tick/fee/notional products: exact scale-28 integer factors, with explicit intermediate bounds; theoretical margin numerator adds the V factor and stays below 2^759 under the reviewed global atom bounds.
- Pairwise rational arithmetic/comparisons: at most 2*Sbits+2 work bits. Each chained expression is decomposed into checked nodes; no assumption that all arbitrary chains fit that bound.
- Bounded cash-journal sum: amount-bit bound plus the exact line-count bound; normalization, deficit/admin transient values and receipt/hash construction have their own entries in the trace.
- Integral SQL intermediates fit PostgreSQL's integer-digit limit; persisted/read components also fit the stricter Npgsql limit. Canonical digit counts are computed with integer arithmetic, not floating logs. Serialized field/aggregate byte counts and index-key sizes fit the selected tested limits.

**Counters, identities and evidence:** account/position versions and journal/operation sequences use integral 256-bit counters, never wrapping. Under J<=2^31-1 and N_i<2^190, sum(N_i)<2^221, so remaining close increments fit the format; admission must still check space above the current high-water mark. Reserve sum(N_i) account-operation/cash-journal increments, corresponding position increments and **one final administrative settle-all slot** if liability can arise. A non-reducing edit/partial admin operation is accepted only if it leaves these reservations intact. Replays consume no counters/quota. Final settle-all can explicitly combine funding and repayment, using one reserved operation; earlier admin work must leave the final slot available.

New financial child identities are collision-free compound keys `(UserId, AccountId, operation_sequence, child_kind, ordinal)`, not a hash or freshly required GUID whose finite namespace is ignored by the proof. Existing account/position IDs can remain stable GUIDs; future public/legacy child-ID adapters cannot become mandatory close work. Journals with no cash lines do not consume a cash-journal sequence; operation sequence still orders their receipt/claim transition. Native transaction IDs are opaque audit metadata, not signed Int64 financial counters.

Reserve evidence and bounded transaction work before growth. With at most O cancelled funded orders, one close cash journal needs at most `8+2*O` lines: release (2), loss with cash/deficit split (3), fee split (3); profit uses fewer. One nonzero subsidiary transition has two lines. Active protection/order edits are bounded by pinned quotas, with fixed upper receipt/outbox fields. Reserve per-reduction immutable row/byte quota plus the final admin operation. Every writer uses the existing frame/account/child lock order and serializable whole-transaction retry; quota/certificate changes commit with the operation. Shared frames have their own bounded liquidity/update budgets; no new Int64 exhaustion dependency is introduced there.

This is a **logical accounting/resource reservation**, not a claim PostgreSQL preallocates future disk pages. Physical infrastructure availability remains a prerequisite. A full-history common-denominator report or historical SUM with no bound cannot be required to close; reconcile through bounded exact per-account components/prefixes and independently auditable history. Shared platform-counterparty totals are reporting, not a mutable global ratio/counter every user close must update.

**Induction:** admission verifies all bounds and reserves the maximum remaining N_i operations. A legal reduction reduces remaining steps, uses at most its reserved work/rows/increments, respects the fixed-anchor and G/D bounds, and atomically updates its consumed budget and state. Thus the remaining certificate still covers all reductions of the remainder. Growth repeats admission; rejected growth leaves the old state. Management cannot consume protected budget. This establishes bounded representability for the specified operation graph under available infrastructure; implementation, operating limits, index/byte tests and benchmarks must verify every premise before the guarantee is asserted.

### 9.3 Residual posting contract: no second cash settlement

All facts below are derived by trusted operation-specific posting from locked state. Neither client requests nor runtime callers may supply arbitrary journal lines or authenticated administrator identity.

For a reduction compute exact P_after, U_after=floor(P_after), r_after, actual fee and release using the pinned anchor/profile. Persist immutable settlement facts: previous/next position version, anchor ID, operation/fill identity, previous/next P,U,r, margin/fee and policy/certificate links. `delta_U=U_after-U_before`; `delta_r=r_after-r_before`. Store each rational as normalized integer components in book units.

Cash templates follow the existing chart of accounts:

| Component | Debit | Credit |
|---|---|---|
| Release position/order reserve | Available | PositionMargin / OrderReserved |
| Positive delta_U | Available | PnlClearing |
| Negative delta_U | PnlClearing | Available for cash paid; DeficitLiability for shortfall |
| Actual exit fee, once | FeeExpense | Available for cash paid; DeficitLiability for shortfall |
| Explicit audited funding F | Available | SimulationFunding |
| Explicit audited deficit settlement S | DeficitLiability | Available |

Release precedes PNL and fee allocation to cash/shortfall. Positive PNL does not offset DeficitLiability automatically; new exposure remains blocked until explicit audited repayment. Combine the cash lines into one balanced operation journal, retaining fill/component attribution. Omit zero lines, never round positive amounts to zero. Funding/settlement is not called implicitly by a close.

Subsidiary templates use account/position-scoped `FractionalPnlReceivable` and `SimulationFractionalPnlPayable`, with the same asset/book profile:

| delta_r | Debit | Credit | Exact magnitude |
|---|---|---|---|
| >0 | FractionalPnlReceivable | SimulationFractionalPnlPayable | normalized delta_r numerator/denominator |
| <0 | SimulationFractionalPnlPayable | FractionalPnlReceivable | normalized abs(delta_r) numerator/denominator |
| =0 | No subsidiary journal lines | No subsidiary journal lines | Settlement facts/seal still record the transition. |

Both nonzero lines have identical normalized magnitudes and equal opposite sides. Do not store a rounded NUMERIC expansion or SUM(n/d). A decreasing claim is an immutable reversing posting, not a DELETE or an overwrite of its history. At flat r_after=0; its reversal is **already economically settled by delta_U**. There is no extra “dust refund”, fee, funding or cash-transfer line. Average-price/reporting projections are never input to this contract.

The single serializable transaction locks trusted frame/account/position/children in the existing global order, checks/replays the account-scoped receipt, validates ownership/reduce-only quantities and the old certificate, derives the write set, and commits **all** of: fill/order/protections, anchors and quantity, cash journal/seal, subsidiary transition/journal, projections/deficit, capacity/counters, exact receipt and exact outbox event. An idempotency replay returns the prior receipt before recomputing a changed close-all quantity; different hash conflicts. A failure anywhere rolls back both ledgers and the receipt; no external notification or Phase 4 formatter runs inside settlement.

A deferred economic-settlement seal must verify, before commit:

1. Unique owned operation/fill/posting-kind identities, no second fee or claim transition, correct previous-state/last-transition link and version; all account/asset FKs agree.
2. Exact recomputation from the pinned anchor/quantity/frame facts: P_after=U_after+r_after, delta_P=delta_U+delta_r, 0<=r_after<1, and r_after=0 when flat. The old state comes from locked authority, not caller assertions.
3. Each cash journal's integer debits equal credits; the subsidiary pair is exactly equal/opposite; zero transitions have no fabricated lines. Only permitted typed templates are sealable.
4. Available, reservations and deficit match those exact postings; nonnegative bucket rules and wallet=available+reservations hold. Fees are attributed once and reserve release does not enter PNL.
5. Receipt/outbox and certificate/counter/quantity/protection state belong to the same operation. A header-only, unsealed or incompletely linked financial operation cannot commit.

Projection rows are mutable only through restricted functions; cash/claim lines, settlement facts and seals are append-only under the separate NOLOGIN owner. The seal is finalized only after all rows exist, and any later mutation/append to that sealed history is rejected. Administrative functions remain ungranted to runtime; authenticated principal integration and separately approved schema/privilege tests remain prerequisites. No new grant or enforcement claim is made now.

Reconciliation reconstructs cash and deficit from integer postings and, per position, reconstructs receivable/payable from exact subsidiary transitions and their linked prior states. It verifies the economic seal, fee/PNL/quantity/margin totals, final-flat zero entitlement and `net financial result = posted gross - fees + residual`. Account equity includes the disclosed claim exactly as a separate component, never spendable Available. Counterparty aggregation/reporting cannot impose a denominator bound on closing. Inconsistency is reported without silently repairing history.

### Focused validation and approval boundary

An additional independent Fraction/integer oracle passed **18,039 assertions over 1,987 LONG/SHORT transitions, including 851 decreasing claims**. It checked separate cash/deficit projections, signed subsidiary conservation, explicit funding/repayment, wide settle-all and protected counter ranges. An earlier envelope probe had zero random subsidiary reversals; the final probe intentionally used non-integral average costs and exercised them. These are mathematical checks, not production/database financial tests.

No new database operation or application implementation was performed in this focused continuation. Prior build/unit/integration/read-only-provider evidence in section 7 remains the actual software evidence; no rerun is claimed. Native component mappings, compound-key/schema changes, actual certificate instrumentation/benchmarks, seal triggers and committed concurrent PostgreSQL settlement still need implementation and separately approved testing.

**Recommendation remains APPROVE WITH CONDITIONS.** The three contracts are now specified for review; no production safety claim or implementation approval follows from the design alone. After manual approval: exact component/JSON types -> tested mappings -> instrumented certificate/quota/counter engine -> typed cash/subsidiary plan/seal -> separate additive migration review -> separately approved PostgreSQL transactional implementation/acceptance tests. The database permission freeze remains in force. Stop for manual approval; no execution or Phase 6.
