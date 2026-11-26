# Phase 5 Stage 2.1 independent safety re-audit

Date: 2026-11-27, Asia/Dubai. **Recommendation: REQUEST CHANGES.** Scope: the isolated arithmetic/capacity implementation and deterministic test provider. This is not production acceptance or authorization to implement fixes, integrate execution, connect to PostgreSQL or start Stage 3.

The original large-identifier allocation and 13-byte evidence counterexamples now reject safely. Unicode encoding is repaired. Atomic shared-store consumption and checkpoint replay are materially improved. Nevertheless, a new public primitive entry point permits resource accounting to fail open, and a controlled competing-worker schedule violates the promised idempotency response contract. Both findings below were reproduced without changing application or repository test code.

## 1. Findings by severity

### F1 — P1: public primitive constructor accepts invalid resource weights

**Location:** [BoundedArithmetic.cs:29](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/BoundedArithmetic.cs:29) stores a raw `CapacityLimits` without validation. Charges at [BoundedArithmetic.cs:56](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/BoundedArithmetic.cs:56) multiply by those weights through [ResourceProof.cs:31](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/ResourceProof.cs:31); the subsequent comparisons only reject totals greater than the configured ceilings. Zero weights produce zero cost; negative weights decrease accumulated cost.

**Independent reproduction:** construct consecutive Fibonacci numbers until the larger is 4096 bits, before the measurement. Use the new public `BoundedArithmetic(CapacityLimits)` constructor with positive 4,096-byte and 4,096-work-unit budgets, ordinary positive bit/GCD/operation limits, but set both safety factors to zero or minus one. Call `Gcd`:

| Factors | Result / remainder steps | Measured allocation | Reported allocation cost | Reported work |
|---|---|---:|---:|---:|
| 0 | GCD=1 / 5,900 | 2,182,472 bytes | 0 | 0 |
| -1 | GCD=1 / 5,900 | 2,182,472 bytes | -49,951,520 | -33,021,611,773 |

Thus the bounded primitive API accepts work that exceeds its stated memory allowance by more than 500 times, while reporting no positive resource use. This is a configuration-validation bypass, not an assertion that the physical allocator must match a logical estimate exactly.

**Scope qualification:** these inputs are correctly rejected by `CapacityProfile` at [CapacityProfile.cs:46](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityProfile.cs:46). The probe does **not** bypass profile-based certificate admission or demonstrate a production trading route. The unsafe path is the public standalone primitive constructor introduced in Stage 2.1; callers cannot rely on its advertised bounded behavior without independently validating limits. The existing primitive tests use this constructor but do not cover invalid factors.

**Required before acceptance:** validate relevant primitive limits at every public construction boundary, or restrict construction to an already validated resource contract. Reject zero/negative factors before arithmetic/trace allocation. Preserve valid tiny primitive budgets without requiring profile hashing, and preserve the existing boundary assertions. Add direct-constructor tests for zero/negative weights and inconsistent/missing limits, including adversarial GCD. Do not fix this by treating zero cost as a valid estimate.

### F2 — P2: receipt lookup and version rejection have a TOCTOU gap

**Location:** [ReservationJournal.cs:112](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/ReservationJournal.cs:112) looks up a receipt; [ReservationJournal.cs:121](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/ReservationJournal.cs:121) independently reads state; [ReservationJournal.cs:125](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/ReservationJournal.cs:125) returns `VersionConflict` before reaching atomic provider replay/CAS.

The provider correctly checks receipts before CAS at [DeterministicReservationJournal.cs:46](E:/Projects/TradeCore/tests/TradeCore.UnitTests/DeterministicReservationJournal.cs:46), but that logic is bypassed by the coordinator's early return. Separate provider locks around `Find` and `Read` do not make their combined decision atomic.

**Independent reproduction with two actual worker threads/facades sharing one provider authority: Command A uses key `concurrent`, expected version 0 and quantity 3.**

1. Pause worker A after its receipt lookup observed no receipt.
2. Worker B submits the same command and commits quantity 3, version 1.
3. Resume A; its state read sees version 1 and it returns `VersionConflict`.
4. A later identical retry returns `Replay` with the committed receipt.

Repeat with A's quantity changed to 4 under the same key: A again returns `VersionConflict`, while its later retry correctly returns `IdempotencyConflict`.

| Request | Concurrent response | Required response once B committed | Persisted test-provider state |
|---|---|---|---|
| Identical key and payload | VersionConflict | Replay with original receipt | One operation; closed quantity 3 |
| Same key, changed payload | VersionConflict | IdempotencyConflict | One operation; closed quantity 3 |

**No duplicate financial consumption was reproduced.** The defect is non-linearizable receipt/version response handling, which can mislead retry logic. The current [32-worker test](E:/Projects/TradeCore/tests/TradeCore.UnitTests/ReservationJournalTests.cs:60) passes under the observed scheduler but does not force this interleaving.

**Required before acceptance:** make receipt/version resolution consistent through an atomic receipt-or-state observation or equivalent receipt-first conflict resolution. Add deterministic barriers around lookup/read/commit for identical and conflicting requests, including partial/full reductions, rebase and recovered state. Preserve the one-commit/identical-receipt assertions; do not weaken them to allow spurious version conflicts for an already committed identical operation.

### F3 — P3: cold timing description overstates the measured interval

[The remediation report:80](E:/Projects/TradeCore/docs/PHASE5_STAGE21_CAPACITY_REMEDIATION.md:80) says cold timed work includes startup/JIT. The stopwatch starts inside managed Main at [Program.cs:12](E:/Projects/TradeCore/tests/TradeCore.CapacityHarness/Program.cs:12), after argument parsing and runtime entry. It includes subsequent workload/JIT work, **not complete OS/CLR process startup**. The OS working-set high-water metric remains a separate process metric.

Also, the legacy benchmark comment calls seven samples independent, while [CapacityBenchmarkTests.cs:64](E:/Projects/TradeCore/tests/TradeCore.UnitTests/CapacityBenchmarkTests.cs:64) performs two warmups and seven sequential samples in the same process. They are repeated observations, not demonstrated statistical independence. Clarify these labels; no unsupported production performance guarantee was found in the report's explicit limitations. This observation is non-blocking by itself.

## 2. Memory, arithmetic and serialization verification

- Reviewed all eight Capacity files, the Stage 1 normalized-ratio internal construction path, existing/new tests and current Git changes. Authoritative capacity arithmetic remains BigInteger/Rational; no CLR decimal/float financial path was found.
- For validated profiles, integer products/division, negative-magnitude conversion and each Euclidean remainder check/charge before their corresponding work. `Normalize` uses the metered Euclid and trusted normalized constructor, and rebase guards the incoming notional before normalization. F1 concerns the separate raw-limits entry point.
- [BoundedCanonical.cs:55](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/BoundedCanonical.cs:55) checks/charges codec requirements before materializing fields, allocating the output buffer, formatting integers, UTF-8 encoding and SHA-256. Integer bit guards precede `ToString`; output length guards precede scanning oversized strings. Hashing consumes the existing bounded span. The returned UTF-16 string is covered by the codec estimate.
- [ResourceProof.cs:33](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/ResourceProof.cs:33) includes metadata-dependent codec/index costs in the complete plan. [CapacityCertificate.cs:100](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityCertificate.cs:100) checks that plan before encoding. Verification recomputes trusted expected facts before structural equality at [CapacityCertificate.cs:186](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/CapacityCertificate.cs:186).
- Reconstructed the previous scenario: K=1, Q=12, integral anchor cost=1, 32,000,000-character ASCII scope, factors=1, I/O limits 70,000,000 and memory budget 591,660,032. The existing regression measured **1,424 bytes**; an independent temporary probe measured **1,400 bytes**. Both returned `capacity:estimated-bytes`, rejected, before encoding. Input construction was excluded from both measurements. The historical **867,167,080** figure was not remeasured against an old binary; the test log's `before` number is a historical literal, not a current measurement.
- Oversized certificate serialization/verification, profile metadata and growth-notional regressions passed. Positive-factor GCD and per-node boundary tests passed. No new profile-based encoding allocation bypass was reproduced; F1 prevents a general claim that every public bounded entry point is fail-closed.

Measured allocation, model cost and process memory are different quantities. `EstimatedBytes` is a conservative logical cumulative cost, not a CLR allocator ceiling or physical reservation. Caller-owned input allocations, runtime/native allocations, persistent history capacity and service-wide concurrent request scheduling are not proved by a per-operation current-thread measurement. The existing report mostly distinguishes these correctly.

## 3. Reservation safety and durability assessment

The shared in-memory provider publishes one immutable root replacement under one lock, after constructing checkpoint/certificate/evidence/receipt updates. Receipt uniqueness, version and previous-seal comparisons prevent a second commit from stale candidates. Existing tests for 24 distinct workers, 32 identical requests, partial/full LONG/SHORT consumption, rebase, corrupt/truncated/stale images, retained profiles and rejected upgrades all passed. These scheduler-based tests do not invalidate F2's forced schedule.

Recovery replays complete bounded history, re-derives transitions and compares the trusted root and committed head; it does not simply restore the original certificate as an unconsumed position. Profile retention and old-profile closes after a rejected tighter upgrade are tested. Unkeyed hashes do not authenticate a replacement root/head; their provenance must come from a trusted provider.

**Production durability: NOT ESTABLISHED.** The test backing is an in-process object/lock, not shared durable storage. Before/after-publication injected exceptions simulate crashes and lost acknowledgements; they are not abrupt process/power-loss tests. Two existing tests really use different writer/reader processes, but the reader first regenerates the complete known fixture and accepts only a matching file before JSON parsing ([Program.cs:13](E:/Projects/TradeCore/tests/TradeCore.CapacityHarness/Program.cs:13), [Program.cs:39](E:/Projects/TradeCore/tests/TradeCore.CapacityHarness/Program.cs:39)). This verifies deterministic fixture transport/deserialization/replay, not a general durable provider, independently persisted trusted head, cross-process locking or multi-host coordination.

The report acknowledges this boundary. A persistent provider, crash-safe head/receipt commit, split-brain prevention, storage failure behavior, engine/profile retention and independent acceptance remain future gates; implementing them is **not authorized by this audit**. No production duplicate-close or durability guarantee follows from the current tests.

## 4. Unicode, hashes and evidence capacity

- Throwing UTF-8 at [BoundedCanonical.cs:13](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/BoundedCanonical.cs:13) rejects malformed UTF-16; five independently probed lone-surrogate cases rejected. ASCII identifiers reject surrogate/homoglyph identifiers before hashing. Valid U+FFFD and supplementary characters remain distinct. Existing en-US/fa-IR determinism, cross-profile and certificate-tampering tests passed.
- Fields use invariant numbers and UTF-8 **byte** length prefixes. An independently written prefix parser decoded 77 certificate fields; hashing the canonical payload with an empty final digest field reproduced the certificate digest. Hashes are checksums, not authentication or authorization tokens. No Unicode encoding alias was reproduced.
- [EvidenceRequirements.Derive:101](E:/Projects/TradeCore/src/TradeCore.Application/FinancialArithmetic/Capacity/BoundedCanonical.cs:101) bounds fixed field counts, sign/digit lengths, headers/prefixes, certificate/checkpoint/operation records and replacement certificates. Admission checks both per-operation and total quota before certificate creation. Retained rebase work/evidence is carried forward; duplicate replay does not consume another lifetime slot.
- The original **13-byte total / 1-byte-per-operation** setup rejects `capacity:evidence-record-bytes`. Independently tested per-operation bounds -1 / exact / +1: **reject / accept / accept**. Existing total-quota ±1, actual encoded-history and oversized-evidence tests passed.
- The repository fixture produced the reported **1,526-byte** certificate, with 57,759 certificate / 12,368 checkpoint / 94,863 operation upper bounds and **1,398,465 reserved bytes**. An independent fixture with shorter identifiers produced 1,519 / 57,752 / 94,856 / 1,398,360 respectively; the difference follows encoded identifier lengths.

These checks establish the supplied **offline canonical grammar**, not all future financial evidence. SQL rows/indexes, ledger/subsidiary journals, outbox envelopes and actual administrative settlement records are excluded. The spare administrative allowance does not prove the size of an unimplemented administrative template. Those contracts must be bounded before integration. No evidence underestimation was reproduced for the implemented canonical grammar.

## 5. Independent benchmark reproduction

Read the benchmark implementations and package-free harness before executing `Measure-Release.ps1` into a new audit directory. **All 14 benchmark cases passed; all 24 isolated-process runs completed**. These are six original arithmetic cases (24 workload rows) plus eight complete-path cases (72 raw warm samples); cold runs are measurements, not 24 additional tests.

The complete shared workload includes fixture setup, admission/resource estimation, certificate creation, canonical output/SHA/verification, journal initialization, four partial reductions, rebase, two further partial reductions, final close, export/recovery and old-profile replay ([CapacityPathWorkload.cs:51](E:/Projects/TradeCore/tests/TradeCore.UnitTests/CapacityPathWorkload.cs:51)). Both directions are represented. Original cases retain adversarial Fibonacci GCD coverage. No real market data or exchange calls occur.

| Complete path | Saved median us | Audit median us | Audit median allocated bytes |
|---|---:|---:|---:|
| Realistic LONG | 7,984 | 6,993 | 7,660,192 |
| Realistic SHORT | 8,063 | 7,289 | 7,678,368 |
| Adversarial 256 LONG | 6,456 | 5,507 | 7,369,720 |
| Adversarial 512 LONG | 8,946 | 9,144 | 9,021,104 |
| Adversarial 1024 LONG | 18,703 | 17,673 | 12,395,384 |
| Adversarial 2048 LONG | 22,606 | 19,307 | 19,119,376 |
| Adversarial 4096 LONG | 31,886 | 27,357 | 32,516,024 |
| Adversarial 4095 SHORT | 50,620 | 52,641 | 32,809,896 |

Independently recomputed min/median/max and integer population variances for time and allocation from **all 72 saved and all 72 audit raw samples** using `floor((n*sum(x²)-sum(x)²)/n²)`. All eight summaries matched in each dataset. Aggregate model bytes/work and canonical evidence sizes matched the saved dataset **8/8**. All sampled measured allocations were below their model totals. The original 24 arithmetic rows also satisfied that inequality; 4096-bit Fibonacci again used **5,900 remainder steps**, with 2,183,160 measured bytes versus 99,903,040 modeled.

All cold groups contained exactly three runs. Observed OS lifetime working-set high-water values ranged **28,938,240–31,408,128 bytes**. This is process residency including runtime/native pages; it is not peak live managed heap, peak committed/private bytes or isolated arithmetic memory. `GC.GetTotalMemory(false)` is an endpoint. Current-thread cumulative allocation does not include allocations on other threads/native code.

**Limitations:** two warmups, nine same-process samples and three cold processes are diagnostic evidence, not tail/throughput confidence bounds or universal worst-case calibration. Legacy arithmetic summaries retain seven samples but no raw-sample variance output. CPU affinity/power state, tiered JIT/PGO, GC and background load are uncontrolled. The 24-operation aggregate model is intentionally very loose, not proof of each allocator site or all supported magnitudes. Oversized identifiers and failure paths are covered by regressions, not these benchmark workloads. There are no production concurrency-pressure, long-history recovery or operating-profile calibration claims established by this run. F3 clarifies the cold interval.

## 6. Missing acceptance cases and remaining gates

Before Stage 2.1 acceptance, add regressions for F1's public raw-limit path and F2's forced lookup/read race, without weakening existing assertions. Additional boundary coverage should include independently specified golden resource/evidence vectors, accepted near-limit identifiers/Unicode byte sizes, every hashed profile field, consumption at exact resource limits, and failure interleavings during rebase/recovery. The current suite is useful but its all-pass result does not prove those absent cases.

Production gates remain separate: a verified persistent provider and trusted root/head, bounded decoder for arbitrary persisted input, account-wide reservation/resource scheduling, calibrated operating profiles, complete financial/admin/outbox evidence, provider mappings and actual PostgreSQL transaction/rollback/concurrency tests. No database test, grant, migration or integration is approved here. The unchanged physical-availability premise cannot be replaced by synthetic test limits.

## 7. Executed checks, evidence and stop

- Full solution Release build: **0 warnings / 0 errors**.
- Full unit suite: **379 passed / 0 failed / 0 skipped**. The two separate-process fixture recovery cases passed. No repository tests were added or changed.
- Separate Release benchmark selection: **14 passed / 0 failed / 0 skipped**, already part of the 379; **24 successful isolated-process measurements**.
- Temporary independent probes reproduced F1 (two invalid-weight cases), F2 (two controlled two-worker schedules), old memory/evidence rejection, three evidence boundaries, five Unicode rejections, canonical digest and independent CSV statistics. Probe completion indicates successful reproduction/checks, **not passing acceptance for F1/F2**.
- Integration suite was **not rerun** in this audit; earlier 24-pass/5-skip/9-exclusion results are historical. **Zero PostgreSQL connections/tests**. No database, migrations, roles/grants, credentials/security configuration, execution or Phase 4 changes.
- Baseline: commit `9fb2c2b`, including pre-existing uncommitted/untracked Stage 2/2.1 work. SHA-256 snapshot of 181 existing repository files showed **zero changes before writing this audit/status**. Untracked implementation/tests were inspected; ordinary tracked `git diff` alone would omit them. RiskCalculator hash remains `4209764C4FD3DE849E3D68AA6723150934D73D6A8B607F1415B00B261BF74531`.

Preserved local evidence: `C:/Users/Tarahan/AppData/Local/Temp/TradeCoreStage21IndependentAudit-1a0a2a5db28c4fb4bd55b2c39e26c53b`. It contains `before.csv`, `audit-unit.trx`, package-free `Probe` source with empty package sources, `probe-results-complete.txt`, and benchmark TRX/CSV/runtime/CPU evidence. Existing benchmark CSVs and restart evidence were not overwritten or deleted. No package installation, commits or pushes.

Reproduce the existing checks from the repository with `dotnet build TradeCore.sln -c Release --no-restore`, the unit project's `dotnet test -c Release --no-build --no-restore`, and `tests/TradeCore.CapacityHarness/Measure-Release.ps1` with a fresh output directory. The temporary probe runs through its `Probe.csproj` with `-c Release --no-restore`. Do not run unfiltered solution/integration tests under this no-PostgreSQL authorization.

**Stop for manual review and approval. Recommendation remains REQUEST CHANGES for F1/F2.** No remediation was implemented by this audit. Production durability is unverified, Phase 5 is incomplete, and Stage 3/trading remain disabled.
