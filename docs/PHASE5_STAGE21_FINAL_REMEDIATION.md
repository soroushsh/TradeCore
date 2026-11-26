# Phase 5 Stage 2.1 final targeted remediation

2026-11-27, Asia/Dubai. F1/F2 remediated and F3 corrected. **Ready for a new independent safety audit, not self-approved acceptance.** Stage 3, persistence integration and trading remain unauthorized. Historical audit/evidence is preserved.

## F1: every arithmetic constructor validates limits

- [CapacityProfile.cs:19](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityProfile.cs:19) centralizes scalar/bit-length validation of all 18 limits: positive counters/quotas/factors, component bounds within IntegerBits, bounded recovery count, and representable positive lifetime/evidence quotas. Both profiles and raw arithmetic construction use it.
- [BoundedArithmetic.cs:27](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/BoundedArithmetic.cs:27) rejects null profiles/limits and validates before creating its trace. The internal shared-budget path delegates through the same validation. No profile hash, codec or full-expression arena is required for primitive-only budgets.
- Positive budgets smaller than a node remain valid configuration; the node rejects before work. The minimum zero-add node costs **256 bytes / 1 work unit / 1 operation**. An independently specified one-bit node costs **288 / 2 / 1**. These are logical model costs, not physical CLR reservations. Zero/negative cost factors cannot construct a context.
- [BoundedArithmeticConstructionTests.cs:10](E:/Projects/TradeCore/tests/TradeCore.UnitTests/BoundedArithmeticConstructionTests.cs:10): **36 new cases**, including all 18 limits at zero/negative values, both null overloads, inconsistent widths/recovery, oversized aggregate quotas, six invalid-factor Fibonacci cases, positive-factor rejection and exact resource boundaries.

| Counterexample | Before: recorded independent audit | After: final Release unit run |
|---|---|---|
| 4096-bit Fibonacci, both factors 0, 4,096-byte/work budget | Accepted 5,900 remainders; 2,182,472 allocated bytes; reported 0/0 | ArgumentException in constructor; **552 allocated bytes**, no context/trace/GCD |
| Same, both factors -1 | Accepted same allocation; reported -49,951,520 bytes / -33,021,611,773 work | ArgumentException in constructor; **552 allocated bytes**, no context/trace/GCD |
| One invalid factor, other factor 2 (four cases) | Missing direct-constructor coverage | All reject at construction; **552 bytes each** |
| Valid factors 2, same 4,096-byte budget | Existing positive-factor protections | `estimated-bytes` before first remainder; **672 measured bytes**, zero charged operations/steps/trace |
| Earlier 32M-character scope / 591,660,032-byte allowance | Historical 867,167,080-byte accepted workload | Existing regression still rejects before encoding; **1,424 measured bytes** |

Before figures are historical measurements, not reruns against an old binary. Inputs are constructed before the measurement. Rejection allocation includes exception handling; its regression ceiling is 65,536 bytes, not an assertion that the logical budget caps all CLR overhead. Existing positive-factor GCD, Unicode, evidence and resource-boundary assertions remain unchanged.

## F2: atomic receipt and state resolution

[ReservationJournal.cs:48](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/ReservationJournal.cs:48) adds `ReservationResolution`; `IReservationJournal.Resolve(scope, operationId)` must obtain receipt and state from **one committed snapshot**. There is deliberately no default implementation combining separate reads. Existing Read/Find methods remain available for inspection; Consume uses Resolve.

[DeterministicReservationJournal.cs:41](E:/Projects/TradeCore/tests/TradeCore.UnitTests/DeterministicReservationJournal.cs:41) implements Resolve under the same backing lock as publication. No production provider is added. Its receipt-first, version/seal compare-and-swap and single immutable-root publication are unchanged.

Resolution argument:

1. A commit before Resolve is visible as both its receipt and resulting state. Identical request hash returns Replay with the original receipt; a different hash returns IdempotencyConflict before version rejection.
2. A commit after an absent-receipt snapshot is resolved by receipt-first TryCommit. Competing identical candidates cannot publish twice; changed payload cannot replace the receipt.
3. VersionConflict from an absent-receipt stale snapshot linearizes at that snapshot. A stale commit candidate with no matching receipt is rejected at provider CAS. Separate receipt/state observations can no longer manufacture the audited response.

The coordinator retains the existing pinned-profile preflight, canonical request hashing, checkpoint validation and resource budget. No extra lookup retry/codec loop or cost-model/serialized-format change is introduced. Future providers must independently prove atomic Resolve and receipt-first commit semantics.

[ReservationResolutionTests.cs:21](E:/Projects/TradeCore/tests/TradeCore.UnitTests/ReservationResolutionTests.cs:21): **48 deterministic barrier cases** = partial/full/rebase × LONG/SHORT × identical/conflicting payload × current/recovered state × before/after authoritative resolution. Two independent worker facades share one backing authority. Before-resolution cases force the audited absence probe → competing commit → new state read; the atomic read must include the receipt. After-resolution cases force the competing commit between snapshot and CAS.

All cases require exactly one new consumption, the original receipt on Replay, no receipt on IdempotencyConflict, unchanged state/evidence on retries, and VersionConflict for a genuinely stale new key. Existing old-profile receipts replay after rebase. [Lost-acknowledgement cases:82](E:/Projects/TradeCore/tests/TradeCore.UnitTests/ReservationResolutionTests.cs:82) add **6 cases** covering partial/full/rebase and recovery after publication. All pass. The existing 24-worker/32-identical-worker assertions and corrupted-checkpoint rejection remain intact; its test wrapper now corrupts the new authoritative resolution too.

Before: both forced identical/conflicting schedules returned premature VersionConflict. After: **all 48 return respectively Replay/original receipt or IdempotencyConflict; none duplicate consumption**. Recovery here is bounded deterministic test-state replay, not production durability or cross-process coordination.

## F3 and reproduced benchmarks

Corrected benchmark comments/output and the two historical reports:

- Cold timing begins **inside managed Main after argument parsing**, excluding OS process creation and preceding CLR startup; subsequent workload/JIT is timed.
- Seven legacy and nine complete-path sequential same-process observations are **not established statistically independent samples**.
- `PeakWorkingSet64` is OS lifetime working-set high-water including CLR/native residency, **not peak live managed heap**. `GC.GetTotalMemory(false)` is an endpoint, not a peak. Current-thread cumulative allocation is a third, different measure.

All **14 Release benchmark cases passed** (six original cases / 24 workload rows and eight complete paths / 72 raw observations). All **24 isolated processes** completed, three per complete path. Exact integer recomputation of min/median/max and population variances agreed for all eight warm summaries; every sampled allocation remained below its model total. The 4096-bit positive-factor Fibonacci benchmark still performs 5,900 remainders: **2,183,160 measured bytes / 99,903,040 modeled**.

| Complete path | Median us | Median allocated bytes |
|---|---:|---:|
| Realistic LONG | 10,400 | 7,662,608 |
| Realistic SHORT | 11,285 | 7,676,856 |
| Adversarial 256 LONG | 9,083 | 7,370,016 |
| Adversarial 512 LONG | 13,703 | 9,021,304 |
| Adversarial 1024 LONG | 19,017 | 12,397,704 |
| Adversarial 2048 LONG | 22,339 | 19,122,920 |
| Adversarial 4096 LONG | 35,838 | 32,519,048 |
| Adversarial 4095 SHORT | 67,526 | 32,823,200 |

Cold managed-workload intervals range **99,646–167,790 us**; lifetime working-set high-water **28,794,880–31,399,936 bytes**. These observations do not establish tail latency, throughput, peak live heap, physical reservation bounds or production calibration. CPU scheduling/power, tiered JIT/PGO, GC and background load remain uncontrolled; sample counts are diagnostic only.

New evidence, preserving previous CSVs:

- `docs/PHASE5_STAGE21_FINAL_BENCHMARKS.csv`
- `docs/PHASE5_STAGE21_FINAL_BENCHMARK_SAMPLES.csv`
- `docs/PHASE5_STAGE21_FINAL_ISOLATED_BENCHMARKS.csv`

## Validation, exact changes and stop

| Executed check | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Full Release build | 0 warnings / 0 errors | 0 | — |
| Full unit suite | **469** | **0** | **0** |
| Separate capacity regression selection | **188** | **0** | **0** |
| Separate Release benchmark selection | **14** | **0** | **0** |
| Isolated-process measurements (not tests) | **24 completed** | **0** | **0** |

Capacity/benchmark selections are subsets of the 469, not additional unique tests. The 379 existing cases plus 90 new cases all pass. The two existing separate-process known-fixture transport/replay tests are included. Integration project was not run in this targeted offline scope; no PostgreSQL cases were selected or executed. **Zero PostgreSQL connections.** No database/configuration/credential/permission/SQL/migration changes, packages, commits or pushes.

Exact implementation/test files changed in this checkpoint:

- `src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityProfile.cs`
- `src/TradeCore.Application/FinancialArithmetic/Capacity/BoundedArithmetic.cs`
- `src/TradeCore.Application/FinancialArithmetic/Capacity/ReservationJournal.cs`
- `tests/TradeCore.UnitTests/BoundedArithmeticConstructionTests.cs` (new)
- `tests/TradeCore.UnitTests/ReservationResolutionTests.cs` (new)
- `tests/TradeCore.UnitTests/DeterministicReservationJournal.cs`
- `tests/TradeCore.UnitTests/ReservationJournalTests.cs` (existing corrupt-state adapter; assertions preserved)
- `tests/TradeCore.UnitTests/CapacityBenchmarkTests.cs` (comment only)
- `tests/TradeCore.UnitTests/CapacityPathBenchmarkTests.cs` (metric-description output only)
- `tests/TradeCore.CapacityHarness/Program.cs` (timing comment only)

Documentation: this new report, PROJECT_STATUS.md, ROADMAP.md, DECISIONS.md, benchmark wording in PHASE5_STAGE21_CAPACITY_REMEDIATION.md / PHASE5_STAGE2_CAPACITY_SAFETY.md, and the three new CSVs above. Pre-existing dirty work is preserved. The independent audit itself is unchanged.

Reproduce with existing assets, without database tests:

```powershell
dotnet build TradeCore.sln -c Release --no-restore
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c Release --no-build --no-restore
& tests/TradeCore.CapacityHarness/Measure-Release.ps1 # fresh output directory
```

Preserved TRX, build log, SDK/CPU evidence and benchmark outputs: `C:/Users/Tarahan/AppData/Local/Temp/TradeCoreStage21Final-1bcafd85132b468ab48d85a538e49243`. Targeted initial TRX: `C:/Users/Tarahan/AppData/Local/Temp/TradeCoreStage21FinalTargeted/targeted.trx`. Existing restart files are preserved under `%TEMP%/TradeCoreStage21Results`.

Remaining gates: independently verify these fixes; verify a persistent provider's atomicity/durable head/receipt authority, bounded arbitrary-input recovery, account-wide resources and calibrated production profiles; separately approve future provider mappings/financial evidence and PostgreSQL acceptance. **Production durability remains NOT ESTABLISHED.** The new provider method is an explicit conformance requirement, not an implemented durable provider.

RiskCalculator SHA-256 remains `4209764C4FD3DE849E3D68AA6723150934D73D6A8B607F1415B00B261BF74531`; MessageBuilder/Phase 4 remain unchanged. Phase 2 browser verification remains DEFERRED, the permission freeze remains active, and Phase 5 remains incomplete. **Request a new independent Stage 2.1 safety audit and wait for manual approval. No Stage 3 or execution.**
