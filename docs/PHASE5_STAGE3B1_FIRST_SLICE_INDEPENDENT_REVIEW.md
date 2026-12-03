# Stage 3B.1 first-slice independent review — exact archive

Archived under TC-P5-S3B1-B1-REMEDIATION-01. Source chat `01a22925-221e-70c1-a250-e3287020e005` (Review Stage 3B.1 first slice), message `msg_0f24060036679939016b0c96053e0887d2940a3b87849db23f`. The exact original report follows; historical paths, lines and verdict are preserved. Archival is not a new review or acceptance.

<!-- BEGIN EXACT REVIEW -->

**REQUEST CHANGES**

One P1 defect blocks acceptance: a held attribution update can erase the pinned unused allocation, allowing a later command to release previously retained resources. The retained passing results and source/artifact evidence otherwise reconcile.

1. **Repository and reviewed checkpoint**

   Verified `E:\Development\TradeCore`, branch `main`, HEAD `bbdc76ef0367b3d3fd1f1f183334eae9da4ceb6e`, one worktree, five modified tracked paths, seven untracked paths, zero staged paths and 280 project files.

   All 280 current files and retained final snapshots match [final-source-manifest.json](/E:/Development/TradeCore/bin/Stage3B1-20261130T0010Z-1eb89abf/final-source-manifest.json). Closing verification found zero source drift. Review covered the uncommitted implementation, not merely HEAD.

2. **Storage preflight and monitoring**

   Fresh System baseline: **179577**, a Service Control Manager event. Historical storage events through 179576 were treated as acknowledged.

   C: free space was **6,226,026,496 bytes initially** and **6,228,025,344 bytes at closure**, exceeding the **5,637,144,576-byte** invocation threshold. Closing E: free space was **874,810,605,568 bytes**.

   At **01:15:36 Dubai time, 30 November 2026**, System remained at 179577, with zero new relevant storage events. No encountered I/O, CRC or filesystem failure occurred. Disk health and independent backup integrity remain uncertified.

3. **Reviewer independence**

   Within accessible contribution records, I qualify as a nonauthor reviewer. I contributed to none of this slice’s implementation, contracts, transaction extensions, tests, validation execution/evidence or implementation report.

   I compared this review chat’s complete available history with **“Implement Stage 3B.1 first slice”**, chat `01a2290c-5d33-7822-8070-48d9e46c1c54`, including its implementation turn, 13 file-change records and 33 command records. Those records attribute the implementation and validation work to that earlier task. This assessment does not rely on account labels or the generic `/root` name. Unavailable history remains outside the attestation.

4. **S1 — Eligibility and expiration**

   **Satisfied within the bounded trusted-host model.** [EntryEligibility.cs](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Reservations/EntryEligibility.cs:27) validates positive duration, ownership/identity, revisions and UTC inputs; uses checked deadline arithmetic; and selects the earliest mandatory deadline.

   Evaluation implements the half-open interval, equality expiration, original-receipt binding, backward-clock blocking and latched expiration. Expiration produces no financial release. Late actual fills remain recordable.

   These are pure contracts; production receipt authentication and scheduling remain deferred.

5. **S2 — Cancellation and actual-fill evidence**

   The inspected rules require owned order/generation/admission/epoch identity, exact cumulative quantity and fill-ID coverage, valid effective cancellation time and complete attribution. Requests, acknowledgements, UNKNOWN, local absence and flat flags do not independently release resources.

   Both observation orders and late executions are substantively covered. Changed fill/attribution duplicates and contradictory final evidence generally retain facts and hold financial effects.

   **Acceptance remains blocked by B1 below:** unresolved attribution evidence can replace the canonical pin and subsequently permit additional release.

6. **S3 — Exact resource attribution**

   Exact supplied vectors, independent dimensions, domain/epoch binding, nonnegative availability and zero protected-close deltas are enforced. No proportional quantity formula, pricing or fee derivation was introduced.

   **Not satisfied across command history.** Immediate replacement of a pinned unused allocation is blocked, but a two-command replacement sequence bypasses that protection.

   This remains a validator of trusted supplied allocations, not a complete economic attribution engine.

7. **Financial invariants**

   Independently traced the representative fixture:

   | Dimension | Granted | Consumed | Released | Retained |
   |---|---:|---:|---:|---:|
   | Margin | 101 | 31 | 43 | 27 |
   | Risk | 79 | 19 | 29 | 31 |
   | Logical | 53 | 11 | 17 | 25 |
   | ProtectedClose | 37 | 0 | 0 | 37 |

   Both conservation equations hold dimension by dimension. The `10^80` fixtures and unequal fill partitions use exact integer arithmetic without proportional allocation or rounding.

   Protected-close allowance remains retained. Parent lifetime risk counts original grants after release; no automatic lifetime-budget recycling was introduced.

   **Conservation alone is insufficient:** B1 preserves numerical balances while violating the provenance of retained entitlement.

8. **Transaction and publication integrity**

   [Lifecycle staging](/E:/Development/TradeCore/tests/TradeCore.UnitTests/OfflineReservationTransaction.cs:192) independently recomputes private plans and stages effects through the accepted reservation participant. Ownership, fencing, receipt-first replay, operation namespaces, account CAS and metadata-only version advancement remain present.

   Partial staging failures fault the caller. Commit validates other participants, checks lifecycle/resource totals, allocates detached dictionaries and repeats CAS/fencing before publication. Reentry and closed-transaction operations reject.

   No separate publication defect was found. However, [commit validation](/E:/Development/TradeCore/tests/TradeCore.UnitTests/OfflineReservationTransaction.cs:261) checks totals rather than historical attribution pins, so it permits B1’s internally balanced release.

   ONE-WAY V1, admission-only direction gates and unsupported successor rejection remain intact.

9. **T01–T18 verification**

   Every mapped runtime identity exists and passed; every focused identity appears in the mapping. Counts overlap between requirements.

   | Requirement | Runtime rows | Review assessment |
   |---|---:|---|
   | T01 | 6 | Exact default/custom deadline boundaries |
   | T02 | 11 | Original receipt and earliest deadline preserved |
   | T03 | 25 | Invalid contracts, chronology and alien facts |
   | T04 | 2 | Expiry/request ordering releases nothing |
   | T05 | 4 | Late executions and delayed attribution |
   | T06 | 7 | Preliminary/local claims cannot establish release proof |
   | T07 | 2 | Exact unequal 10/4/6 reconciliation |
   | T08 | 1 | Fifth fill requires consistent newer proof |
   | T09 | 2 | Both observation orders converge |
   | T10 | 23 | Incomplete, stale, duplicate and contradictory evidence |
   | T11 | 26 | **Missing multi-command pin-replacement scenario B1** |
   | T12 | 3 | Large exact values and nonproportional partitions |
   | T13 | 2 | Receipt-first replay and operation conflicts |
   | T14 | 3 | Both publication winners and metadata-only CAS |
   | T15 | 9 | Partial mutations, second effect and participant failure |
   | T16 | 18 | Revalidation, fencing, reentry and detached publication |
   | T17 | 5 | Parent deadlines and lifetime grant retention |
   | T18 | 3 | Reconstruction and direct post-release contradictions |

   Synchronization uses bounded barriers/events and awaited workers; no sleep-dependent scheduling was found. Existing assertions are substantive, but the single-step T11 regression does not establish pin preservation across held updates.

10. **Raw TRX and runtime identities**

   Independently parsed raw rows, definitions, outcomes and saved identity inventories:

   | Final retained execution | Passed | Failed | Skipped |
   |---|---:|---:|---:|
   | Focused first slice, Debug | 120 | 0 | 0 |
   | Accepted reservation regressions, Debug | 126 | 0 | 0 |
   | Complete Debug | 1,568 | 0 | 0 |
   | Complete Release | 1,568 | 0 | 0 |

   Verified **1,448 prior IDs retained**, **120 added**, zero missing or duplicate IDs, identical complete Debug/Release sets and exact agreement between additions and the focused selection. Reservation IDs match the previously accepted run. Final build logs report zero warnings/errors.

   **No builds or tests were executed during this review.**

11. **Diagnostic history**

   Confirmed the earlier **117 focused / 1,565 complete** passing selections, the initial **one CS8604 warning**, and the intermediate **119-pass / one-failure** focused run.

   The failure expected `Staged` but received `Held` because the fixture reused a request-evidence identity for changed final evidence. Comparing retained failing source with current source found exactly the disclosed fixture-line change: adding a distinct request `EvidenceId`.

   That correction legitimately fixes the input. The production changed-payload conflict rule remains present. Final 120/1,568 selections are retained separately.

12. **Source/DLL/PDB provenance**

   Independently inspected the retained PE and portable PDB records:

   - **16 matching DLL/PDB pairs**, eight per configuration.
   - **310 matching physical source-document occurrences**, 155 per configuration.
   - **Four disclosed exclusions:** the external Test SDK program and virtual generated DbMigrator program, each appearing in both configurations.
   - Zero differences from recorded linkage details or current test-output DLL/PDB hashes.

   CodeView GUID/stamp/age matched paired PDB identities. This establishes local consistency, not immutable historical execution attestation.

13. **Evidence and source preservation**

   Independently rehashed and checked inventory membership:

   - **1,631 sealed entries**, with the seal itself excluded.
   - **4,419 prior evidence files:** 990 original offline, 1,576 P2 and 1,853 F1/F2 files.
   - **880 retained entry artifacts** and **275 entry source snapshots**.
   - **269 unchanged unrelated entry paths**.
   - Five historical documentation tails preserved byte-for-byte.
   - All **209** members of the earlier accepted non-documentation manifest match the entry snapshot.
   - Accepted reservation source and prior acceptance archive remain byte-identical.

   The historical F1/F2 directory count of 1,853 includes its seal; its earlier 1,852-entry sealed inventory excludes that file.

   The prior verdict **ACCEPTED — OFFLINE STAGE 3B SLICE ONLY** remains unchanged. P2-01/P2-02/F1/F2 are not reopened.

14. **Acceptance-blocking finding — B1, P1**

   **A held unused-attribution update can erase the pin and enable additional release.**

   Locations: [pin comparison and replacement](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Reservations/EntryCancellationConformance.cs:139), [unused validation](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Reservations/EntryCancellationConformance.cs:173), and [next-state construction](/E:/Development/TradeCore/src/TradeCore.Application/FinancialArithmetic/Reservations/EntryCancellationConformance.cs:196).

   Source-derived reproduction using the existing fixture, with fresh command/effect IDs and current versions at each step:

   1. Publish `f.Complete()`. Released resources become `(43,29,17,0)`; retained resources are `(27,31,25,37)`.
   2. Publish `f.Unused` with only `CancellationEvidenceId` changed to an unrelated fresh ID. The command is held because it does not match the final proof. Nevertheless, it replaces `State.Unused`. Its different evidence ID avoids the permanent-pin conflict.
   3. Publish an attribution bound to the original final proof, with a fresh attribution revision, `ProvenUnused=(44,30,18,0)` and `Retained=(26,30,24,37)`.

   Step 3 compares against step 2’s unrelated evidence ID, bypassing the pin guard again. The original final proof remains complete; conservation and availability checks pass. The plan releases another `(1,1,1,0)` and clears the reconciliation hold. Commit accepts the matching lifecycle/resource totals.

   **Violated invariants:** immutable attribution pinning, retained-buffer preservation, no release of uncertain entitlement and conservative handling of unresolved evidence.

   The [existing regression](/E:/Development/TradeCore/tests/TradeCore.UnitTests/EntryCancellationConformanceTests.cs:392) attempts only direct replacement and therefore misses this sequence.

   Preserve the canonical pin independently of held candidate observations, or validate against immutable attribution history before authorizing effects. This scenario was traced statically; it was not executed.

15. **Nonblocking observations**

   Some theory labels represent the same underlying path: T02 processing labels use one receipt-copy exercise, and T16’s `localVersion`/`lifecycleVersion` cases share a branch. They demonstrate pure-contract behavior but should not imply distinct production workflow coverage.

   Evidence retention and diagnostic disclosure were consistent with the implementation report.

16. **Deferred requirements and review limits**

   Remaining 3B.0/3B.1 contracts, 3B.2–3B.5, economic attribution, authentication, PostgreSQL participation, durable recovery, financial posting, integrated paper, production schedulers, Cross/Isolated integration, staged execution, Hedge, Forex, Telegram, adapters and live trading remain deferred. D06 retry budgets and D12 recovery objectives remain unapproved. Cross Margin safety proposals were not treated as implemented or added acceptance requirements.

   This review changed no files, created no evidence directory, ran no builds/tests, accessed no database or credentials, and performed no Git mutation, cleanup, installation, provider connection or trading.

17. **Exact next separately authorized assignment**

   Authorize **targeted B1 remediation only**, preserving the accepted reservation source and existing boundaries. Add deterministic regressions for held pin replacement followed by attempted reclassification, both before and after release, including reconstructed state. Separately authorize focused and complete offline Debug/Release validation with retained evidence, followed by a nonauthor review of that correction.

   No subsequent slice is authorized or started.

<!-- END EXACT REVIEW -->

