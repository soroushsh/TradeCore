# Phase 5 Stage 2.1 capacity safety remediation

2026-11-27, Asia/Dubai. **Historical initial remediation checkpoint.** The subsequent independent audit returned REQUEST CHANGES for constructor validation and receipt/version resolution. See `PHASE5_STAGE21_FINAL_REMEDIATION.md` for the targeted follow-up; acceptance requires a new independent audit. Measurements below are historical. Stage 3 and execution remain disabled. This report supersedes the prototype implementation/encoding/resource claims in the historical Stage 2 report.

## Five findings: before and after

| Finding | Audited behavior | Stage 2.1 behavior and regression evidence |
|---|---|---|
| P1 complete resource accounting | A permitted 32,000,000-character scope allocated **867,167,080 bytes** against **591,660,032** and was accepted. Formatting/hash buffers were outside accounting. | The same scope, K=1, safety factors=1 and 70,000,000-byte I/O limits reject as `capacity:estimated-bytes` **before encoding**. Final Release regression measured **1,424 bytes** inside Evaluate, excluding the preconstructed input (earlier run: 1,392; test ceiling: 65,536). Profile metadata, verification and oversized serialization have separate rejection regressions. |
| P1 reservation safety | Restoring the initial certificate reset partial consumption. Independent simulations could each close the original quantity. | Versioned checkpoint + linked seals + atomic journal contract. A 3/12 partial close recovers **3 consumed / 9 remaining**, retaining fees, wallet, deficit, version and receipts. **24 workers: 1 commit / 23 version conflicts. 32 identical requests: 1 commit / 31 identical replays.** Both LONG and SHORT, old-profile retention, rebase and crash points are tested. |
| P2 Unicode/hash integrity | U+D800 and U+D801 assumptions encoded with replacement fallback and aliased hashes. | Throwing UTF-8 encoding, UTF-8 **byte** length prefixes, invariant integer fields. Five lone-surrogate cases reject. Valid replacement character and supplementary Unicode remain distinct; cross-profile/tampering tests reject under en-US/fa-IR. |
| P2 evidence capacity | 13 bytes reserved while the certificate alone required 1,474 bytes. | Rejects `capacity:evidence-record-bytes`. For the updated ordinary K=256 fixture: actual certificate **1,526**, certificate bound **57,759**, checkpoint bound **12,368**, operation bound **94,863**, base bound **165,246**, total reserved **1,398,465 bytes**. Exact derived-bound ±1 cases and actual encoded history/replay checks pass. |
| P2 benchmark coverage | Six cases covered typed arithmetic only; seven samples, no peak process measurement. | Original six cases retained; **eight complete-path cases**, two warmups/nine samples each, raw time/allocation samples and variances. **24 additional cold isolated processes**, three per case, record OS lifetime peak working set and endpoint managed memory. All inputs, commands and CSV evidence are retained. |

Additional review found a growth-notional Rational constructor that preceded operand guarding. Rebase now guards and normalizes that value through the metered engine. Its million-bit input rejects before conversion/GCD work and preserves the old close reservation. No Stage 1 arithmetic semantics, RiskCalculator or MessageBuilder were changed by this remediation.

## Complete bounded operation model

`CapacityOperationBudget` shares cumulative primitive/codec charges across coordinator work. `BoundedCanonical` checks the planned output/bits/work/allocation bounds **before** materializing fields, formatting BigInteger, allocating its buffer, encoding or hashing. SHA-256 consumes the existing bounded byte span; there is no second full UTF-8 payload copy. Returned UTF-16 output is included in codec cost. Individual numeric primitives still charge before each product/division/Euclidean remainder; no approximate fallback exists.

For the supported one-position grammar:

```text
H = 2*K + 857
S = max(H, 256, retained/history component bit bounds + 3)
W = 2*S + 2
GCD remainder allowance = 24*(2*W+1)
primitive allowance = 512 + GCD allowance + 24*3
complete plan = numeric graph + 16 maximum-size codec passes + bounded index allowance
```

Checkpoint validation is part of that graph. A reduction uses at most 11 normalizations; rebase/admission/verification with checkpoint validation uses at most 14. Codec passes are at most five for initialization, four for reduction and nine for rebase. Spare allowance is not permission to add arbitrary future operations. Checked Int64 cost overflow or unsupported byte/bit/counter ranges reject before large work.

Canonical cost explicitly depends on maximum encoded bytes and component bits, with fixed field count <=256. Identifiers have a mandatory configured ASCII byte limit; arbitrary-size metadata is not free work. No profile, operating magnitude, concurrent request count or physical resource guarantee is inferred from synthetic fixtures. Caller-owned already-constructed input allocations are outside the operation measurement; later wire/provider boundaries must enforce limits before constructing them.

### Evidence grammar

The quota covers **only** these offline canonical records: original certificate and initial checkpoint; each command, previous/next version/seal, complete next checkpoint, fee/margin/posted gross/residual receipt; and a replacement certificate in a rebase receipt. It includes length prefixes and fixed headers/hash fields. The spare administrative slot is a reserved allowance, not an implemented administrative operation.

Let `F(n)` include the decimal byte-length prefix and colon. Numeric slots bound sign, decimal digits and framing using the integer upper bound `ceil(bits*30103/100000)`. Constants below bound the enumerated fixed fields, not arbitrary application payloads:

```text
number = F(decimal_digits_upper(S)+2)
identifier = F(configured_identifier_bytes)
certificate = 4096 + 128*number + F(scope_bytes) + F(profile_id_bytes)
checkpoint = 2048 + 24*number + 2*identifier
operation = 4096 + 48*number + 4*identifier + checkpoint + certificate
base = certificate + checkpoint + operation + 256
reserved_evidence = retained_evidence + base + (N+1)*operation
reserved_work = retained_work + (N+2)*complete_operation_work
```

Admission rejects when the configured per-operation quota or total quota is smaller. Each committed reduction charges one operation slot; rebase carries all previous charged work/evidence into its prospective certificate. Duplicate replay charges no lifetime slot, evidence or version. Byte checks compare actual encoded records with the derived bounds. Database rows/indexes, financial ledger/outbox templates and future administrative records are **not certified** by this grammar and require a reviewed extension before integration.

## Atomic consumption and recovery contract

`IReservationJournal` is a persistence abstraction, not a persistent implementation. Its trusted provider must commit checkpoint, certificate, immutable evidence and receipt atomically:

1. Look up `(scope, operationId)` first. Same canonical request hash returns the original receipt; different hash conflicts without mutation.
2. Verify expected version **and previous checkpoint seal**, preventing stale/competing transitions.
3. Validate pinned profile, checkpoint counters/projections/seal, exact reduction/rebase and retained quota.
4. Atomically append the evidence/receipt and publish the next version/certificate/checkpoint. No acknowledgement before the whole transition commits.

The test-only provider uses immutable linked history and persistent ordered receipt indexes, with a single backing-root publication under a shared deterministic lock. Independent worker facades use the same explicit backing authority. It avoids copying the full history on every close. Failure before publication leaves all state unchanged; failure after publication simulates a lost response and retries as replay. Tests cover both points for reductions **and rebases**.

Recovery replays the bounded complete history, validates every certificate, request hash, checkpoint, projection, canonical record and unique operation ID, and compares an independently trusted original envelope and committed head. Truncation, stale heads, altered checkpoints/receipts/evidence, missing historical profiles and duplicate events reject. A hash is an integrity checksum, **not authentication**: accepting an attacker-selected root/head would invalidate this contract. Recovery cannot overwrite an existing committed reservation.

Two separate-process tests write unique bounded temporary images, terminate the writer process, then recover/replay from a second process with independently derived fixture expectations. Before JSON parsing, the test transport requires a byte-for-byte match with its independently regenerated bounded fixture, preventing arbitrary attacker-selected Rational/GCD inputs from entering Stage 1 JSON normalization. A production recovery decoder is not implemented. Images are preserved under `%TEMP%/TradeCoreStage21Results`. This is a deterministic **test transport**, not a production storage provider or proof of power-loss durability. Simulated crash tests are not operating-system kill/disk/fsync/replication tests.

Profiles and codec/engine implementations must remain available for every admitted version. A tighter new profile cannot shrink a historical reservation. Version 2 encoding/cost-model identities intentionally differ from the unpublished Stage 2 prototype; there is no silent v1 reinterpretation or approved production migration. Do not restore a consumed reservation with `RestoreInitial`; that method remains a pure initial simulation factory, while provider initialization refuses overwrite.

## Benchmarks and reproducibility

Package-free `TradeCore.CapacityHarness` references Application only: no API/Infrastructure/secrets/PostgreSQL dependencies. The shared workload performs admission, estimation, certificate serialization, hashing/recomputation, initialization, four partial reductions, rebase, two further partial reductions, full close, image export/recovery and old-profile idempotent replay.

- Realistic cases use explicit synthetic 0.00000035 price, quantity step 1 nominal unit, multiplier 1 and 0.0004 fee rate, for LONG/SHORT. No exchange metadata is invented or fetched.
- Adversarial cases use exact `(2^bits-1)/(2^bits-3)` anchors at 256/512/1024/2048/4096 bits plus 4095-bit SHORT. K=bits+128 explicitly accommodates the rebase denominator and integral entry-notional product. These are arithmetic stress fixtures, not realistic prices or production limits.
- Original six cases retain Fibonacci GCD, rational arithmetic and both-side history coverage at 32/256/512/1024/2048/4096 bits.
- Warm samples use current-thread cumulative allocations, Stopwatch ticks, min/median/max and integer population variances (ticks squared / bytes squared). The legacy seven and complete-path nine sequential same-process observations are **not established statistically independent samples**. Raw complete-path samples are included. The aggregate model compares a conservative 24 full-operation allowances across setup, commit, recovery/export/replay; it is not a per-operation peak-memory measurement.
- Cold measurements use **three fresh processes per complete-path case**. The stopwatch starts **inside managed Main after argument parsing**, excluding OS process creation and preceding CLR startup; it includes subsequent workload/JIT work. `PeakWorkingSet64` is the OS lifetime process working-set high-water mark, including runtime/native pages, **not peak live managed heap**. `GC.GetTotalMemory(false)` is an endpoint, also not a peak. No stronger peak claim is made.

Reproduce from the repository with the pinned SDK and existing restore assets:

```powershell
& tests/TradeCore.CapacityHarness/Measure-Release.ps1
```

The script refuses to overwrite its TRX evidence. It writes warm summaries, raw samples, three-run isolated samples, SDK/runtime information and CPU metadata to a unique temporary directory. Repository evidence: `PHASE5_STAGE21_BENCHMARKS.csv`, `PHASE5_STAGE21_BENCHMARK_SAMPLES.csv`, `PHASE5_STAGE21_ISOLATED_BENCHMARKS.csv`. Original Stage 2 CSV is preserved.

Measurement environment: SDK 10.0.404, runtime 10.0.15, Windows x64; Intel i5-8400 at 2.80GHz, six cores/logical processors; Stopwatch frequency 10,000,000. CPU affinity/power state, background OS activity, tiered JIT/PGO and GC timing are not controlled. Nine warm samples and three cold processes do not establish tails, production throughput, a mathematical CLR allocator bound or worst-case concurrent memory. The conservative model overestimates these measured paths by several orders of magnitude; this is a known utilization limitation, not production calibration. Account-wide admission/physical resource scheduling and a persistent provider remain unverified.

Final saved Release measurements (bytes are decimal bytes; time covers the entire shared workload):

| Case | Warm median us | Warm median allocated bytes | Maximum isolated lifetime working-set bytes (3 runs) |
|---|---:|---:|---:|
| Realistic LONG | 7,984 | 7,660,040 | 31,129,600 |
| Realistic SHORT | 8,063 | 7,677,360 | 31,268,864 |
| Adversarial 256 LONG | 6,456 | 7,369,712 | 31,600,640 |
| Adversarial 512 LONG | 8,946 | 9,020,200 | 29,368,320 |
| Adversarial 1024 LONG | 18,703 | 12,395,432 | 29,179,904 |
| Adversarial 2048 LONG | 22,606 | 19,116,808 | 29,114,368 |
| Adversarial 4096 LONG | 31,886 | 32,519,768 | 28,913,664 |
| Adversarial 4095 SHORT | 50,620 | 32,816,992 | 29,196,288 |

CSV includes all **72 raw warm samples**, time/allocation variances, min/max, exact model/evidence totals and **24 cold process samples**. Timings and GC-dependent allocations can vary on rerun; deterministic hashes, financial results and admission decisions must not.

## Validation and stop

Changed implementation files: `FinancialArithmetic/Capacity/{CapacityProfile,ResourceProof,BoundedArithmetic,CapacityCertificate,CloseReservation,BoundedCanonical,CapacityOperationBudget,ReservationJournal}.cs` in Application. Updated existing test helpers/profile/primitive tests; added `CapacityRemediationTests`, `ReservationJournalTests`, `DeterministicReservationJournal`, `CapacityPathWorkload`, `CapacityPathBenchmarkTests`, `CapacityProcessRecoveryTests`, and the offline CapacityHarness project/measurement script. Solution/test-project references include that package-free harness. Updated status, roadmap, decisions and the historical Stage 2 report notice; new report/three CSVs preserve remediation evidence. The previously authored Stage 2 `Rational.FromMeteredNormalization` change remains unchanged.

Exact permitted validation commands (append TRX logger/results directory to preserve runs):

```powershell
dotnet build TradeCore.sln -c Release --no-restore
dotnet test tests/TradeCore.UnitTests/TradeCore.UnitTests.csproj -c Release --no-build --no-restore
dotnet test tests/TradeCore.IntegrationTests/TradeCore.IntegrationTests.csproj -c Release --no-build --no-restore --filter 'FullyQualifiedName!~PostgresPaperLedgerSchemaTests&FullyQualifiedName!~PaperTestIdentityTests&FullyQualifiedName!~FinancialPrecisionBoundaryTests.PostgreSql&FullyQualifiedName!~FinancialPrecisionBoundaryTests.InstalledTestNumeric'
```

Do not substitute an unfiltered solution test: it would select forbidden connection-opening PostgreSQL cases.

- Full solution Release build: **0 warnings, 0 errors**; Debug full build also passed earlier.
- Final full unit suite: **379 passed, 0 failed, 0 skipped** (335 prior + **44 Stage 2.1 cases**). This includes six original and eight full-path benchmark cases, competing-worker/crash tests and two actual separate-process recovery cases.
- Final permitted integration selection: **24 passed, 0 failed, 5 existing skips**. Those five require separately approved ledger schema/grants. **Nine PostgreSQL connection-opening cases were explicitly excluded. Zero PostgreSQL connections/tests executed.** Offline/SQLite results are not PostgreSQL financial evidence.
- Separate reproducible Release benchmark selection: **14 passed, 0 failed, 0 skipped**, already counted in unit totals. Cold measurements: **24 successful processes**; these are benchmark runs, not 24 additional tests.
- Final TRX/logs and unique restart images retained in `%TEMP%/TradeCoreStage21Results`; no cleanup deletes committed evidence. No packages installed, production integration, SQL/migration, credential/permission change or commit/push.
- RiskCalculator SHA-256 remains `4209764C4FD3DE849E3D68AA6723150934D73D6A8B607F1415B00B261BF74531`; Phase 4 remains unchanged. Browser verification remains DEFERRED.

The initial no-known-bypass assertion was superseded by the independent audit's F1/F2 findings. The follow-up is recorded in `PHASE5_STAGE21_FINAL_REMEDIATION.md`; this historical report does not establish acceptance or production safety. **Request a new independent Stage 2.1 safety audit. Stop for manual approval; no Stage 3, database integration or trading. Phase 5 remains incomplete.**
