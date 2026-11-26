# Phase 5 Stage 2: offline capacity certificates and resource safety

**Historical prototype report.** The independent Stage 2 audit requested changes. Approved Stage 2.1 remediation supersedes the encoding, resource accounting, evidence and reservation lifecycle descriptions below; see [PHASE5_STAGE21_CAPACITY_REMEDIATION.md](PHASE5_STAGE21_CAPACITY_REMEDIATION.md). The original benchmark CSV is preserved. Stage 2.1 now awaits a new independent audit/manual approval; Stage 3 is not authorized.

Date: 2026-11-27 (Asia/Dubai). Stage 2 only. No PostgreSQL connection, provider mapping, migration, ledger, store or execution integration.

## Implementation and scope

The existing Application project now contains `FinancialArithmetic/Capacity`:

| File | Responsibility |
|---|---|
| `CapacityProfile.cs` | Explicit immutable limits, versioned grammar/cost model, invariant SHA-256 identity, retained profile registry. No production defaults or DI registration. |
| `ResourceProof.cs` | Analytical upper requirements, conservative work/arena model, fail-closed limit comparison. |
| `BoundedArithmetic.cs` | Metered integer arithmetic, signed division, Euclid, normalization, rational arithmetic, prefix release, fixed-anchor evaluation/rebase, fee/notional and residual decomposition. |
| `CapacityCertificate.cs` | Trusted input envelope, economic/resource requirements, headroom, deterministic creation result/digest, admission and independent recomputation against expected facts. |
| `CloseReservation.cs` | Immutable partial/full-close simulations, wallet/deficit accounting model and prospective growth re-certification. Old reservations retain their original profile. |

Explicit integration contracts are `ICapacityAdmissionEvaluator`, `ICapacityCertificateVerifier` and `ICapacityProfileRegistry`. None is connected to production risk admission. The only Stage 1 edit is an internal normalized-ratio construction path used **after metered Euclid**; it avoids performing a second unmetered GCD. Public Stage 1 semantics/interfaces are unchanged; its existing 105 tests still pass. No financial CLR decimal/float/double arithmetic or conversion is introduced.

This grammar covers **one linear-USDT position epoch per certificate**, one actual reduction per operation, fixed side/multiplier, scale-28 price/quantity components and scale-112 money. It is not an account-wide production certificate. Trusted market provenance, frame age, schedules, actual ownership, multi-position shared resources, child rows/locks, durable counter consumption, replay receipts and database compatibility remain integration obligations. There is no administrative funding/settlement service in this stage; their amount envelopes and one future administrative counter/evidence slot are modeled only.

## Profiles and deterministic verification

Every limit must be explicitly supplied: integer/result/product bits, rational component bits, GCD steps, primitive count, estimated cumulative allocation, input/output bytes, work units, remaining fill count, lifetime future work/evidence and per-operation evidence bytes, with allocation/work safety factors. Missing, inconsistent or unsupported checked-Int64 cost models fail closed. Assumptions and calibration identity are mandatory and hashed. Limits are immutable record values; no mutable options object can shrink an existing reservation.

Canonical fields use ASCII/invariant integers and unambiguous length prefixes (`UTF-16-character-count:field`); the resulting string is UTF-8 hashed using SHA-256, uppercase hexadecimal. Field order is specified directly in each `Canonical`/`Payload` method. Grammar and cost-model versions are included. No timestamps, random IDs, culture, wall-clock measurements or hash-map iteration enter a certificate. Serialized financial components never become JSON numeric tokens. The official bounded output is `ToCanonicalString`; a wire decoder is intentionally not introduced.

A verifier must have both the retained profile registry and the **expected trusted envelope**, not merely an attacker-supplied certificate/hash. It recomputes every field, creation trace summary, bounds and digest and compares the entire immutable certificate. Unknown profiles, a reused identity with different limits, altered scope/inputs/headroom/results or tampered evidence fail verification. A digest is not a signature or authorization token. The documented formulas/encoding permit a separate implementation to recompute the proof; the shipped verifier reuses the evaluator, while independent tests compare settlement against Stage 1 formulas.

Profiles are constructor-injected, not remotely selected. Existing registry identities cannot be replaced or removed through the registry API. Future deployments must retain the applicable grammar/cost-model implementation as well as profile data until every reservation settles. Registry loss, incompatible application upgrades or operator deletion are not numeric guarantees this library can solve.

## Analytical bounds and conservation

Let `V=10^28`, `M=2^96-1`, admitted quantity units `Q<=M*V`, multiplier units `k<=M*V`, maximum eligible effective price units `pbar<=3*M*V`, and `0<=rbar<V`. Tick and quantity step must be positive; tick cannot exceed pbar and Q must divide exactly into steps. All future simulated prices are positive, tick aligned and <=pbar; rates are <=rbar. These bounds describe the permitted domain, not an assertion that a client supplies trustworthy market metadata.

```text
N = Q / quantity_step                         # integer; configured operational cap required
Xcap = pbar * Q * k * V                       # book units
Fcap = pbar * Q * k * rbar                     # exact proportional-fee upper bound
Aceil = ceil(A)
G = (LONG ? Xcap : Aceil) + N
D = (LONG ? Aceil : Xcap) + N + Fcap
WalletCap = B + G
DeficitCap = initial_liability + D
```

`B` here is the configured free-wallet funding cap expressed in book units. New admission requires no deficit and wallet<=B. The library simulates valid reducing losses beyond available funds as DeficitLiability, never fabricated funds. Locked remaining margin is unavailable to pay fees/losses; release itself is not PNL. Positive PNL credits wallet without automatically repaying liability. Growth is rejected with a deficit or when the new envelope cannot be proved.

The certificate separately bounds total historical-plus-future fees, credits and debits; debits include losses and fees. It also records `AdditionalFunding=B+L0+2D`, `Settlement=L0+D`, `TransientAvailable=WalletCap+DeficitCap+B` and a conservative journal-gross bound including margin, G/D and funding/settlement. These are bounded amount arithmetic, not implemented journal templates. Unrelated transfers, withdrawals, compound fees or arbitrary rational aggregates are outside the grammar.

Each fill consumes at least one step, hence at most N future nonzero fills. For each signed-floor PNL increment, the error relative to exact economic change is less than one book unit. The N-unit allowances bound separate positive/negative gross totals, including fractional weighted cost. `ceil(a)+ceil(b)<=ceil(a+b)+1` and consumption of a step preserve the remaining envelope by induction. Fees obey `sum(p_i*q_i*k*r_i)<=pbar*Q*k*rbar`. These bounds hold for every legal subdivision/price/rate, not a finite set of sampled histories.

Normalized admission anchor components have at most K magnitude bits. From the approved derivation, `Q<2^190`, `X<2^665`, and the direct fixed-anchor expression has numerator/denominator <`2^(2K+857)`. Set `H=2K+857`. `S` is the larger of H, 256 and all derived account/margin/history envelope magnitudes. Pairwise work uses `W=2*S+2`.

```text
T = Dp*Da*Q
P = [Np*Da*Q + side*(X*T - Na*C*Dp)] / T
remaining_cost = Na*(Q-C)/(Da*Q)
posted = floor(P)
residual = P-posted
```

Recomputation from a fixed anchor prevents denominator growth with partial-fill count. Residual denominators divide T, including signed changes. Arbitrary rebase growth is **not** assumed bounded by the old K: calculate prospectively with a separate budget, validate the next anchor and obtain a new certificate before acceptance. Rejection leaves the old object and final-close budget intact. Rebase carries current PNL, historical fee/credit/debit totals, current wallet/deficit and a non-regressing counter watermark.

The anchor validator requires `Pa-side*A` integral. At flat, `P=Pa+side*(X-A)` is integral and the residual is zero. For every transition `delta_P=delta_posted+delta_residual`; residual changes can be negative. Simulations return those exact changes; no second cash residual payment or rounding correction is introduced.

## Bounded graph and resource reservation

The per-operation proof reserves **24 normalizations + 256 other primitive/marker nodes**. A reduction actually needs seven normalizations (two evaluations, two decompositions, one residual difference); validation/rebase/admission graphs also fit this allowance. The other-node allowance includes signed magnitude/sign work, floor adjustment, products, prefixes, fee/account/counter updates and comparisons/encoding overhead. Benchmarks may repeat multiple graphs in one context; their diagnostic trace is not itself a certificate.

Euclid requires at most `2*W+1` remainder steps per normalization: every two remainders reduce magnitude at least by half. Two final exact divisions and a normalize marker are reserved separately:

```text
gcd_steps = 24*(2*W+1)
operations = 256 + gcd_steps + 24*3
node_estimated_bytes = (256 + 32*ceil(W/8))*allocation_safety_factor
node_work = (1 + W*W)*work_safety_factor
estimated_bytes = operations*node_estimated_bytes
work_units = operations*node_work
```

The cumulative arena estimate conservatively accounts for scratch, intermediate values and trace entries; it is not merely live final-value bytes. Exact bit and counter guards execute before each BigInteger primitive. GCD checks every remainder before executing it. Rational normalization performs its own metered Euclid and divisions; nothing falls back to unmetered Stage 1 rational operators for authoritative calculations. Conservative preflight bit bounds can reject ambiguous primitive boundary products rather than allocate an extra bit to discover whether it fits. Admission reserves wider W headroom, so those conservative guards do not strand admitted reductions.

Certificate component counts bound canonical bytes using `digits10(n)<=magnitude_bits(n)`, with fixed framing overhead and explicit scope/profile ID lengths. Metadata and operand sizes are bounded before formatting/hashing. Official certificate byte limits do not claim to cover an arbitrary serialization of all diagnostic trace entries. Profiles and already-constructed numeric objects are trusted in-memory configuration; future wire input still needs the Stage 1 bounded parser and its own endpoint envelope.

Reserve `(N+1)*work_units`, `(N+1)*evidence_bytes_per_operation` and N+1 counter slots (the extra is a modeled final administrative slot). Counter ceilings are at most 256 bits; current watermark plus all protected increments must fit. A reduction consuming s>=1 steps spends at most one operation budget while decreasing the remaining close reserve by s budgets. No management API can spend it. A final close uses the same graph with a fresh pinned budget. Replaying the same immutable simulation is deterministic but **does not implement persistent idempotency or concurrent commit**.

Physical OOM, process termination, disk exhaustion and hardware/scheduler availability are outside the theorem. The work/arena figures are explicitly a conservative **logical cost model**, not a proved bound on every CLR/JIT allocation or nanosecond. Production calibration/support and deployment resource reservation are still required. This distinction must remain visible in any later admission integration.

## Reproducible benchmark evidence

No packages/projects were added in this historical prototype. `CapacityBenchmarkTests` uses two warmups and seven sequential same-process observations per workload; statistical independence is not established. It runs without other xUnit collections in parallel and records Stopwatch min/median/max microseconds plus current-thread allocated bytes. It includes mathematical assertions; those oracle/assertion allocations are included in observed bytes. Inputs are deterministic; no timing thresholds decide correctness. Setup/Fibonacci generation is outside each timed workload. Results include trace and normalized rational construction costs.

Environment: .NET SDK 10.0.404/runtime 10.0.15, Windows x64, Release build; Stopwatch frequency 10,000,000. The CSV is `PHASE5_STAGE2_BENCHMARKS.csv`, with all 24 workload/size rows and allocation/work counts. Financial arithmetic never uses time values.

| Bits | Rational median us | Fibonacci GCD median us | LONG history median us | SHORT history median us |
|---:|---:|---:|---:|---:|
| 32 | 20 | 7 | 325 | 370 |
| 256 | 34 | 111 | 525 | 575 |
| 512 | 50 | 254 | 798 | 834 |
| 1024 | 82 | 565 | 1552 | 1655 |
| 2048 | 263 | 1686 | 3900 | 4464 |
| 4096 | 591 | 5380 | 9250 | 9679 |

History workloads evaluate 16 prefixes, rebase once and fully close in both directions. Fibonacci inputs exercise long Euclid chains: 4096-bit case uses 5,900 remainders and allocates 2,183,152 measured bytes versus 99,903,040 modeled bytes. The 4096-bit SHORT history allocates 864,544 measured bytes versus 68,479,616 modeled bytes. Every sampled modeled allocation exceeds observed allocation; this is calibration evidence, not a universal allocator proof. Max elapsed includes outliers (for example 16,591 us in the largest SHORT sample); medians are not p99 or throughput guarantees.

Fixture limits are intentionally synthetic and never registered with the application. Proposed operating limits must be derived from the desired admitted grammar/envelope, this analytical graph, representative host measurements and explicit safety margins; no production K, N, memory, latency or evidence quota is selected. For illustration, K=256 and S=1369 give W=2740, 131,872 maximum nodes, 2,962,372,608 estimated bytes and 1,980,084,718,144 logical work units at both safety factors=2. This deliberately loose whole-graph bound explains why observed allocation is much smaller. It is not a recommendation to allocate that memory or enable production admission.

## Validation

- Full solution Debug build: **0 warnings, 0 errors**.
- Unit suite: **335 passed, 0 failed, 0 skipped** (281 existing, including 105 Stage 1; **54 new Stage 2**).
- Permitted integration: **24 passed, 0 failed, 5 existing skipped**. Nine connection-opening PostgreSQL cases deliberately excluded before execution; **zero PostgreSQL tests/connections ran**.
- Release diagnostic benchmark selection: **6 passed, 0 failed, 0 skipped**; these same six cases are already included in the 54 new tests, not additional unique coverage.

Coverage includes ±1/exact thresholds for 14 admission resources, positive/negative anchor boundaries, normalized numerator/denominator bounds, pre-product rejection, budget rejection without next-node mutation, adversarial 256/512/1024/2048/4096-bit GCD, culture-invariant hashes, certificate tampering/unsupported identities, old-profile closes after rejected growth, maximum source products and one-book-unit fees, full/partial LONG/SHORT closes, deficit-safe reductions and margin/claim conservation. Seeded rebase tests cover 160 histories, 1,120 partial reductions, 640 successful rebases and 160 full closes; parallel tests exercise independent immutable simulations, not persisted concurrency.

```powershell
dotnet build TradeCore.sln --no-restore
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj --no-build --no-restore
dotnet test tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj --no-build --no-restore --filter 'FullyQualifiedName!~PostgresPaperLedgerSchemaTests&FullyQualifiedName!~PaperTestIdentityTests&FullyQualifiedName!~FinancialPrecisionBoundaryTests.PostgreSql&FullyQualifiedName!~FinancialPrecisionBoundaryTests.InstalledTestNumeric'
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c Release --no-restore --filter 'FullyQualifiedName~CapacityBenchmarkTests' --logger 'trx;LogFileName=stage2-benchmarks-release.trx' --results-directory "$env:TEMP\TradeCoreStage2Results"
```

TRX files in `%TEMP%/TradeCoreStage2Results`: `stage2-unit.trx`, `stage2-integration.trx`, `stage2-benchmarks-release.trx`. Do not run unfiltered solution tests under this approval. The five skipped installed-ledger tests still need unapproved schema/grants; no assertions/security gates were weakened.

## Remaining risks and next-stage recommendation

1. Review this grammar/proof and calibrate actual operating profiles on supported hosts before any production admission. Wider or different formulas, arbitrary account aggregates, multi-position shared reservations, metadata/frame validation, protection/order quotas and physical capacity need their own bound/integration proof. The synthetic fixture profile is not suitable runtime configuration.
2. Certificates are offline evidence. Trusted identity/provenance, atomic durable consumption, concurrency/idempotency, evidence-size validation and retention of old profiles/engines remain absent. Do not infer a transaction or production close guarantee from these simulations.
3. EF/Npgsql integral-component mapping and actual provider limits are unimplemented and untested in this stage. All 46 legacy numeric mappings remain unchanged. Ledger/residual seals/store/SQL constraints and committed PostgreSQL acceptance remain blocked by separate approvals and the permission freeze.
4. Existing unsafe superuser API configuration remains a runtime blocker. Phase 2 browser verification remains deferred. RiskCalculator and completed Phase 4 remain unchanged.

Recommended next step: manual review of Stage 2 and its cost-model/calibration limits. Only after separate Stage 3 approval, implement an isolated provider-boundary/codec verification layer, binding retained profile identities to verified integral-component limits; request separate explicit authorization before any PostgreSQL connection. Do not implement persistence, ledger or execution by implication. Stage 2 stops here; **Phase 5 remains incomplete; Stage 3 and Phase 6 are not started**.
