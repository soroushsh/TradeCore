# Protected dependency retention independent acceptance review

Mission: **TC-PHASE5-3B1-PROTECTED-DEPENDENCY-INDEPENDENT-REVIEW-01**  
Date: **2026-12-03, Asia/Dubai**  
Verdict: **REQUEST CHANGES**

This verdict applies to `ProtectedDependencyRetention.cs` SHA-256 **6291D19C3CA0A5EE8E29F6C7FCC7E62154E9123FCED28D8EDC5317C8F6E7F715** and the accompanying exact validated source. The implementation is not independently accepted. No source, tests, original evidence, Git index or commit was changed by this review. New diagnostic scripts/results are separate review evidence. Documentation changes are additive. **STOP after review. Stage 3B.2 remains unopened.**

## 1. Findings

### R1 — P2: public preparation can omit the mandatory capture debit

`ProtectedDependencyEvaluator.Evaluate`, line 217, initializes the meter with `spent ?? facts.CaptureWork`. `EntryLifecyclePlan.Prepare`, lines 99–106, exposes the supplied seed through its public `dependencyWork` parameter. Supplying `new ProtectedDependencyWork()` therefore discards the mandatory capture charge for a new operation. The private plan constructor does not prevent this: public preparation creates the valid plan. `OfflineReservationTransaction.StageEntryCore`, lines 303–310, trusts that plan's recorded work as the stage seed. Stage and commit recompute business state, but never establish that the initial capture debit was imported. No reflection-based mutation or forged plan is necessary.

An independent probe used the existing compiled fixture to construct identical valid synthetic facts and called the public preparation method with the default seed and with an explicit zero seed. Reflection only accessed the existing private fixture/test caller; it did not alter a plan, evaluator, assembly or original file. Each trial used fresh in-memory backing. The same results reproduce in both configurations:

| Opaque context | Mandatory capture units | Default-seed commit | Explicit-zero-seed commit | Recorded zero-seeded final work | Final work including omitted capture |
|---:|---:|---|---|---:|---:|
| 5,500 bytes | 13,202 | succeeds at 94,095 | succeeds | 80,893 | 94,095 |
| 6,000 bytes | 14,202 | aborts | **succeeds** | 86,893 | **101,095** |
| 6,500 bytes | 15,202 | aborts | **succeeds** | 92,893 | **108,095** |
| 7,000 bytes | 16,202 | aborts | **succeeds** | 98,893 | **115,095** |

This violates O05/PDR-W1's single monotonically spent preparation/stage/commit allowance of 100,000 units. The successful over-budget commits publish retention metadata and a lifecycle receipt. This is a bounded-work acceptance defect; these probes do not demonstrate consumption, protected release, availability inflation or production exposure.

Required remediation, under separate authorization: make initial capture charging unavoidable for every externally prepared new plan; restrict continuation seeds to an authoritative internal lifecycle or otherwise validate their provenance. Stage must not accept a lower initial debit merely because public preparation supplied it. Preserve legitimate continuation/replay behavior. Add regression coverage for explicit zero/reduced seeds through public preparation and actual stage/commit, including the 6,000–7,000-byte cases and unchanged backing on rejection. Rerun focused/full Debug and Release, O05 checks and exact source/binary/evidence verification after any correction.

Reproduction: [probe script](../bin/ProtectedDependencyIndependentReview01-20261203/probe-work-seed.ps1), [Debug results](../bin/ProtectedDependencyIndependentReview01-20261203/work-seed-probe-Debug.json), [Release results](../bin/ProtectedDependencyIndependentReview01-20261203/work-seed-probe-Release.json). The current 66 cases test negative seeds, exact debits, shared stage/commit increments and exhaustion; they do not test omission of capture with a valid zero seed.

### R2 — P2 acceptance-evidence limitation: allocation failure remains unexplained

The original raw `current-complete-debug.trx` contains exactly one failure: `ExactProviderResourceTests.TightArenaRejectsBeforeTheDriverDecodeIsCalled`, line 241, **99,528 > 16,384 bytes**. Its process exited 1. This failure is real and is not superseded as an event by later passes. The source is unchanged relative to the preceding checkpoint.

The measured interval includes delegate creation, `Assert.Throws<CapacityExceededException>`, the reader call, exception creation/throw/catch and assertion-framework handling. It is not a measurement of native decoding alone. The code calls `BeforeNativeRead()` before `inner.GetFieldValue<BigInteger>()`; the deliberately tight logical arena rejects the prepaid full-range decode cost. The test asserts `trap.Decodes == 0` **before** the failing allocation assertion, so the historical failure still demonstrates that the driver decoder was not entered. The failure concerns physical managed allocation on the rejection path, not financial arithmetic or a driver decode bypass.

Independent observations without source/test edits:

| Observation | Result |
|---|---|
| Fresh complete Debug | 1,731 passed; target measured 1,152 bytes; decodes 0 |
| Fresh complete Release | 1,731 passed; target measured 1,184 bytes; decodes 0 |
| Two additional fresh-process isolated Debug runs | each 1 passed; decodes 0 |
| 32 direct invocations of compiled Debug test in one diagnostic process | all passed; each 1,152 bytes; decodes 0 |
| 32 direct invocations of compiled Release test in a separate process | all passed; each 1,184 bytes; decodes 0 |

**Cause determination:** the retained failed run contains no allocation stacks/event trace or controlled environment comparison capable of attributing the extra 98,376 bytes relative to the 1,152-byte passing observation. The precise historical cause is **not established**. Cold runtime/JIT/type loading/assertion initialization are hypotheses, not a proven diagnosis. The direct-run probe's first invocation also passed, so it does not establish a general first-call explanation. Current-thread measurement does not justify blaming allocations on another test's thread.

**Determinism determination:** the same-source evidence demonstrates run-to-run variability; a universal deterministic 16,384-byte ceiling is not established, and the historical counterexample prevents claiming it. Logical prepayment/decoder exclusion and PDR-W1 are separate from physical allocator guarantees. Passing repetitions do not repair or explain the original failure.

Before relying on this assertion as a deterministic acceptance gate, obtain an attributable reproduction/allocation trace and a controlled cold/warm measurement policy, or explicitly resolve its empirical scope in a separately authorized validation decision. Do not silently relax the threshold, suppress the failed result, change filters on the final complete suite or claim a root cause from these repeats. No such correction was performed here. R1 independently requires the verdict even if this historical allocation issue is later dispositioned.

Evidence: [raw verification](../bin/ProtectedDependencyIndependentReview01-20261203/raw-runtime-verification.json), [fresh allocation TRX outputs](../bin/ProtectedDependencyIndependentReview01-20261203/review-allocation-trx.json), [direct Debug observations](../bin/ProtectedDependencyIndependentReview01-20261203/allocation-direct-Debug.json), [direct Release observations](../bin/ProtectedDependencyIndependentReview01-20261203/allocation-direct-Release.json).

### R3 — traceability clarification, no financial defect asserted

The historical T013 table says “Reject incomplete authority.” Its runtime actually publishes **Hold** for incomplete/absent dependency facts and rejects malformed/oversized request envelopes. This rejects the evidence as financial authority, but does not assert `EntryLifecycleStatus.Rejected` for valid missing facts. The owner authorization expressly permits conservative Hold/Reject for missing/incomplete evidence. This review records the actual behavior; it does not infer a new requirement to reject every missing-facts command. Earlier table wording must not be used as evidence that these Hold paths returned Reject.

## 2. Actual contribution history and eligibility

Git HEAD is not an authorship record for this uncommitted slice: the new evaluator/tests are untracked, and relevant extension files contain incoming uncommitted work. `git log --all -- <new evaluator> <new tests>` contains no commits for those files. Shared historical commit attribution to `soroushgp` does not identify which local agent wrote this increment.

The actual accessible implementation chat **“Remediate dependency contract docs”**, `01a232f5-5f63-7871-b076-5fe6dfbc02ad`, contains completed turn `01a2330b-c678-7542-ba68-db428a9e0b39` with recorded changes to all four scoped source/test files. Its later turn `01a23baa-f442-7fa2-9d94-6fe8608c8f9f` records the authorized null-flow patch to the evaluator and final validation/evidence creation. These are positive file-change records, not an inference from role labels. The original contract identifies design chat `01a232bf-1095-7590-a03c-006e5379a534`; no claim is made to have exhaustively retrieved that chat's full history.

This review chat **“Review TC Phase 5 protected deps”**, `01a23bc0-7664-7b03-a87c-72521ef9c7ab`, was created for this review and has one active review turn, `01a23bc0-8cf8-7a21-9ddf-33ab78ddaa31`, with no preceding scoped implementation contribution in its accessible history. Its work is inspection, independent probes and additive review documentation. The observed contributor is ineligible to independently accept their authored increment; this reviewer is eligible on the available scoped contribution records. This is a same-team independent review, not external-team independence or a claim that different chat IDs alone prove eligibility. Agent identity across inaccessible conversations/human account attribution cannot be independently certified. [Retained contribution records](../bin/ProtectedDependencyIndependentReview01-20261203/contribution-history.json).

## 3. Exact source and changed-file inspection

All 294 files in the validated final project manifest matched actual entry bytes. All 189 entries in the validated source manifest matched. The four changed source/test files for the retention slice were inspected in full, including the two extension-file diffs against preserved incoming copies:

| File | Validated SHA-256 |
|---|---|
| `ProtectedDependencyRetention.cs` | `6291D19C3CA0A5EE8E29F6C7FCC7E62154E9123FCED28D8EDC5317C8F6E7F715` |
| `EntryCancellationConformance.cs` | `0F7C0C5D9A3321E9117B9F0A5E43BE52B682CD100F88D51DEEB5411BD92BA7EC` |
| `OfflineReservationTransaction.cs` | `7E45210D38CFC56B0074D87FA2EAFD2C721D6484576175DA04F60ECCB09118FB` |
| `ProtectedDependencyRetentionTests.cs` | `B54A2AC0276780815CF63E5EA8719C6F58AFE3A81F4A3A8F01175FAA7A5BBDF7` |

The slice comparison identifies exactly these four source/test files plus eight documentation paths. Broader incoming untracked entry/profile implementations are preserved accepted baseline context, not newly authored retention changes. Their fingerprints were verified; no wholesale reacceptance of prior milestones follows.

The final null-flow delta preserves the receipt guard first, replaces the prior epoch `m.Check` with the same one-check `m.Fixed` debit followed by a direct null guard, preserves short-circuit rejection/work exhaustion and uses the proven non-null epoch local for profile accesses. The recorded Debug/Release build logs each show zero warnings/errors and no CS8602. No fresh build was run by this reviewer; the executed existing binaries were independently tied to current source/PDB checksums.

## 4. Approved O01–O05, finance and caller review

The original owner attachment `60cd879d-7c80-45a2-95de-b44071a11b89/Pasted text.txt` was read directly. Its approvals apply only to this offline slice.

| Decision | Independent inspection |
|---|---|
| O01 | Detached private arrays/canonical bytes, immutable record values, bounded closed-set membership, original owned order/generation/admission/domain/profile, dependency version/head and UTC observations. Missing/incomplete facts Hold; malformed/foreign/stale/conflicting content rejects. Outcomes only Retain/Hold/Reject/OriginalReplay. No production authentication claim. |
| O02 | Dependency plan clones metadata with an empty financial-effects list. No release vector/capability, consumption or generated ConfirmedFlat; new staging does not set ConfirmedEntryRemainder. All-terminal still retains every P unit. |
| O03 | Requested change/vector rejects; Grow and ReplaceEpoch negative cases remain unsupported. T060 is not evidence of successful replacement or CAS. |
| O04 | Unique node/bucket IDs, nonnegative exact supplied buckets, forward owned DAG links and exact sum to remaining resources. No economic derivation/proportions/netting. Parent lifetime risk derives from retained original admission receipts, including omitted active projection rows. |
| O05 | Inclusive constants 32/64/128/65,536/256/100,000, bounded capture, strict UTF-8 and original numeric bits, combined prospective history count, byte envelope and shared stage/commit counters are present. Existing boundary cases and recorded 124 checks/configuration pass, but **R1 defeats the mandatory cumulative work limit via public preparation**. O05 is not accepted. |

Exact grant conservation is checked independently in margin, risk, logical and protected-close dimensions using native BigInteger values, including the 10^80 fixture. All 428 extracted final validation traces across 264 result occurrences (66 distinct runtime IDs over four runs) satisfy `Granted = Consumed + Released + Remaining`, nonnegative backing values and protected consumed/released zero. The test fixture also asserts exact supplied attribution and resource/account availability preservation; arithmetic trace verification alone would not prove coverage of every executable path, as R1 demonstrates.

Replay checks ownership/fence before returning a stored receipt, compares full request/dependency canonical content, and bypasses later registry lookup for known original replay. Namespace collisions reject. Plans recompute under the same gate at stage and commit; dependency content comparisons detect unchanged-version tampering. Account version CAS serializes competing publication, writer fence is rechecked, and changed dependency observations require a staged lifecycle receipt. Exceptions/reentry/exhaustion make the composite rollback-only; detached dictionaries allocate before final publication, final fence/version are rechecked, and no callback runs between backing assignments. These are trusted in-memory test semantics, not durable/production atomicity.

## 5. All 47 mappings and 66 runtime cases

The contract's 90 unique scenario rows are byte-for-byte unchanged relative to the retained preimplementation contract. The exact selected set has 47 IDs. Each mapped GUID, name, method and outcome was checked against all four successful final raw TRXs, not merely the mapping summary. T080 maps to its base case plus 19 variants; the other 46 IDs each map to one case. There are 66 unique focused IDs. [Raw mapping verification](../bin/ProtectedDependencyIndependentReview01-20261203/raw-runtime-verification.json) and [per-scenario semantic ledger](../bin/ProtectedDependencyIndependentReview01-20261203/scenario-semantic-ledger.json) retain the audit.

The reviewer inspected every selected method/helper and its required behavior: UNKNOWN/terminal mixtures (011/019/021/023), absent/omitted coverage (013/014), immutable full-content/plan integrity (016/047/061/079), committed-winner and both CAS orderings (017/058/059), OCO/disjoint bucket rules (024/025), foreign scope/generation (027–030/083), attempted protected release (031/032), all-terminal retention (036), unsupported changes (040/041/060), original receipt and changed payload/collision (052–054), fence changes (056/057), stage/receipt/participant/reentry rollback (064–066/069), in-memory reconstruction/history omission (070/071), huge/missing/negative native resources (076/078/085–088), parent lifetime charge (084), and all 20 T080 runtime cases.

T080's 20 cases comprise base shared-work exhaustion; six quota exact/one-over predicates; two each for item, edge, record and strict UTF-8 byte capture; shared stage/commit spending; evidence-versus-work independence; exact debit/negative seed/original numeric-history limits; and two stage/commit exhaustion payloads. Passing the quota predicate at 65,536 bytes is separate from making a full payload fit 100,000 work units. No claim is made that every maximum can coexist in one accepted graph. R1 adds an uncovered seed-entry path, not a missing selected scenario GUID.

T017/T058/T059 are deterministic sequential conflicting-snapshot schedules, not exhaustive multithread scheduling. T060 asserts unsupported rejection only. T070 copies in-memory authority; it is not crash/restart/anti-rollback evidence. The 43 unselected scenarios remain design-only for this mission.

## 6. Raw tests, exits and provenance

| Original validation run | Passed / failed / skipped | Recorded exit |
|---|---|---:|
| Focused Debug | 66 / 0 / 0 | 0 |
| Focused Release | 66 / 0 / 0 | 0 |
| Initial complete Debug | 1,730 / 1 / 0 | **1** |
| Complete Debug repeat | 1,731 / 0 / 0 | 0 |
| Complete Release | 1,731 / 0 / 0 | 0 |
| Isolated Debug allocation investigation | 1 / 0 / 0 | 0 |

Raw result counts match TRX counters. Debug/Release final IDs/names/methods/outcomes match, with no duplicate test IDs. All 1,665 predecessor runtime IDs/names/outcomes remain present; the 66 additions equal the focused selection. The final 1,731-ID set also matches the prior handoff set. Original commands/exits/build logs were inspected and preserved. The 124 recorded supplemental boundary checks in each configuration all report actual=expected and their assembly hashes match retained binaries; these are supplemental checks, not 124 additional VSTest identities.

This reviewer ran complete Debug and Release with `--no-build --no-restore`, no filter; each returned exit 0 and 1,731/0/0. Commands, exits, logs and TRXs are retained in the [new review directory](../bin/ProtectedDependencyIndependentReview01-20261203/). Both full suites include all 66 selected cases. Additional isolated allocation runs are disclosed above. No integration/DB/build/restore was executed by this reviewer.

Independent PE/PDB inspection verifies **18 pairs**, CodeView GUID/stamp/age against portable-PDB identity, retained versus executed DLL/PDB hashes and harness application/domain dependency hashes. **332 physical source occurrences** match both current source and retained compiled-source snapshots. The same **four exclusions** are disclosed: SDK-generated test program and virtual DbMigrator generated program, each configuration. No additional exclusions were accepted. This binds current source to the tested artifacts; it does not cryptographically attest the historical OS/process or independently reproduce compilation. [Independent provenance details](../bin/ProtectedDependencyIndependentReview01-20261203/provenance.json).

## 7. Preservation, documentation, operational limitations and Git

Independent hash/length checks verified **all 9,979 original evidence files**, all **11,790 historical files** outside the final validation directory, zero historical membership differences, all **1,036 sealed final-validation files**, all 294 entry project files and all 189 validated source entries. The detached final-validation manifest hash is `5D3A2A945E513242F0EB2DB49C0337DE7186886ADE747E7C2544B498B0D6B326`. Nothing was resealed in an original evidence directory. These local manifests demonstrate equality to the available baselines, not independent off-machine custody, device health or proof against coordinated historical tampering.

The historical final checkpoint was verified exactly at review entry: **main / bbdc76ef0367b3d3fd1f1f183334eae9da4ceb6e**, one worktree, zero staged, six modified tracked and 21 untracked project paths, 294 manifest paths. The working tree is part of source identity: HEAD alone does not contain this slice. Review closure adds one untracked report and additive updates to eight existing documentation paths, for expected six modified tracked / 22 untracked / 295 project paths; final actual inventory and source-preservation checks govern these numbers. No branch/history/index mutation occurred.

Original documentation bytes are preserved. Eight synchronized documents now carry the current verdict, R1 reproduction, allocation limitation and stop boundary; earlier validation/acceptance-pending records remain historical. The handover receives an appended addendum; the other seven receive a prepended review record with the full incoming body retained. No owner decision is newly approved by this synchronization.

Fresh storage baseline **179836** was sampled before review artifacts. Subsequent relevant-event query found zero new disk/NTFS/storage/I/O/CRC/filesystem warnings/errors; sampled free space remained above C: 5,637,144,576 and E: 2,147,483,648 bytes. This is sampled monitoring, not continuous device certification. No repair, cleanup or deletion was performed.

**Reviewer runner side effect:** the first `dotnet test` invocation printed “Installed an ASP.NET Core HTTPS development certificate” despite `DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1`. This was unintended, outside the desired review-only environment behavior, and is disclosed rather than silently cleaned up. The review did not inspect credential stores to establish its exact state or thumbprint. `DOTNET_GENERATE_ASPNET_CERTIFICATE=false` was set for subsequent invocations. No certificate deletion/permission change was attempted. All intentionally generated review files are E:-scoped, but this SDK-reported side effect prevents claiming that the host was entirely untouched.

Diagnostic limitations: initial helper compilation emitted CS1701 for the xUnit abstraction's older runtime reference. The helper was rerun with `Add-Type -IgnoreWarnings`, retaining the warnings; no application/test warnings were suppressed. A Release diagnostic attempt in a process that had already loaded Debug failed because assemblies with the same name were loaded; the failure log is retained, and successful Release measurements were taken in a fresh process. These diagnostic observations are additional to, and not represented as, raw VSTest results.

O06–O10 and D06/D12 remain unapproved. Production authentication/persistence, physical capacity guarantees, protected release, successful Grow/ReplaceEpoch, recovery, Stage 4 finance, integrated Paper Trading and complete Phase 5 remain outside this acceptance. Source fixes require separate authorization and fresh review. **REQUEST CHANGES. STOP.**
