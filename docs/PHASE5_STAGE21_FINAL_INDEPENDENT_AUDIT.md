# Phase 5 Stage 2.1 final independent safety acceptance audit

2026-11-27, Asia/Dubai. **Recommendation: APPROVE for isolated offline Stage 2.1 only.** No unresolved P1/P2 finding was identified within that scope. This is not production approval, Phase 5 completion, or authorization for Stage 3, persistence, database access or trading. Stop for manual approval.

## Findings by severity

| Audited finding | Result | Independently verified evidence |
|---|---|---|
| F1, previously P1: public raw limits | **Resolved** | Both public constructors validate; all 18 limit fields reject zero/negative values; invalid-factor 4096-bit GCD attempts cannot construct a context; exact positive-budget boundaries hold. |
| F2, previously P2: receipt/state TOCTOU | **Resolved** | Atomic snapshot under publication lock; receipt-first CAS handles later commits. Exact original two-worker schedule and 96 additional forced schedules produce correct replay/conflict results and one consumption. |
| F3, previously P3: measurement wording | **Resolved** | Managed-Main timing, sequential observations and OS working-set distinctions now agree with implementation. All 14 benchmarks and 24 isolated processes reproduced. |
| New P1/P2 within audited scope | **None identified** | Source/API review, independent probes, existing/new tests and benchmark evidence described below. |

The conclusion is based on fresh source inspection and separately written probes, not the remediation report's assertions. The probe uses different profiles/anchors and its own numeric oracle, canonical-field parser and CSV statistics. The repository deterministic provider is linked as the **system under test**, not as the expected-result oracle. Historical reports and results remain unchanged.

## 1. F1 construction and logical-budget proof

Reviewed [BoundedArithmetic.cs:27](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/BoundedArithmetic.cs:27), [CapacityProfile.cs:19](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityProfile.cs:19), and [profile construction:52](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityProfile.cs:52).

- Reflection independently confirmed a sealed class with exactly two public constructors, taking CapacityLimits or CapacityProfile, and no public static factory returning a BoundedArithmetic. The profile constructor delegates to the limits constructor; the internal shared-budget constructor delegates through that same path. No normal public construction bypass was found. Full-trust reflection/uninitialized-object fabrication is outside this API contract.
- Null checks and shared scalar/bit-length validation occur before `trace = []`. All counters, byte quotas, safety factors and aggregate quotas must be positive; component widths cannot exceed IntegerBits; RecoveryOperations must fit its explicit Int32 bound; lifetime/evidence magnitudes must fit IntegerBits. Validation does no GCD, formatting, hashing or variable-size buffer allocation. CLR object/exception overhead still exists when construction fails.
- Tiny primitive-only budgets do not require profile hashing or a whole-operation arena. The zero-add node accepts **256 modeled bytes / 1 work unit / 1 operation**; a one-bit add accepts **288 / 2 / 1**. A positive allowance below a node's requirement permits construction and rejects that node before work.
- At [Charge:58](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/BoundedArithmetic.cs:58), positive factors make each executed node's cost positive. Checked additions and all caps are checked before publishing usage/trace and performing the primitive. Inductively, successful single-context charges cannot exceed the configured logical counters. Checked overflow fails before the primitive; it is not a negative/zero-cost fallback.
- [Gcd:114](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/BoundedArithmetic.cs:114) checks operands and charges each Euclidean remainder before `%`. Negative magnitude conversion is charged before allocation. This proof concerns the single-use context and its logical model, not arbitrary concurrent use of one mutable context or a physical CLR memory reservation.

Independent reproduction constructs consecutive Fibonacci operands until the larger has 4096 bits, outside the allocation interval. With byte/work allowances 4,096 and factor pairs `(0,0), (-1,-1), (0,2), (2,0), (-1,2), (2,-1)`, **all six throw ArgumentException before a context is returned or GCD runs**. Measured rejection allocation: **552 bytes each**. With valid factors, the same small allowance rejects before the first remainder; operation/step/trace counts stay zero.

An independent Euclidean loop, without ResourceProof, summed `factor*(256+32*ceil(bits/8))` and `factor*(1+bits²)` at each remainder: **5,900 steps, 99,903,040 modeled bytes, 66,043,223,546 work units** at factors 2. These exactly match the engine. Twelve separate -1/exact/+1 checks for bytes, work, GCD steps and operations reject/accept/accept and never report usage above a cap. Both null overloads, all 18 zero/negative limits through raw and profile constructors, six inconsistent/oversized configurations and minimum nodes also passed independent probes.

The old 2,182,472-byte invalid-weight allocation remains a historical pre-fix measurement, not a current allocation. An accepted 4096-bit positive-factor benchmark currently allocates 2,183,160 actual bytes against 99,903,040 modeled bytes. Actual allocation and logical cost are different quantities.

## 2. F2 linearizability and independent schedules

[ReservationJournal.cs:74](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/ReservationJournal.cs:74) requires atomic Resolve, with no separate-read default implementation. The coordinator uses it at [line 117](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/ReservationJournal.cs:117); it no longer combines independent Find and Read observations.

The only provider is test-only. [Resolve:41](E:/Projects/TradeCore/tests/TradeCore.UnitTests/DeterministicReservationJournal.cs:41) obtains the checkpoint/certificate and receipt from one immutable entry under `backing.Gate`. [TryCommit:49](E:/Projects/TradeCore/tests/TradeCore.UnitTests/DeterministicReservationJournal.cs:49) holds that same gate, checks the receipt/hash **before** version/seal CAS, builds the complete replacement, then publishes one root at [line 70](E:/Projects/TradeCore/tests/TradeCore.UnitTests/DeterministicReservationJournal.cs:70). Exceptions before publication leave the old root intact; an exception after publication leaves the complete receipt and state available.

Linearization argument under this provider contract:

1. A commit before Resolve is observed with its receipt and matching state. Matching hash returns Replay/original receipt; changed hash returns IdempotencyConflict before version rejection.
2. If Resolve precedes the competing commit, A retains a coherent immutable old snapshot. The provider's receipt-first TryCommit resolves B's subsequent commit before checking A's stale version. Only one candidate can publish the transition.
3. VersionConflict can linearize at an absent-receipt stale snapshot, or at CAS when the candidate is stale and no receipt exists. No result combines an earlier absent receipt with a later checkpoint.

The new Resolution allocation is fixed-size and follows the existing prepaid bounded index allowance. No retry loop, extra codec pass, certificate-format change or mutable-state alias was introduced. Only one backing gate is acquired by these paths. Barrier waits in tests occur **outside** the provider lock; no deadlock was observed or lock-order cycle found in this implementation.

Independent exact original reproduction:

1. Q=12, cost=17, expected version=0, key=`concurrent`; A observes no receipt and waits on a two-phase Barrier.
2. Independent worker B commits quantity=3, then releases A. No sleeps determine the ordering.
3. A resolves the now-committed receipt/state. Identical A returns **Replay and the same receipt object**. A quantity=4 returns **IdempotencyConflict**.
4. In both cases: **one operation / closed quantity 3**, no duplicate receipt/consumption. The pre-fix premature VersionConflict was not reproduced.

Additional independent matrix: **96 schedules** = partial/full/rebase × LONG/SHORT × current/recovered state × commit before/after authoritative snapshot × identical/changed payload × acknowledged/lost acknowledgement. Each uses two independent worker facades over one provider authority. Each performs 40 further retries, verifies one new transition and unchanged state/quotas, old-profile replay, genuine stale-new-key VersionConflict, eight non-key field mutations returning IdempotencyConflict, recovered receipts and stale-head rejection. Independent signed-floor PNL/fee/wallet conservation checks cover both reduction directions. All passed.

Replay guarantees here concern bounded supported commands and a trusted provider. Unknown profiles, malformed identifiers, unsupported-size payloads or invalid new operations may fail closed as Rejected before idempotency classification. This does not authorize malformed input, suppress capacity checks or establish an arbitrary-input network API.

## 3. Regression review and prior counterexamples

Reviewed the two new test files, existing arithmetic/profile/admission/recovery/journal tests, provider and harness. The **90 cases are meaningful branch/scenario cases**, not 90 statistically independent observations:

- [BoundedArithmeticConstructionTests.cs:10](E:/Projects/TradeCore/tests/TradeCore.UnitTests/BoundedArithmeticConstructionTests.cs:10): **36 cases**. Covers null overloads, every explicit limit at zero/negative values, inconsistent widths/recovery, aggregate magnitude, six invalid-factor Fibonacci cases, valid-factor early rejection, minimum budgets and exact node boundaries. The new independent GCD sum avoids relying on the implementation's own reference usage for cost expectations.
- [ReservationResolutionTests.cs:21](E:/Projects/TradeCore/tests/TradeCore.UnitTests/ReservationResolutionTests.cs:21): **48 barrier cases**, both snapshot sides and both directions. [Its gate:170](E:/Projects/TradeCore/tests/TradeCore.UnitTests/ReservationResolutionTests.cs:170) does an observational absent-receipt probe before the new atomic Resolve, or captures an old atomic snapshot before B's commit. This accurately tests both relevant orderings; it does not secretly reconstruct a non-atomic authoritative read.
- [Lost acknowledgement:82](E:/Projects/TradeCore/tests/TradeCore.UnitTests/ReservationResolutionTests.cs:82): **6 cases** for partial/full/rebase and recovery. These repository cases use LONG; the independent 96-case matrix additionally exercises SHORT lost acknowledgements.
- Existing worker assertions still demand one commit and exact receipt equality. [The corrupt-state adapter:212](E:/Projects/TradeCore/tests/TradeCore.UnitTests/ReservationJournalTests.cs:212) now corrupts Resolve as well as Read, retaining rejection-before-commit assertions. No weakened assertion was found.

Prior counterexamples still fail safely:

- Independent reconstruction of the 32,000,000-character scope, K=1 and 591,660,032-byte budget: rejects `capacity:estimated-bytes` before encoding, **1,424 measured bytes**, excluding input construction. The old 867,167,080 figure is historical, not remeasured against an old binary.
- Independent 13-byte evidence quota: rejected. Existing per-record and total evidence boundary tests pass.
- Five malformed-surrogate vectors: independently rejected. Culture hashes match under en-US/fa-IR; tampered digest/envelope and missing/wrong profile reject. An independently written byte-prefix parser decoded **77 certificate fields** and SHA-256 of the payload with an empty final digest field reproduced the digest.
- [BoundedCanonical.cs:52](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/BoundedCanonical.cs:52) still charges before field materialization, buffer allocation, BigInteger formatting, UTF-8 and hashing. [Verification:186](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityCertificate.cs:186) preflights trusted expected facts before structural comparison. No new variable-size precheck allocation path was identified in the remediation.
- [Recovery:242](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/ReservationJournal.cs:242) replays complete bounded history, validates transitions/evidence/receipts and checks the trusted head. Retained profiles and failed-growth preservation remain tested. The internal normalized Rational constructor is used only after metered normalization; no authoritative System.Decimal/floating-point path was found.

Further coverage could include systematic combinations of all configuration maxima, broader identifier/evidence boundary fuzzing and long-history saturation. Those are coverage limitations, not reproduced P1/P2 failures. Persistent-provider failure modes and cross-process resource authority have no implementation to accept in this scope.

## 4. F3 benchmark verification

Reviewed [CapacityBenchmarkTests.cs:63](E:/Projects/TradeCore/tests/TradeCore.UnitTests/CapacityBenchmarkTests.cs:63), [CapacityPathBenchmarkTests.cs:20](E:/Projects/TradeCore/tests/TradeCore.UnitTests/CapacityPathBenchmarkTests.cs:20), the complete shared workload, measurement script and [managed Main:12](E:/Projects/TradeCore/tests/TradeCore.CapacityHarness/Program.cs:12).

- Cold timing begins inside managed Main after argument parsing and ends before process-metric reporting. It excludes OS process creation/preceding CLR startup; subsequent workload/JIT is included. Current descriptions are accurate.
- Legacy seven and full-path nine observations are sequential in the same process after two warmups. Current comments/reports do not claim statistical independence.
- [Program.cs:65](E:/Projects/TradeCore/tests/TradeCore.CapacityHarness/Program.cs:65) reports OS lifetime working-set high-water through the sample point and endpoint managed memory. Neither is peak live managed heap. Current-thread allocation excludes other-thread/native allocation. The documentation now maintains these distinctions.
- The workload covers fixture/profile setup, estimation/admission, certificate creation, formatting/serialization/SHA/verification, partial consumption, rebase, full close, export/recovery and old-profile replay. Both directions and adversarial GCD/ratio inputs are represented. The aggregate model is 24 full-operation allowances, not a per-operation peak.

**All 14 Release benchmark cases reproduced**: six arithmetic cases / 24 workload rows and eight complete paths / 72 raw observations. **All 24 isolated processes completed**, three per complete path. A separate C# checker recomputed min/median/max and integer population variance `floor((n*sum(x²)-sum(x)²)/n²)` from all 72 saved and all 72 audit observations; all eight summaries matched in each dataset. Model/work/evidence totals match saved evidence **8/8**. Every warm allocation and all 24 legacy rows were below their model totals.

| Complete path | Saved median us | Audit median us | Audit median allocated bytes |
|---|---:|---:|---:|
| Realistic LONG | 10,400 | 9,268 | 7,660,176 |
| Realistic SHORT | 11,285 | 11,002 | 7,676,704 |
| Adversarial 256 LONG | 9,083 | 8,315 | 7,370,040 |
| Adversarial 512 LONG | 13,703 | 13,182 | 9,022,016 |
| Adversarial 1024 LONG | 19,017 | 18,797 | 12,400,144 |
| Adversarial 2048 LONG | 22,339 | 20,443 | 19,116,880 |
| Adversarial 4096 LONG | 35,838 | 34,981 | 32,519,224 |
| Adversarial 4095 SHORT | 67,526 | 74,771 | 32,820,136 |

Audit cold intervals: **91,868–154,020 us**. OS working-set high-water: **28,876,800–31,395,840 bytes**. Existing saved CSVs were not overwritten. Same host/runtime inputs reproduce deterministic results, not identical timings/GC allocation. Limited repetitions, uncontrolled scheduling/power/tiered JIT/PGO/GC, loose aggregate models and no peak-live-heap or concurrency-pressure measurements prevent production throughput/tail/physical-memory claims. No unsupported production-performance claim remains in the current descriptions.

## 5. Executed tests, scope and evidence

| Actual audit execution | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Full solution Release build | 0 warnings / 0 errors | 0 | — |
| Full unit suite | **469** | **0** | **0** |
| Capacity cases within that suite | **188** | **0** | **0** |
| New targeted regressions within that suite | **90** | **0** | **0** |
| Separate Release benchmark selection | **14** | **0** | **0** |
| Isolated-process measurements, not tests | **24 completed** | **0** | **0** |

Counts overlap; do not add subsets to 469. Separate temporary probe checks include the two original TOCTOU schedules, 96 additional forced schedules and the arithmetic/configuration/hash/statistics checks above; they are not additional xUnit test counts. Integration project was not run. **Zero PostgreSQL tests/connections**; no offline result is PostgreSQL financial evidence.

Evidence: `C:/Users/Tarahan/AppData/Local/Temp/TradeCoreStage21FinalAudit-d13a518d6739476d84048e598c313180` contains `before.csv`, Release build log, `audit-unit.trx`, benchmark TRX/CSV/SDK/CPU data, package-free `Probe` source, `independent-probes-final.txt` and `independent-benchmark-check.txt`. The probe restores with empty package sources and references the built Application/Domain assemblies; no package installation or database dependency is introduced.

Reproduce from the repository using existing restore assets:

```powershell
dotnet build TradeCore.sln -c Release --no-restore
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c Release --no-build --no-restore
& tests/TradeCore.CapacityHarness/Measure-Release.ps1 # choose fresh output directory
```

The retained probe runs with `dotnet run --project <evidence>/Probe/Probe.csproj -c Release --no-restore`. Its independent CSV checker uses the same command plus `-- bench E:/Projects/TradeCore/docs <evidence>/benchmarks`. Do not run unfiltered solution/integration tests under this authorization.

Git baseline: `9fb2c2b` plus pre-existing uncommitted/untracked Stage 2/2.1 work. Inspected both tracked diff and untracked source/test/harness files. SHA-256 snapshot of **188 files** showed **zero modifications during inspection/build/probes/benchmarks**, before the four authorized documentation deliverables. RiskCalculator hash remains `4209764C4FD3DE849E3D68AA6723150934D73D6A8B607F1415B00B261BF74531`; Phase 4, existing SQL/migrations, credentials and security configuration remain unchanged. No application/test changes, commits or pushes.

## 6. Verified, simulated and unverified properties

| Category | Assessment |
|---|---|
| Verified within offline implementation | Constructor guards; positive logical node accounting; exact GCD boundaries; deterministic canonical/hash behavior; provider snapshot/CAS linearizability under one shared authority; idempotent receipts; unchanged consumed state on retries; deterministic bounded replay; current benchmark labels/statistics. |
| Simulated / limited evidence | In-memory reservation consumption, injected pre-/post-publication faults and lost acknowledgements; trusted-root/head recovery. Two existing tests use genuinely separate processes for known-fixture file round trips, but the reader regenerates/compares the fixture before decoding. These do not prove a general durable provider. |
| Unverified production properties | Persistent atomic state/receipt/head storage, power-loss/filesystem/storage failure behavior, multi-process/multi-host fencing and failover, arbitrary-input recovery decoder, durable profile/engine retention, account-wide physical resource scheduling, calibrated production profiles, future financial/admin/outbox evidence, EF/Npgsql mapping and PostgreSQL financial/concurrency/rollback acceptance. |

The core is not a network authentication/ownership boundary or financial posting service. Hashes are integrity checks, not authority; trusted head/root provenance remains external. Public mutable arithmetic contexts are for single-use operation contexts, not shared concurrent workers. New admission cannot be called a physical reservation merely because its logical certificate fits.

**All six requested acceptance criteria are satisfied for the isolated Stage 2.1 scope: APPROVE.** Production durability remains NOT ESTABLISHED, Phase 2 browser verification stays DEFERRED, the database permission freeze remains active, and Phase 5 remains incomplete. **Stop and wait for manual approval; no Stage 3, database work, execution or trading.**
